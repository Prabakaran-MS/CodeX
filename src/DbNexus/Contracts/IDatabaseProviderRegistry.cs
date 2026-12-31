namespace CoreX.DbNexus.Contracts;

using System.Collections.Generic;

/// <summary>Registers and resolves database providers by stable provider name.</summary>
public interface IDatabaseProviderRegistry
{
    /// <summary>Registers a provider; duplicate names are rejected.</summary>
    void Register(IDatabaseProvider provider);

    /// <summary>Gets a provider by name, or null when it is not registered.</summary>
    IDatabaseProvider? GetProvider(string providerName);

    /// <summary>Gets a provider or throws when its name is unknown.</summary>
    IDatabaseProvider GetRequiredProvider(string providerName);

    /// <summary>Gets a snapshot of registered provider names.</summary>
    IReadOnlyCollection<string> GetProviderNames();
}
