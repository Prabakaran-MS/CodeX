namespace CoreX.DbNexus.Options;

using System;
using System.Collections.Generic;
using System.Linq;
using CoreX.DbNexus.Contracts;

/// <summary>Configuration for named database instances and provider-independent behavior.</summary>
public sealed class DbNexusOptions
{
    private readonly List<DatabaseConnectionSettings> _connections = new List<DatabaseConnectionSettings>();

    /// <summary>Gets a snapshot of configured database connections.</summary>
    public IReadOnlyList<DatabaseConnectionSettings> Connections => Array.AsReadOnly(_connections.ToArray());

    /// <summary>Adds a named connection configuration.</summary>
    public DbNexusOptions AddConnection(DatabaseConnectionSettings settings)
    {
        if (settings is null)
        {
            throw new ArgumentNullException(nameof(settings));
        }

        if (_connections.Any(connection => string.Equals(
                connection.InstanceName,
                settings.InstanceName,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"A database instance named '{settings.InstanceName}' is already configured.");
        }

        _connections.Add(settings);
        return this;
    }
}
