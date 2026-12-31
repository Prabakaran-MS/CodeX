using System.Net;
using System.Text;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.DependencyInjection;
using CoreX.Networking.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        if (args.Length > 1)
            throw new ArgumentException("Specify at most one provider: http or grpc.", nameof(args));

        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("Config/appsettings.json", optional: false)
            .Build();

        string provider = (args.Length > 0
            ? args[0]
            : configuration["Networking:Provider"] ?? "Http").Trim();
        bool grpc = provider.Equals("Grpc", StringComparison.OrdinalIgnoreCase);
        if (!grpc && !provider.Equals("Http", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unsupported networking provider: {provider}");

        var builder = WebApplication.CreateBuilder();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.WebHost.ConfigureKestrel(options => options.Listen(
            IPAddress.Loopback,
            0,
            endpoint => endpoint.Protocols = grpc ? HttpProtocols.Http2 : HttpProtocols.Http1));
        builder.Services.AddNetworkingServer<ExampleNetworkHandler>(
            options => options.GrpcMethods.Add("/sample.Greeter/SayHello"));

        await using var app = builder.Build();
        app.MapNetworkingHttp("/health");
        app.MapNetworkingGrpc();
        await app.StartAsync();

        var addresses = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()
            ?? throw new InvalidOperationException("The server did not expose its address.");
        var address = new Uri(addresses.Addresses.Single());

        var services = new ServiceCollection();
        if (grpc)
        {
            services.AddNetworkingGrpcClient(options =>
            {
                options.Address = address;
                options.MaxReceiveMessageSize = configuration.GetValue<int?>("Grpc:MaxReceiveMessageSize");
                options.MaxSendMessageSize = configuration.GetValue<int?>("Grpc:MaxSendMessageSize");
            });
        }
        else
        {
            services.AddNetworkingHttpClient(options =>
            {
                options.BaseAddress = address;
                options.Timeout = TimeSpan.FromSeconds(configuration.GetValue("Http:TimeoutSeconds", 60));
                options.MaxConnectionsPerServer = configuration.GetValue("Http:MaxConnectionsPerServer", 100);
                options.AllowAutoRedirect = configuration.GetValue("Http:AllowAutoRedirect", true);
            });
        }

        using var clientServices = services.BuildServiceProvider();
        var channel = clientServices.GetRequiredService<INetworkChannel>();
        try
        {
            await channel.ConnectAsync();
            var response = await channel.SendAsync(new NetworkRequest
            {
                Method = grpc ? "Unary" : "GET",
                Path = grpc ? "/sample.Greeter/SayHello" : "/health",
                Payload = grpc ? "{\"name\":\"CoreX\"}" : null
            });

            Console.WriteLine($"Provider: {(grpc ? "gRPC" : "HTTP")}");
            Console.WriteLine($"Server: {address}");
            Console.WriteLine($"Status code: {response.StatusCode}");
            Console.WriteLine($"Message: {response.Message}");
            if (response.Payload is byte[] payload)
                Console.WriteLine($"Payload: {Encoding.UTF8.GetString(payload)}");
        }
        finally
        {
            await channel.DisconnectAsync();
        }
    }
}
