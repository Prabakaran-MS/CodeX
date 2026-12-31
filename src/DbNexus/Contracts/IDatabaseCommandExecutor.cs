namespace CoreX.DbNexus.Contracts;

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

/// <summary>Executes parameterized SQL against an already-open connection.</summary>
public interface IDatabaseCommandExecutor
{
    /// <summary>Executes a non-query SQL command.</summary>
    Task<int> ExecuteAsync(
        DbConnection connection,
        string commandText,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default);

    /// <summary>Executes a query and maps each row into a result object.</summary>
    Task<IReadOnlyList<TResult>> QueryAsync<TResult>(
        DbConnection connection,
        string commandText,
        Func<DbDataReader, TResult> map,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default);

    /// <summary>Streams query rows, keeping the reader open until enumeration completes or is canceled.</summary>
    IAsyncEnumerable<TResult> StreamAsync<TResult>(
        DbConnection connection,
        string commandText,
        Func<DbDataReader, TResult> map,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default);

    /// <summary>Runs the callback in a transaction and commits only when it completes successfully.</summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        DbConnection connection,
        Func<DbConnection, DbTransaction, CancellationToken, Task<TResult>> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default);
}
