namespace CoreX.DbNexus.Contracts;

using System;

/// <summary>Non-sensitive database health-check outcome.</summary>
public sealed class DatabaseHealthResult
{
    public DatabaseHealthResult(DatabaseHealthStatus status, TimeSpan duration)
    {
        Status = status;
        Duration = duration;
    }

    /// <summary>Gets the check outcome.</summary>
    public DatabaseHealthStatus Status { get; }

    /// <summary>Gets whether the database responded successfully.</summary>
    public bool IsHealthy => Status == DatabaseHealthStatus.Healthy;

    /// <summary>Gets elapsed check time.</summary>
    public TimeSpan Duration { get; }
}
