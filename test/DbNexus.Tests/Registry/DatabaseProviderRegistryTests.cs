using System;
using System.Collections.Generic;
using System.Data.Common;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.Registry;
using Xunit;

namespace CoreX.DbNexus.Tests.Registry;

public sealed class DatabaseProviderRegistryTests
{
    [Fact]
    public void Registry_ResolvesProvidersWithoutCaseSensitivity()
    {
        var provider = new TestProvider("postgresql");
        var registry = new DatabaseProviderRegistry(new[] { provider });

        Assert.Same(provider, registry.GetProvider("POSTGRESQL"));
        Assert.Same(provider, registry.GetRequiredProvider("PostgreSql"));
        Assert.Equal(new[] { "postgresql" }, registry.GetProviderNames());
    }

    [Fact]
    public void Registry_RejectsDuplicateProviderNames()
    {
        var registry = new DatabaseProviderRegistry(new[] { new TestProvider("postgresql") });

        Assert.Throws<InvalidOperationException>(() => registry.Register(new TestProvider("PostgreSQL")));
    }

    [Fact]
    public void Registry_ReportsUnknownProvider()
    {
        var registry = new DatabaseProviderRegistry(Array.Empty<IDatabaseProvider>());

        Assert.Null(registry.GetProvider("missing"));
        Assert.Throws<InvalidOperationException>(() => registry.GetRequiredProvider("missing"));
    }

    private sealed class TestProvider : IDatabaseProvider
    {
        public TestProvider(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public DatabaseProviderCapabilities Capabilities => DatabaseProviderCapabilities.None;

        public DbConnection CreateConnection(DatabaseConnectionSettings settings) =>
            throw new NotSupportedException();
    }
}
