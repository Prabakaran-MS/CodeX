namespace CoreX.DbNexus.Contracts;

using System.Data.Common;

/// <summary>Provider-specific connection construction and capability declaration.</summary>
public interface IDatabaseProvider
{
    /// <summary>Gets the stable provider key, such as <c>postgresql</c>.</summary>
    string Name { get; }

    /// <summary>Gets only the capabilities supported by this implementation.</summary>
    DatabaseProviderCapabilities Capabilities { get; }

    /// <summary>Creates an unopened connection for validated settings.</summary>
    DbConnection CreateConnection(DatabaseConnectionSettings settings);
}
