namespace CoreX.DbNexus.Registry;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using CoreX.DbNexus.Contracts;

/// <summary>Thread-safe registry and resolver for database providers.</summary>
public sealed class DatabaseProviderRegistry : IDatabaseProviderRegistry
{
    private readonly ConcurrentDictionary<string, IDatabaseProvider> _providers =
        new ConcurrentDictionary<string, IDatabaseProvider>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes an empty registry.</summary>
    public DatabaseProviderRegistry()
    {
    }

    /// <summary>Initializes the registry from dependency-injected providers.</summary>
    public DatabaseProviderRegistry(IEnumerable<IDatabaseProvider> providers) : this()
    {
        if (providers is null)
        {
            throw new ArgumentNullException(nameof(providers));
        }

        foreach (IDatabaseProvider provider in providers)
        {
            Register(provider);
        }
    }

    /// <inheritdoc />
    public void Register(IDatabaseProvider provider)
    {
        if (provider is null)
        {
            throw new ArgumentNullException(nameof(provider));
        }

        if (string.IsNullOrWhiteSpace(provider.Name))
        {
            throw new ArgumentException("A provider must have a non-empty name.", nameof(provider));
        }

        if (!_providers.TryAdd(provider.Name.Trim(), provider))
        {
            throw new InvalidOperationException($"A database provider named '{provider.Name}' is already registered.");
        }
    }

    /// <inheritdoc />
    public IDatabaseProvider? GetProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            return null;
        }

        _providers.TryGetValue(providerName.Trim(), out IDatabaseProvider? provider);
        return provider;
    }

    /// <inheritdoc />
    public IDatabaseProvider GetRequiredProvider(string providerName)
    {
        return GetProvider(providerName)
            ?? throw new InvalidOperationException($"Database provider '{providerName}' is not registered.");
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> GetProviderNames() =>
        Array.AsReadOnly(_providers.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray());
}
