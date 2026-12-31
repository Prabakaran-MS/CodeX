namespace CoreX.DbNexus.Contracts;

using System;

/// <summary>Connection details for one named database instance.</summary>
/// <remarks>The connection string can contain secrets. Never log or serialize this object.</remarks>
public sealed class DatabaseConnectionSettings
{
    /// <summary>Creates validated connection settings.</summary>
    public DatabaseConnectionSettings(string instanceName, string providerName, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(instanceName))
        {
            throw new ArgumentException("An instance name is required.", nameof(instanceName));
        }

        if (string.IsNullOrWhiteSpace(providerName))
        {
            throw new ArgumentException("A provider name is required.", nameof(providerName));
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("A connection string is required.", nameof(connectionString));
        }

        InstanceName = instanceName.Trim();
        ProviderName = providerName.Trim();
        ConnectionString = connectionString;
    }

    /// <summary>Gets the logical name used to resolve this database instance.</summary>
    public string InstanceName { get; }

    /// <summary>Gets the provider key used by the provider registry.</summary>
    public string ProviderName { get; }

    /// <summary>Gets the secret-bearing connection string. Do not log this property.</summary>
    public string ConnectionString { get; }
}
