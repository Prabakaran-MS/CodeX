namespace CoreX.DbNexus.DependencyInjection;

using System;
using System.Linq;
using CoreX.DbNexus.Connections;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.Execution;
using CoreX.DbNexus.Options;
using CoreX.DbNexus.Registry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>Registers provider-independent DbNexus services.</summary>
public static class DbNexusServiceCollectionExtensions
{
    /// <summary>Adds DbNexus and configures named database instances.</summary>
    public static IServiceCollection AddDbNexus(
        this IServiceCollection services,
        Action<DbNexusOptions>? configure = null)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddLogging();

        if (configure is not null)
        {
            services.Configure(configure);
        }
        else
        {
            services.AddOptions<DbNexusOptions>();
        }

        services.TryAddSingleton<IDatabaseProviderRegistry>(serviceProvider =>
            new DatabaseProviderRegistry(serviceProvider.GetServices<IDatabaseProvider>()));
        services.TryAddSingleton<IDatabaseConnectionManager, DatabaseConnectionManager>();
        services.TryAddSingleton<IDatabaseCommandExecutor, DatabaseCommandExecutor>();
        return services;
    }
}
