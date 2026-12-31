namespace CoreX.DbNexus.PostgreSql;

using System;
using System.Data.Common;
using CoreX.DbNexus.Contracts;
using Npgsql;

/// <summary>Creates pooled Npgsql connections and declares PostgreSQL capabilities implemented here.</summary>
public sealed class PostgreSqlDatabaseProvider : IDatabaseProvider
{
    /// <summary>The stable provider registry key.</summary>
    public const string ProviderName = "postgresql";

    /// <inheritdoc />
    string IDatabaseProvider.Name => ProviderName;

    /// <inheritdoc />
    public DatabaseProviderCapabilities Capabilities =>
        DatabaseProviderCapabilities.Connections |
        DatabaseProviderCapabilities.SqlExecution |
        DatabaseProviderCapabilities.Transactions |
        DatabaseProviderCapabilities.HealthChecks;

    /// <inheritdoc />
    public DbConnection CreateConnection(DatabaseConnectionSettings settings)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (!string.Equals(settings.ProviderName, ProviderName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The settings specify a different database provider.", nameof(settings));
        }

        var connectionString = new NpgsqlConnectionStringBuilder(settings.ConnectionString);
        return new NpgsqlConnection(connectionString.ConnectionString);
    }
}
