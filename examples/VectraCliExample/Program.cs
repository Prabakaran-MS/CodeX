using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Registry;
using CoreX.Vectra.Validation;
using VectraCliExample.Cli;
using VectraCliExample.Commands;
using VectraCliExample.Execution;
using VectraCliExample.Routing;

namespace VectraCliExample;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        var applicationAssembly = Assembly.GetExecutingAssembly();
        var pluginPath = Path.Combine(AppContext.BaseDirectory, "CoreX.VectraCli.MathLib.dll");
        if (!File.Exists(pluginPath))
            throw new FileNotFoundException("The VECTRA math plugin was not copied to the application directory.", pluginPath);

        var mathAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(pluginPath);
        var commandAssemblies = new[] { applicationAssembly, mathAssembly };
        var descriptorProvider = new CommandDescriptorProvider();
        var descriptors = new List<CommandDescriptor>();
        var discoveredCommandTypes = new List<Type>();
        using var loggerFactory = LoggerFactory.Create(logging => logging.AddConsole());
        var logger = loggerFactory.CreateLogger("VectraCliExample.CommandDiscovery");
        foreach (var assembly in commandAssemblies)
        {
            var commandTypes = GetUniqueCommandTypes(assembly, logger);
            discoveredCommandTypes.AddRange(commandTypes);
            var descriptorResult = descriptorProvider.GetDescriptors(commandTypes);
            if (!descriptorResult.Success)
            {
                throw new InvalidOperationException(
                    string.Join(Environment.NewLine, descriptorResult.Errors.Select(error => error.Message)));
            }
            descriptors.AddRange(descriptorResult.Value!);
        }

        var optionDescriptors = discoveredCommandTypes
            .SelectMany(type => type.GetCustomAttributes<OptionDescriptorAttribute>(inherit: false))
            .ToArray();
        var optionErrors = new OptionValidator().Validate(optionDescriptors);
        if (optionErrors.Count != 0)
            throw new InvalidOperationException(string.Join(Environment.NewLine, optionErrors.Select(error => error.Message)));

        var adapter = new CliCommandAdapter();
        var handlers = new List<ICommandHandler>
        {
            new EchoHandler(adapter),
            new GreetHandler(adapter),
            new TimeHandler(adapter)
        };

        foreach (var descriptor in descriptors.Where(descriptor => descriptor.HandlerType?.Assembly == mathAssembly))
        {
            if (Activator.CreateInstance(descriptor.HandlerType!) is not ICommandHandler handler)
                throw new InvalidOperationException($"Could not create command handler '{descriptor.HandlerType}'.");
            handlers.Add(handler);
        }

        var webUrl = Environment.GetEnvironmentVariable("VECTRA_CLI_WEB_URL") ?? "http://127.0.0.1:5080";
        using var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices(services =>
            {
                services.AddSingleton<ICommandExecutor, CliCommandExecutor>();
                services.AddSingleton<IConsoleIO, SystemConsoleIO>();
                foreach (var descriptor in descriptors)
                    services.AddSingleton(descriptor);
                foreach (var handler in handlers)
                    services.AddSingleton(typeof(ICommandHandler), handler);
                services.AddSingleton<ICommandDispatcher>(serviceProvider => new CommandDispatcher(
                    serviceProvider.GetServices<CommandDescriptor>(),
                    serviceProvider.GetServices<ICommandHandler>(),
                    serviceProvider.GetRequiredService<ICommandExecutor>()));
                services.AddSingleton<InteractiveCli>();
            })
            .ConfigureWebHostDefaults(webBuilder => webBuilder
                .UseUrls(webUrl)
                .Configure(webApplication => webApplication.Run(async context =>
                {
                    if (string.Equals(context.Request.Path.Value, "/health", StringComparison.OrdinalIgnoreCase))
                    {
                        await context.Response.WriteAsJsonAsync(new { status = "ok" });
                        return;
                    }

                    if (string.Equals(context.Request.Path.Value, "/commands", StringComparison.OrdinalIgnoreCase))
                    {
                        var commandDispatcher = context.RequestServices.GetRequiredService<ICommandDispatcher>();
                        var commands = commandDispatcher.Commands.Select(command => new
                        {
                            command.Name,
                            command.Description
                        });
                        await context.Response.WriteAsJsonAsync(commands);
                        return;
                    }

                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                })))
            .Build();

        await host.StartAsync();
        Console.WriteLine($"VECTRA web endpoints listening at {webUrl}/health and {webUrl}/commands.");
        await host.Services.GetRequiredService<InteractiveCli>().RunAsync();
        await host.StopAsync();
    }

    private static IReadOnlyList<Type> GetUniqueCommandTypes(Assembly assembly, ILogger logger)
    {
        var selectedTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        var commandTypes = assembly.GetTypes()
            .Where(type => type.GetCustomAttribute<CommandDescriptorAttribute>(inherit: false) is not null)
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var type in commandTypes)
        {
            var descriptor = type.GetCustomAttribute<CommandDescriptorAttribute>(inherit: false)!;
            var owners = type.GetCustomAttribute<CommandOwnersAttribute>(inherit: false)?.Owners
                ?? Array.Empty<string>();
            var commandPath = string.Join(" ", owners.Append(descriptor.Name));

            if (selectedTypes.TryGetValue(commandPath, out var existingType))
            {
                logger.LogError(
                    "Skipping duplicate command runner {DuplicateRunner} for {CommandPath}; keeping {RegisteredRunner}.",
                    type.FullName,
                    commandPath,
                    existingType.FullName);
                continue;
            }

            selectedTypes.Add(commandPath, type);
        }

        return selectedTypes.Values.ToArray();
    }
}
