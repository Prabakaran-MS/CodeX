namespace CoreX.BankServer;

using System.Data;
using System.Globalization;
using CoreX.DbNexus.Contracts;

public sealed class BankRepository
{
    private const decimal MaximumAmount = 9999999999999999.99m;
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;

    public BankRepository(
        IDatabaseConnectionManager connections,
        IDatabaseCommandExecutor commands)
    {
        _connections = connections;
        _commands = commands;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_customers (
    id uuid PRIMARY KEY,
    full_name varchar(160) NOT NULL,
    email varchar(254) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE UNIQUE INDEX IF NOT EXISTS ux_bank_customers_email_normalized
ON bank_customers (lower(email))", cancellationToken: cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_accounts (
    account_number varchar(18) PRIMARY KEY,
    customer_id uuid NOT NULL REFERENCES bank_customers(id) ON DELETE RESTRICT,
    balance numeric(18, 2) NOT NULL DEFAULT 0 CHECK (balance >= 0),
    status varchar(12) NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE', 'CLOSED')),
    opened_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE INDEX IF NOT EXISTS ix_bank_accounts_customer_id
ON bank_accounts (customer_id)", cancellationToken: cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_ledger_entries (
    entry_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    account_number varchar(18) NOT NULL REFERENCES bank_accounts(account_number) ON DELETE RESTRICT,
    transaction_type varchar(12) NOT NULL CHECK (transaction_type IN ('OPENING', 'CREDIT', 'DEBIT')),
    amount numeric(18, 2) NOT NULL CHECK (amount >= 0),
    balance_after numeric(18, 2) NOT NULL CHECK (balance_after >= 0),
    description varchar(240) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);
        await _commands.ExecuteAsync(connection, @"CREATE INDEX IF NOT EXISTS ix_bank_ledger_account_created
ON bank_ledger_entries (account_number, created_at, entry_id)", cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCustomer(request.FullName, request.Email);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        Guid id = Guid.NewGuid();
        var rows = await _commands.QueryAsync(connection,
            "INSERT INTO bank_customers (id, full_name, email) VALUES (@id, @full_name, @email) RETURNING id, full_name, email, created_at",
            MapCustomer,
            new[] { P("id", id, DbType.Guid), P("full_name", request.FullName.Trim()), P("email", request.Email.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows[0];
    }

    public async Task<IReadOnlyList<CustomerResponse>> ListCustomersAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.QueryAsync(connection,
            "SELECT id, full_name, email, created_at FROM bank_customers ORDER BY full_name, id",
            MapCustomer, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task<CustomerResponse?> GetCustomerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        var rows = await _commands.QueryAsync(connection,
            "SELECT id, full_name, email, created_at FROM bank_customers WHERE id = @id",
            MapCustomer, new[] { P("id", id, DbType.Guid) }, cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<CustomerResponse> UpdateCustomerAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCustomer(request.FullName, request.Email);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        var rows = await _commands.QueryAsync(connection,
            "UPDATE bank_customers SET full_name = @full_name, email = @email WHERE id = @id RETURNING id, full_name, email, created_at",
            MapCustomer,
            new[] { P("id", id, DbType.Guid), P("full_name", request.FullName.Trim()), P("email", request.Email.Trim()) },
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? throw new InvalidOperationException("Customer was not found.") : rows[0];
    }

    public async Task DeleteCustomerAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        int deleted = await _commands.ExecuteAsync(connection,
            "DELETE FROM bank_customers WHERE id = @id AND NOT EXISTS (SELECT 1 FROM bank_accounts WHERE customer_id = @id)",
            new[] { P("id", id, DbType.Guid) }, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (deleted == 0) throw new InvalidOperationException("Customer was not found or still has bank accounts.");
    }

    public async Task<AccountResponse> OpenAccountAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        string accountNumber = "IN" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..16].ToUpperInvariant();
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.ExecuteInTransactionAsync(connection,
            async (transactionConnection, transaction, token) =>
            {
                var rows = await _commands.QueryAsync(transactionConnection,
                    "INSERT INTO bank_accounts (account_number, customer_id) SELECT @account_number, @customer_id WHERE EXISTS (SELECT 1 FROM bank_customers WHERE id = @customer_id) RETURNING account_number, customer_id, balance, status, opened_at",
                    MapAccount,
                    new[] { P("account_number", accountNumber), P("customer_id", customerId, DbType.Guid) },
                    transaction, token).ConfigureAwait(false);
                if (rows.Count == 0) throw new InvalidOperationException("Customer was not found.");
                await _commands.ExecuteAsync(transactionConnection,
                    "INSERT INTO bank_ledger_entries (account_number, transaction_type, amount, balance_after, description) VALUES (@account_number, 'OPENING', 0, 0, 'Account opened')",
                    new[] { P("account_number", accountNumber) }, transaction, token).ConfigureAwait(false);
                return rows[0];
            }, IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AccountResponse>> ListAccountsAsync(Guid? customerId = null, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.QueryAsync(connection,
            "SELECT account_number, customer_id, balance, status, opened_at FROM bank_accounts WHERE (@customer_id IS NULL OR customer_id = @customer_id) ORDER BY opened_at, account_number",
            MapAccount, new[] { P("customer_id", customerId, DbType.Guid) }, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    public async Task CloseAccountAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        int updated = await _commands.ExecuteAsync(connection,
            "UPDATE bank_accounts SET status = 'CLOSED' WHERE account_number = @account_number AND status = 'ACTIVE'",
            new[] { P("account_number", accountNumber.Trim()) }, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (updated == 0) throw new InvalidOperationException("Active account was not found.");
    }

    public Task<decimal> CreditAsync(string accountNumber, TransactionRequest request, CancellationToken cancellationToken = default) =>
        PostTransactionAsync(accountNumber, request, true, cancellationToken);

    public Task<decimal> DebitAsync(string accountNumber, TransactionRequest request, CancellationToken cancellationToken = default) =>
        PostTransactionAsync(accountNumber, request, false, cancellationToken);

    public async Task<IReadOnlyList<PassbookEntryResponse>> GetPassbookAsync(string accountNumber, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.QueryAsync(connection,
            "SELECT entry_id, transaction_type, amount, balance_after, description, created_at FROM bank_ledger_entries WHERE account_number = @account_number ORDER BY created_at, entry_id",
            reader => new PassbookEntryResponse(reader.GetInt64(0), reader.GetString(1), reader.GetDecimal(2), reader.GetDecimal(3), reader.GetString(4), reader.GetFieldValue<DateTimeOffset>(5)),
            new[] { P("account_number", accountNumber.Trim()) }, cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task<decimal> PostTransactionAsync(string accountNumber, TransactionRequest request, bool isCredit, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0 || request.Amount > MaximumAmount || decimal.Round(request.Amount, 2) != request.Amount)
            throw new ArgumentOutOfRangeException(nameof(request.Amount), "Amount must be positive and have at most two decimal places.");
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 240)
            throw new ArgumentException("A description of at most 240 characters is required.");

        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken).ConfigureAwait(false);
        return await _commands.ExecuteInTransactionAsync(connection,
            async (transactionConnection, transaction, token) =>
            {
                var rows = await _commands.QueryAsync(transactionConnection,
                    "SELECT balance, status FROM bank_accounts WHERE account_number = @account_number FOR UPDATE",
                    reader => new AccountBalance(reader.GetDecimal(0), reader.GetString(1)),
                    new[] { P("account_number", accountNumber.Trim()) }, transaction, token).ConfigureAwait(false);
                if (rows.Count == 0 || rows[0].Status != "ACTIVE") throw new InvalidOperationException("Active account was not found.");
                decimal balance = isCredit ? rows[0].Balance + request.Amount : rows[0].Balance - request.Amount;
                if (balance < 0) throw new InvalidOperationException("Insufficient funds.");
                if (balance > MaximumAmount) throw new InvalidOperationException("The resulting balance exceeds the account limit.");
                await _commands.ExecuteAsync(transactionConnection,
                    "UPDATE bank_accounts SET balance = @balance WHERE account_number = @account_number",
                    new[] { P("balance", balance, DbType.Decimal), P("account_number", accountNumber.Trim()) }, transaction, token).ConfigureAwait(false);
                await _commands.ExecuteAsync(transactionConnection,
                    "INSERT INTO bank_ledger_entries (account_number, transaction_type, amount, balance_after, description) VALUES (@account_number, @transaction_type, @amount, @balance, @description)",
                    new[] {
                        P("account_number", accountNumber.Trim()),
                        P("transaction_type", isCredit ? "CREDIT" : "DEBIT"),
                        P("amount", request.Amount, DbType.Decimal),
                        P("balance", balance, DbType.Decimal),
                        P("description", request.Description.Trim())
                    }, transaction, token).ConfigureAwait(false);
                return balance;
            }, IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
    }

    private static CustomerResponse MapCustomer(System.Data.Common.DbDataReader reader) =>
        new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3));

    private static AccountResponse MapAccount(System.Data.Common.DbDataReader reader) =>
        new(reader.GetString(0), reader.GetGuid(1), reader.GetDecimal(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4));

    internal static void ValidateCustomer(string fullName, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 160)
            throw new ArgumentException("Customer name is required and must be at most 160 characters.");
        if (string.IsNullOrWhiteSpace(email) || email.Trim().Length > 254 || !email.Contains('@'))
            throw new ArgumentException("A valid customer email address is required.");
    }

    private static DatabaseParameter P(string name, object? value, DbType? type = null) =>
        new DatabaseParameter(name, value, type);

    private sealed record AccountBalance(decimal Balance, string Status);
}
