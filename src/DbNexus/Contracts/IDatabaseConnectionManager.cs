namespace CoreX.DbNexus.Contracts;

using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

/// <summary>Creates and opens connections for named database instances.</summary>
public interface IDatabaseConnectionManager
{
    /// <summary>Looks up a configured instance, resolves its provider, and opens a connection.</summary>
    Task<DbConnection> OpenConnectionAsync(
        string instanceName,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves the provider, opens a connection, and transfers disposal ownership to the caller.</summary>
    Task<DbConnection> OpenConnectionAsync(
        DatabaseConnectionSettings settings,
        CancellationToken cancellationToken = default);
}
