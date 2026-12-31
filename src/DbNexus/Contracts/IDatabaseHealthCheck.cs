namespace CoreX.DbNexus.Contracts;

using System.Threading;
using System.Threading.Tasks;

/// <summary>Performs health checks against a configured database instance.</summary>
public interface IDatabaseHealthCheck
{
    /// <summary>Checks database reachability without returning connection details or secrets.</summary>
    Task<DatabaseHealthResult> CheckAsync(
        string instanceName,
        CancellationToken cancellationToken = default);
}
