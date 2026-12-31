namespace CoreX.AegisExample;

using System;
using System.Text;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.AegisExample.Authentication;
using CoreX.AegisExample.Authorization;
using CoreX.AegisExample.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

internal static class Program
{
    private static async Task<int> Main()
    {
        Console.WriteLine("CoreX.Aegis demo (non-production; environment-provisioned password authentication)");
        var services = new ServiceCollection();
        services.AddSingleton<IPasswordHasher<SampleAccount>, PasswordHasher<SampleAccount>>();
        services.AddSingleton<SampleAuthenticationProvider>();
        services.AddSingleton<IAuthenticationProvider>(serviceProvider =>
            serviceProvider.GetRequiredService<SampleAuthenticationProvider>());
        services.AddSingleton<IAuthenticationService, SampleAuthenticationService>();
        services.AddSingleton<IAuthorizationPolicyProvider, SampleAuthorizationPolicyProvider>();
        services.AddSingleton<IAuthorizationRequirementHandler, PermissionRequirementHandler>();
        services.AddSingleton<IAuthorizationService, SampleAuthorizationService>();
        services.AddScoped<DemoIdentityContext>();
        services.AddScoped<IIdentityContext>(serviceProvider =>
            serviceProvider.GetRequiredService<DemoIdentityContext>());

        using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);
        SampleAuthenticationProvider sampleProvider =
            serviceProvider.GetRequiredService<SampleAuthenticationProvider>();
        if (sampleProvider.ConfiguredUserNames.Count == 0)
        {
            Console.WriteLine("No demo accounts are configured. Set one or more AEGIS_DEMO_*_PASSWORD environment variables.");
            return 2;
        }

        Console.WriteLine("Configured demo users: " + string.Join(", ", sampleProvider.ConfiguredUserNames));
        Console.Write("Username: ");
        string userName = Console.ReadLine() ?? string.Empty;
        string password = ReadPassword();

        IAuthenticationService authenticationService =
            serviceProvider.GetRequiredService<IAuthenticationService>();
        var authentication = await authenticationService.AuthenticateAsync(
            new SampleAuthenticationRequest(userName, password)).ConfigureAwait(false);

        if (!authentication.Succeeded || authentication.Principal is null)
        {
            Console.WriteLine("Authentication failed: " + authentication.Status);
            return 1;
        }

        using IServiceScope scope = serviceProvider.CreateScope();
        DemoIdentityContext identityContext = scope.ServiceProvider.GetRequiredService<DemoIdentityContext>();
        identityContext.SetPrincipal(authentication.Principal);

        IIdentityContext identity = scope.ServiceProvider.GetRequiredService<IIdentityContext>();
        Console.WriteLine("Authenticated identity: " + identity.Current?.Name);
        Console.WriteLine("Identity ID: " + identity.IdentityId);
        Console.WriteLine("Roles: " + string.Join(", ", identity.Current?.Roles ?? Array.Empty<string>()));
        Console.WriteLine("Permissions: " + string.Join(", ", identity.Current?.Permissions ?? Array.Empty<string>()));

        IAuthorizationService authorizationService =
            scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        (string Policy, object Resource, string Operation)[] checks =
        {
            ("DeviceRead", "Device-1001", "read"),
            ("DeviceExecution", "Device-1001", "execute"),
            ("UserManagement", "User-1001", "manage"),
            ("AuditRead", "AuditLog-1", "read"),
            ("SystemConfiguration", "System-1", "configure")
        };

        foreach ((string policy, object resource, string operation) in checks)
        {
            AuthorizationResult result = await authorizationService.AuthorizeAsync(
                authentication.Principal,
                new AuthorizationRequest(policy, resource, operation)).ConfigureAwait(false);
            PrintDecision(policy, result);
        }

        return 0;
    }

    private static void PrintDecision(string policyName, AuthorizationResult result)
    {
        string decision = result.Decision == AuthorizationDecision.Allowed ? "ALLOWED" : "DENIED";
        Console.WriteLine(policyName + ": " + decision);

        foreach (AuthorizationFailure failure in result.Failures)
        {
            Console.WriteLine("  Reason: " + failure.Code);
        }
    }

    private static string ReadPassword()
    {
        Console.Write("Password: ");
        var password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                }
                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}
