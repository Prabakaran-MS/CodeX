namespace CoreX.BankExample.Data;

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.BankExample.Models;
using CoreX.DbNexus.Contracts;

internal sealed class BankService
{
    private const decimal MaximumAmount = 9999999999999999.99m;
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;

    public BankService(IDatabaseConnectionManager connections, IDatabaseCommandExecutor commands)
    {
        _connections = connections;
        _commands = commands;
    }

    public async Task<BankCustomer> CreateCustomerAsync(
        string fullName,
        string email,
        CancellationToken cancellationToken = default)
    {
        ValidateCustomer(fullName, email);
        Guid id = Guid.NewGuid();
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        IReadOnlyList<BankCustomer> rows = await _commands.QueryAsync(
            connection,
            "INSERT INTO bank_customers (id, full_name, email) VALUES (@id, @full_name, @email) " +
            "RETURNING id, full_name, email, created_at",
            MapCustomer,
            new[] { P("id", id, DbType.Guid), P("full_name", fullName.Trim()), P("email", email.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows[0];
    }

    public async Task<IReadOnlyList<BankCustomer>> ListCustomersAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.QueryAsync(
            connection,
            "SELECT id, full_name, email, created_at FROM bank_customers ORDER BY full_name, id",
            MapCustomer,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<BankCustomer?> GetCustomerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        IReadOnlyList<BankCustomer> rows = await _commands.QueryAsync(
            connection,
            "SELECT id, full_name, email, created_at FROM bank_customers WHERE id = @id",
            MapCustomer,
            new[] { P("id", id, DbType.Guid) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<BankCustomer> UpdateCustomerAsync(
        Guid id,
        string fullName,
        string email,
        CancellationToken cancellationToken = default)
    {
        ValidateCustomer(fullName, email);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        IReadOnlyList<BankCustomer> rows = await _commands.QueryAsync(
            connection,
            "UPDATE bank_customers SET full_name = @full_name, email = @email WHERE id = @id " +
            "RETURNING id, full_name, email, created_at",
            MapCustomer,
            new[] { P("id", id, DbType.Guid), P("full_name", fullName.Trim()), P("email", email.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? throw new InvalidOperationException("Customer was not found.") : rows[0];
    }

    public async Task DeleteCustomerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        int deleted = await _commands.ExecuteAsync(
            connection,
            "DELETE FROM bank_customers WHERE id = @id AND NOT EXISTS " +
            "(SELECT 1 FROM bank_accounts WHERE customer_id = @id)",
            new[] { P("id", id, DbType.Guid) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        if (deleted == 0)
        {
            throw new InvalidOperationException("Customer was not found or still has bank accounts.");
        }
    }

    public async Task<BankAccount> OpenAccountAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        string accountNumber = "IN" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..16].ToUpperInvariant();
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.ExecuteInTransactionAsync(
            connection,
            async (transactionConnection, transaction, token) =>
            {
                IReadOnlyList<BankAccount> rows = await _commands.QueryAsync(
                    transactionConnection,
                    "INSERT INTO bank_accounts (account_number, customer_id) " +
                    "SELECT @account_number, @customer_id WHERE EXISTS " +
                    "(SELECT 1 FROM bank_customers WHERE id = @customer_id) " +
                    "RETURNING account_number, customer_id, balance, status, opened_at",
                    MapAccount,
                    new[] { P("account_number", accountNumber), P("customer_id", customerId, DbType.Guid) },
                    transaction,
                    token).ConfigureAwait(false);
                if (rows.Count == 0)
                {
                    throw new InvalidOperationException("Customer was not found.");
                }

                await _commands.ExecuteAsync(
                    transactionConnection,
                    "INSERT INTO bank_ledger_entries " +
                    "(account_number, transaction_type, amount, balance_after, description) " +
                    "VALUES (@account_number, 'OPENING', 0, 0, 'Account opened')",
                    new[] { P("account_number", accountNumber) },
                    transaction,
                    token).ConfigureAwait(false);
                return rows[0];
            },
            IsolationLevel.ReadCommitted,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<BankAccount>> ListAccountsAsync(
        Guid? customerId = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        string sql = "SELECT account_number, customer_id, balance, status, opened_at FROM bank_accounts " +
                     "WHERE (@customer_id IS NULL OR customer_id = @customer_id) ORDER BY opened_at, account_number";
        return await _commands.QueryAsync(
            connection,
            sql,
            MapAccount,
            new[] { P("customer_id", customerId, DbType.Guid) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task CloseAccountAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        ValidateAccountNumber(accountNumber);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        int updated = await _commands.ExecuteAsync(
            connection,
            "UPDATE bank_accounts SET status = 'CLOSED' WHERE account_number = @account_number AND status = 'ACTIVE'",
            new[] { P("account_number", accountNumber.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        if (updated == 0)
        {
            throw new InvalidOperationException("Active account was not found.");
        }
    }

    public async Task<decimal> CreditAsync(
        string accountNumber,
        decimal amount,
        string description,
        CancellationToken cancellationToken = default) =>
        await PostTransactionAsync(accountNumber, amount, description, isCredit: true, cancellationToken).ConfigureAwait(false);

    public async Task<decimal> DebitAsync(
        string accountNumber,
        decimal amount,
        string description,
        CancellationToken cancellationToken = default) =>
        await PostTransactionAsync(accountNumber, amount, description, isCredit: false, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<PassbookEntry>> GetPassbookAsync(
        string accountNumber,
        CancellationToken cancellationToken = default)
    {
        ValidateAccountNumber(accountNumber);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.QueryAsync(
            connection,
            "SELECT entry_id, transaction_type, amount, balance_after, description, created_at " +
            "FROM bank_ledger_entries WHERE account_number = @account_number ORDER BY created_at, entry_id",
            reader => new PassbookEntry(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetDecimal(2),
                reader.GetDecimal(3),
                reader.GetString(4),
                reader.GetFieldValue<DateTimeOffset>(5)),
            new[] { P("account_number", accountNumber.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task<decimal> PostTransactionAsync(
        string accountNumber,
        decimal amount,
        string description,
        bool isCredit,
        CancellationToken cancellationToken)
    {
        ValidateAccountNumber(accountNumber);
        if (amount <= 0 || amount > MaximumAmount || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive and have at most two decimal places.");
        }

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 240)
        {
            throw new ArgumentException("A description of at most 240 characters is required.", nameof(description));
        }

        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.ExecuteInTransactionAsync(
            connection,
            async (transactionConnection, transaction, token) =>
            {
                IReadOnlyList<AccountBalance> rows = await _commands.QueryAsync(
                    transactionConnection,
                    "SELECT balance, status FROM bank_accounts WHERE account_number = @account_number FOR UPDATE",
                    reader => new AccountBalance(reader.GetDecimal(0), reader.GetString(1)),
                    new[] { P("account_number", accountNumber.Trim()) },
                    transaction,
                    token).ConfigureAwait(false);
                if (rows.Count == 0 || !string.Equals(rows[0].Status, "ACTIVE", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Active account was not found.");
                }

                decimal balance = isCredit ? rows[0].Balance + amount : rows[0].Balance - amount;
                if (balance < 0)
                {
                    throw new InvalidOperationException("Insufficient funds.");
                }
                if (balance > MaximumAmount)
                {
                    throw new InvalidOperationException("The resulting balance exceeds the supported account limit.");
                }

                await _commands.ExecuteAsync(
                    transactionConnection,
                    "UPDATE bank_accounts SET balance = @balance WHERE account_number = @account_number",
                    new[] { P("balance", balance, DbType.Decimal), P("account_number", accountNumber.Trim()) },
                    transaction,
                    token).ConfigureAwait(false);
                await _commands.ExecuteAsync(
                    transactionConnection,
                    "INSERT INTO bank_ledger_entries " +
                    "(account_number, transaction_type, amount, balance_after, description) " +
                    "VALUES (@account_number, @transaction_type, @amount, @balance, @description)",
                    new[]
                    {
                        P("account_number", accountNumber.Trim()),
                        P("transaction_type", isCredit ? "CREDIT" : "DEBIT"),
                        P("amount", amount, DbType.Decimal),
                        P("balance", balance, DbType.Decimal),
                        P("description", description.Trim())
                    },
                    transaction,
                    token).ConfigureAwait(false);
                return balance;
            },
            IsolationLevel.ReadCommitted,
            cancellationToken).ConfigureAwait(false);
    }

    private static BankCustomer MapCustomer(System.Data.Common.DbDataReader reader) => new BankCustomer(
        reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3));

    private static BankAccount MapAccount(System.Data.Common.DbDataReader reader) => new BankAccount(
        reader.GetString(0), reader.GetGuid(1), reader.GetDecimal(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4));

    private static void ValidateCustomer(string fullName, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 160)
        {
            throw new ArgumentException("Customer name is required and must be at most 160 characters.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 254 || !email.Contains('@'))
        {
            throw new ArgumentException("A valid customer email address is required.", nameof(email));
        }
    }

    private static void ValidateAccountNumber(string accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber) || accountNumber.Trim().Length > 18)
        {
            throw new ArgumentException("A valid account number is required.", nameof(accountNumber));
        }
    }

    private static DatabaseParameter P(string name, object? value, DbType? type = null) =>
        new DatabaseParameter(name, value, type);

    private sealed record AccountBalance(decimal Balance, string Status);
}
