namespace CoreX.DbNexus.PostgreSql.DependencyInjection;

using System;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.DependencyInjection;
using CoreX.DbNexus.PostgreSql.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>Registers PostgreSQL support with DbNexus.</summary>
public static class PostgreSqlServiceCollectionExtensions
{
    /// <summary>Adds the PostgreSQL provider and configures named database instances.</summary>
    public static IServiceCollection AddDbNexusPostgreSql(
        this IServiceCollection services,
        Action<CoreX.DbNexus.Options.DbNexusOptions>? configure = null)
    {
        if (services is null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        services.AddDbNexus(configure);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDatabaseProvider, PostgreSqlDatabaseProvider>());
        services.TryAddSingleton<IDatabaseHealthCheck, PostgreSqlHealthCheck>();
        return services;
    }
}
