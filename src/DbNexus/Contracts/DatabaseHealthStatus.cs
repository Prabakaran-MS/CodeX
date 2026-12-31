namespace CoreX.DbNexus.Contracts;

/// <summary>Outcome of a database health check.</summary>
public enum DatabaseHealthStatus
{
    /// <summary>The database responded to its health probe.</summary>
    Healthy,
    /// <summary>The database could not be reached or failed its health probe.</summary>
    Unhealthy
}
