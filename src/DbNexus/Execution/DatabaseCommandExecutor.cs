namespace CoreX.DbNexus.Execution;

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using CoreX.DbNexus.Contracts;

/// <summary>Provider-neutral ADO.NET command execution with parameter binding and transactions.</summary>
public sealed class DatabaseCommandExecutor : IDatabaseCommandExecutor
{
    /// <inheritdoc />
    public async Task<int> ExecuteAsync(
        DbConnection connection,
        string commandText,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        ValidateConnectionAndText(connection, commandText);
        await using DbCommand command = CreateCommand(connection, commandText, parameters, transaction);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TResult>> QueryAsync<TResult>(
        DbConnection connection,
        string commandText,
        Func<DbDataReader, TResult> map,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        if (map is null)
        {
            throw new ArgumentNullException(nameof(map));
        }

        var rows = new List<TResult>();
        await foreach (TResult row in StreamAsync(
            connection,
            commandText,
            map,
            parameters,
            transaction,
            cancellationToken).ConfigureAwait(false))
        {
            rows.Add(row);
        }

        return rows.AsReadOnly();
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<TResult> StreamAsync<TResult>(
        DbConnection connection,
        string commandText,
        Func<DbDataReader, TResult> map,
        IEnumerable<DatabaseParameter>? parameters = null,
        DbTransaction? transaction = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ValidateConnectionAndText(connection, commandText);
        if (map is null)
        {
            throw new ArgumentNullException(nameof(map));
        }

        await using DbCommand command = CreateCommand(connection, commandText, parameters, transaction);
        await using DbDataReader reader = await command
            .ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken)
            .ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return map(reader);
        }
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        DbConnection connection,
        Func<DbConnection, DbTransaction, CancellationToken, Task<TResult>> operation,
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (connection is null)
        {
            throw new ArgumentNullException(nameof(connection));
        }

        if (operation is null)
        {
            throw new ArgumentNullException(nameof(operation));
        }

        EnsureOpen(connection);
        await using DbTransaction transaction = await connection
            .BeginTransactionAsync(isolationLevel, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            TResult result = await operation(connection, transaction, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return result;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                // Preserve the original operation or commit failure.
            }

            throw;
        }
    }

    private static DbCommand CreateCommand(
        DbConnection connection,
        string commandText,
        IEnumerable<DatabaseParameter>? parameters,
        DbTransaction? transaction)
    {
        EnsureOpen(connection);
        if (transaction is not null && !ReferenceEquals(transaction.Connection, connection))
        {
            throw new ArgumentException("The transaction belongs to a different connection.", nameof(transaction));
        }

        DbCommand command = connection.CreateCommand();
        command.CommandText = commandText;
        command.Transaction = transaction;

        if (parameters is null)
        {
            return command;
        }

        try
        {
            foreach (DatabaseParameter parameter in parameters)
            {
                if (parameter is null)
                {
                    throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
                }

                DbParameter dbParameter = command.CreateParameter();
                dbParameter.ParameterName = parameter.Name;
                dbParameter.Value = parameter.Value ?? DBNull.Value;
                if (parameter.DbType.HasValue)
                {
                    dbParameter.DbType = parameter.DbType.Value;
                }
                command.Parameters.Add(dbParameter);
            }
        }
        catch
        {
            command.Dispose();
            throw;
        }

        return command;
    }

    private static void ValidateConnectionAndText(DbConnection connection, string commandText)
    {
        if (connection is null)
        {
            throw new ArgumentNullException(nameof(connection));
        }

        if (string.IsNullOrWhiteSpace(commandText))
        {
            throw new ArgumentException("A SQL command is required.", nameof(commandText));
        }
    }

    private static void EnsureOpen(DbConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException("The database connection must be open before executing commands.");
        }
    }
}
