namespace CoreX.DbNexus.Contracts;

using System;

/// <summary>Capabilities actually implemented by a database provider.</summary>
[Flags]
public enum DatabaseProviderCapabilities
{
    /// <summary>No optional capability is declared.</summary>
    None = 0,
    /// <summary>Provider can create and open connections.</summary>
    Connections = 1,
    /// <summary>Provider supports parameterized SQL commands.</summary>
    SqlExecution = 2,
    /// <summary>Provider supports transactions.</summary>
    Transactions = 4,
    /// <summary>Provider has a health-check implementation.</summary>
    HealthChecks = 8,
    /// <summary>Provider supports database lifecycle operations.</summary>
    DatabaseLifecycle = 16,
    /// <summary>Provider supports schema inspection and changes.</summary>
    SchemaManagement = 32,
    /// <summary>Provider supports migration management.</summary>
    Migrations = 64,
    /// <summary>Provider supports bulk operations.</summary>
    BulkOperations = 128,
    /// <summary>Provider supports backup and restore.</summary>
    BackupAndRestore = 256,
    /// <summary>Provider supports replication or cluster management.</summary>
    HighAvailability = 512
}
