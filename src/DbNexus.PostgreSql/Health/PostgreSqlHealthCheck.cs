namespace CoreX.DbNexus.PostgreSql.Health;

using System;
using System.Data.Common;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using CoreX.DbNexus.Contracts;
using Microsoft.Extensions.Logging;

/// <summary>Checks PostgreSQL reachability using a lightweight parameter-free SELECT 1 probe.</summary>
public sealed class PostgreSqlHealthCheck : IDatabaseHealthCheck
{
    private readonly IDatabaseConnectionManager _connectionManager;
    private readonly ILogger<PostgreSqlHealthCheck> _logger;

    /// <summary>Creates a PostgreSQL health check.</summary>
    public PostgreSqlHealthCheck(
        IDatabaseConnectionManager connectionManager,
        ILogger<PostgreSqlHealthCheck> logger)
    {
        _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<DatabaseHealthResult> CheckAsync(
        string instanceName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instanceName))
        {
            throw new ArgumentException("A database instance name is required.", nameof(instanceName));
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await using DbConnection connection = await _connectionManager
                .OpenConnectionAsync(instanceName, cancellationToken)
                .ConfigureAwait(false);
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            object? result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            stopwatch.Stop();

            return new DatabaseHealthResult(
                Convert.ToInt32(result, System.Globalization.CultureInfo.InvariantCulture) == 1
                    ? DatabaseHealthStatus.Healthy
                    : DatabaseHealthStatus.Unhealthy,
                stopwatch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbException)
        {
            stopwatch.Stop();
            _logger.LogWarning("PostgreSQL health check failed for database instance {InstanceName}.", instanceName);
            return new DatabaseHealthResult(DatabaseHealthStatus.Unhealthy, stopwatch.Elapsed);
        }
    }
}
