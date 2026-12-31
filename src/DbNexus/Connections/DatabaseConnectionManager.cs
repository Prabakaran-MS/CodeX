namespace CoreX.DbNexus.Connections;

using System;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.DbNexus.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using CoreX.DbNexus.Options;

/// <summary>Opens connections through the configured provider registry.</summary>
public sealed class DatabaseConnectionManager : IDatabaseConnectionManager
{
    private readonly IDatabaseProviderRegistry _registry;
    private readonly ILogger<DatabaseConnectionManager> _logger;
    private readonly IOptions<DbNexusOptions> _options;

    /// <summary>Creates a connection manager using provider resolution and structured logging.</summary>
    public DatabaseConnectionManager(
        IDatabaseProviderRegistry registry,
        IOptions<DbNexusOptions> options,
        ILogger<DatabaseConnectionManager> logger)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Task<DbConnection> OpenConnectionAsync(
        string instanceName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instanceName))
        {
            throw new ArgumentException("A database instance name is required.", nameof(instanceName));
        }

        DatabaseConnectionSettings? settings = _options.Value.Connections.FirstOrDefault(connection =>
            string.Equals(connection.InstanceName, instanceName, StringComparison.OrdinalIgnoreCase));
        if (settings is null)
        {
            throw new InvalidOperationException($"Database instance '{instanceName}' is not configured.");
        }

        return OpenConnectionAsync(settings, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DbConnection> OpenConnectionAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken = default)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        cancellationToken.ThrowIfCancellationRequested();
        IDatabaseProvider provider = _registry.GetRequiredProvider(settings.ProviderName);
        if (!provider.Capabilities.HasFlag(DatabaseProviderCapabilities.Connections))
        {
            throw new NotSupportedException($"Provider '{provider.Name}' does not support connections.");
        }

        _logger.LogDebug(
            "Opening database connection for instance {InstanceName} using provider {ProviderName}.",
            settings.InstanceName,
            provider.Name);

        DbConnection connection = provider.CreateConnection(settings);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}
