namespace CoreX.BankServer;

using System.Data;
using System.Data.Common;
using CoreX.DbNexus.Contracts;

/// <summary>Details for a beneficiary in the demo bank.</summary>
public sealed record BeneficiaryResponse(Guid Id, string AccountNumber, string Nickname, DateTimeOffset CreatedAt);
/// <summary>Details for a new beneficiary.</summary>
public sealed record CreateBeneficiaryRequest(string AccountNumber, string Nickname);
/// <summary>Details for changing a beneficiary nickname.</summary>
public sealed record UpdateBeneficiaryRequest(string Nickname);
/// <summary>A transfer request; RequestId is an idempotency key supplied by the caller.</summary>
public sealed record CreateTransferRequest(Guid RequestId, string SourceAccount, string DestinationAccount, decimal Amount, string Description);
/// <summary>A transfer and its current status.</summary>
public sealed record TransferResponse(Guid Id, Guid CustomerId, string SourceAccount, string DestinationAccount,
    decimal Amount, string Description, string Status, DateTimeOffset CreatedAt);

internal sealed class TransferRepository
{
    private const decimal MaximumAmount = 9999999999999999.99m;
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;

    public TransferRepository(IDatabaseConnectionManager connections, IDatabaseCommandExecutor commands)
    {
        _connections = connections;
        _commands = commands;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_beneficiaries (
    id uuid PRIMARY KEY,
    customer_id uuid NOT NULL REFERENCES bank_customers(id) ON DELETE RESTRICT,
    account_number varchar(18) NOT NULL REFERENCES bank_accounts(account_number) ON DELETE RESTRICT,
    nickname varchar(80) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (customer_id, account_number)
)", cancellationToken: cancellationToken);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_transfers (
    id uuid PRIMARY KEY,
    customer_id uuid NOT NULL REFERENCES bank_customers(id) ON DELETE RESTRICT,
    source_account varchar(18) NOT NULL REFERENCES bank_accounts(account_number) ON DELETE RESTRICT,
    destination_account varchar(18) NOT NULL REFERENCES bank_accounts(account_number) ON DELETE RESTRICT,
    amount numeric(18,2) NOT NULL CHECK (amount > 0),
    description varchar(240) NOT NULL,
    status varchar(12) NOT NULL CHECK (status IN ('PENDING', 'COMPLETED', 'REJECTED')),
    created_at timestamptz NOT NULL DEFAULT now(),
    resolved_by uuid REFERENCES bank_users(id),
    resolved_at timestamptz
)", cancellationToken: cancellationToken);
        await _commands.ExecuteAsync(connection, @"CREATE INDEX IF NOT EXISTS ix_bank_transfers_pair_status
ON bank_transfers (source_account, destination_account, status)", cancellationToken: cancellationToken);
        await _commands.ExecuteAsync(connection,
            "ALTER TABLE bank_ledger_entries ADD COLUMN IF NOT EXISTS transfer_id uuid",
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<BeneficiaryResponse>> ListBeneficiariesAsync(Guid customerId, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.QueryAsync(connection,
            "SELECT id, account_number, nickname, created_at FROM bank_beneficiaries WHERE customer_id = @customer_id ORDER BY nickname, id",
            MapBeneficiary, new[] { P("customer_id", customerId, DbType.Guid) }, cancellationToken: cancellationToken);
    }

    public async Task<BeneficiaryResponse> AddBeneficiaryAsync(Guid customerId, CreateBeneficiaryRequest request, CancellationToken cancellationToken)
    {
        string account = AccountNumber(request.AccountNumber);
        string nickname = Nickname(request.Nickname);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection, @"INSERT INTO bank_beneficiaries (id, customer_id, account_number, nickname)
SELECT @id, @customer_id, @account, @nickname WHERE EXISTS
    (SELECT 1 FROM bank_accounts WHERE account_number = @account AND status = 'ACTIVE')
ON CONFLICT DO NOTHING RETURNING id, account_number, nickname, created_at",
            MapBeneficiary, new[] { P("id", Guid.NewGuid(), DbType.Guid), P("customer_id", customerId, DbType.Guid),
                P("account", account), P("nickname", nickname) }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? throw new InvalidOperationException("The account is unavailable or already a beneficiary.") : rows[0];
    }

    public async Task<BeneficiaryResponse?> GetBeneficiaryAsync(Guid customerId, Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            "SELECT id, account_number, nickname, created_at FROM bank_beneficiaries WHERE id = @id AND customer_id = @customer_id",
            MapBeneficiary, new[] { P("id", id, DbType.Guid), P("customer_id", customerId, DbType.Guid) },
            cancellationToken: cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<BeneficiaryResponse> UpdateBeneficiaryAsync(Guid customerId, Guid id, string nickname, CancellationToken cancellationToken)
    {
        nickname = Nickname(nickname);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection, @"UPDATE bank_beneficiaries SET nickname = @nickname
WHERE id = @id AND customer_id = @customer_id RETURNING id, account_number, nickname, created_at",
            MapBeneficiary, new[] { P("id", id, DbType.Guid), P("customer_id", customerId, DbType.Guid),
                P("nickname", nickname) }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? throw new InvalidOperationException("Beneficiary was not found.") : rows[0];
    }

    public async Task DeleteBeneficiaryAsync(Guid customerId, Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        int changed = await _commands.ExecuteAsync(connection,
            "DELETE FROM bank_beneficiaries WHERE id = @id AND customer_id = @customer_id",
            new[] { P("id", id, DbType.Guid), P("customer_id", customerId, DbType.Guid) }, cancellationToken: cancellationToken);
        if (changed != 1) throw new InvalidOperationException("Beneficiary was not found.");
    }

    public async Task<TransferResponse> CreateAsync(Guid customerId, CreateTransferRequest request, CancellationToken cancellationToken)
    {
        if (request.RequestId == Guid.Empty) throw new ArgumentException("A unique request ID is required.");
        string source = AccountNumber(request.SourceAccount);
        string destination = AccountNumber(request.DestinationAccount);
        if (source == destination) throw new ArgumentException("Source and destination must differ.");
        if (request.Amount <= 0 || request.Amount > MaximumAmount || decimal.Round(request.Amount, 2) != request.Amount)
            throw new ArgumentException("Amount must be positive and have at most two decimal places.");
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 240)
            throw new ArgumentException("A description of at most 240 characters is required.");
        string description = request.Description.Trim();

        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.ExecuteInTransactionAsync(connection, async (conn, transaction, token) =>
        {
            long lockKey = BitConverter.ToInt64(request.RequestId.ToByteArray(), 0);
            await _commands.ExecuteAsync(conn, "SELECT pg_advisory_xact_lock(@lock_key)",
                new[] { P("lock_key", lockKey, DbType.Int64) }, transaction, token);
            var existing = await FindAsync(conn, transaction, request.RequestId, token);
            if (existing is not null)
            {
                if (existing.CustomerId != customerId || existing.SourceAccount != source ||
                    existing.DestinationAccount != destination || existing.Amount != request.Amount ||
                    existing.Description != description)
                    throw new InvalidOperationException("Request ID was already used for a different transfer.");
                return existing;
            }

            var accounts = await LockAccountsAsync(conn, transaction, source, destination, token);
            ValidateAccounts(accounts, customerId, source, destination, request.Amount);
            var prior = await _commands.QueryAsync(conn,
                "SELECT status FROM bank_transfers WHERE source_account = @source AND destination_account = @destination AND status IN ('PENDING', 'COMPLETED')",
                reader => reader.GetString(0), Pair(source, destination), transaction, token);
            if (prior.Contains("PENDING"))
                throw new InvalidOperationException("A transfer to this account is awaiting approval.");
            bool needsApproval = request.Amount > 5000m && !prior.Contains("COMPLETED");
            string status = needsApproval ? "PENDING" : "COMPLETED";
            var rows = await _commands.QueryAsync(conn, @"INSERT INTO bank_transfers
(id, customer_id, source_account, destination_account, amount, description, status)
VALUES (@id, @customer_id, @source, @destination, @amount, @description, @status)
RETURNING id, customer_id, source_account, destination_account, amount, description, status, created_at",
                MapTransfer, new[] { P("id", request.RequestId, DbType.Guid), P("customer_id", customerId, DbType.Guid),
                    P("source", source), P("destination", destination), P("amount", request.Amount, DbType.Decimal),
                    P("description", description), P("status", status) }, transaction, token);
            if (!needsApproval)
                await ApplyAsync(conn, transaction, rows[0], accounts, token);
            return rows[0];
        }, IsolationLevel.ReadCommitted, cancellationToken);
    }

    public async Task<IReadOnlyList<TransferResponse>> ListAsync(Guid? customerId, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.QueryAsync(connection, @"SELECT id, customer_id, source_account, destination_account, amount, description, status, created_at
FROM bank_transfers WHERE (@customer_id IS NULL OR customer_id = @customer_id) ORDER BY created_at DESC, id",
            MapTransfer, new[] { P("customer_id", customerId, DbType.Guid) }, cancellationToken: cancellationToken);
    }

    public async Task<TransferResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await FindAsync(connection, null, id, cancellationToken);
    }

    public async Task<TransferResponse> ResolveAsync(Guid id, Guid managerId, bool approve, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.ExecuteInTransactionAsync(connection, async (conn, transaction, token) =>
        {
            var rows = await _commands.QueryAsync(conn, @"SELECT id, customer_id, source_account, destination_account, amount, description, status, created_at
FROM bank_transfers WHERE id = @id FOR UPDATE", MapTransfer, new[] { P("id", id, DbType.Guid) }, transaction, token);
            if (rows.Count == 0 || rows[0].Status != "PENDING")
                throw new InvalidOperationException("Pending transfer was not found.");
            TransferResponse transfer = rows[0];
            if (approve)
            {
                var accounts = await LockAccountsAsync(conn, transaction, transfer.SourceAccount, transfer.DestinationAccount, token);
                ValidateAccounts(accounts, transfer.CustomerId, transfer.SourceAccount, transfer.DestinationAccount, transfer.Amount);
                await ApplyAsync(conn, transaction, transfer, accounts, token);
            }
            var updated = await _commands.QueryAsync(conn, @"UPDATE bank_transfers SET status = @status, resolved_by = @manager, resolved_at = now()
WHERE id = @id RETURNING id, customer_id, source_account, destination_account, amount, description, status, created_at",
                MapTransfer, new[] { P("id", id, DbType.Guid), P("manager", managerId, DbType.Guid),
                    P("status", approve ? "COMPLETED" : "REJECTED") }, transaction, token);
            return updated[0];
        }, IsolationLevel.ReadCommitted, cancellationToken);
    }

    private async Task<TransferResponse?> FindAsync(DbConnection connection, DbTransaction? transaction, Guid id, CancellationToken cancellationToken)
    {
        var rows = await _commands.QueryAsync(connection, @"SELECT id, customer_id, source_account, destination_account, amount, description, status, created_at
FROM bank_transfers WHERE id = @id", MapTransfer, new[] { P("id", id, DbType.Guid) }, transaction, cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    private Task<IReadOnlyList<AccountState>> LockAccountsAsync(DbConnection connection, DbTransaction transaction,
        string source, string destination, CancellationToken cancellationToken) =>
        _commands.QueryAsync(connection, @"SELECT account_number, customer_id, balance, status FROM bank_accounts
WHERE account_number IN (@source, @destination) ORDER BY account_number FOR UPDATE",
            reader => new AccountState(reader.GetString(0), reader.GetGuid(1), reader.GetDecimal(2), reader.GetString(3)),
            Pair(source, destination), transaction, cancellationToken);

    private static void ValidateAccounts(IReadOnlyList<AccountState> accounts, Guid customerId, string source, string destination, decimal amount)
    {
        var from = accounts.FirstOrDefault(account => account.Number == source);
        var to = accounts.FirstOrDefault(account => account.Number == destination);
        if (from is null || to is null || from.CustomerId != customerId || from.Status != "ACTIVE" || to.Status != "ACTIVE")
            throw new InvalidOperationException("An eligible source or destination account was not found.");
        if (from.Balance < amount) throw new InvalidOperationException("Insufficient funds.");
        if (to.Balance > MaximumAmount - amount) throw new InvalidOperationException("The destination balance exceeds its limit.");
    }

    private async Task ApplyAsync(DbConnection connection, DbTransaction transaction, TransferResponse transfer,
        IReadOnlyList<AccountState> accounts, CancellationToken cancellationToken)
    {
        decimal sourceBalance = accounts.Single(account => account.Number == transfer.SourceAccount).Balance - transfer.Amount;
        decimal destinationBalance = accounts.Single(account => account.Number == transfer.DestinationAccount).Balance + transfer.Amount;
        await _commands.ExecuteAsync(connection, "UPDATE bank_accounts SET balance = @balance WHERE account_number = @account",
            new[] { P("balance", sourceBalance, DbType.Decimal), P("account", transfer.SourceAccount) }, transaction, cancellationToken);
        await _commands.ExecuteAsync(connection, "UPDATE bank_accounts SET balance = @balance WHERE account_number = @account",
            new[] { P("balance", destinationBalance, DbType.Decimal), P("account", transfer.DestinationAccount) }, transaction, cancellationToken);
        await _commands.ExecuteAsync(connection, @"INSERT INTO bank_ledger_entries
(account_number, transaction_type, amount, balance_after, description, transfer_id)
VALUES (@source, 'DEBIT', @amount, @source_balance, @description, @id),
       (@destination, 'CREDIT', @amount, @destination_balance, @description, @id)",
            new[] { P("source", transfer.SourceAccount), P("destination", transfer.DestinationAccount),
                P("amount", transfer.Amount, DbType.Decimal), P("source_balance", sourceBalance, DbType.Decimal),
                P("destination_balance", destinationBalance, DbType.Decimal), P("description", transfer.Description),
                P("id", transfer.Id, DbType.Guid) }, transaction, cancellationToken);
    }

    private static string AccountNumber(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 18
            ? value.Trim()
            : throw new ArgumentException("A valid account number is required.");

    private static string Nickname(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 80
            ? value.Trim()
            : throw new ArgumentException("A nickname of at most 80 characters is required.");

    private static BeneficiaryResponse MapBeneficiary(DbDataReader reader) =>
        new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetFieldValue<DateTimeOffset>(3));

    private static TransferResponse MapTransfer(DbDataReader reader) =>
        new(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3),
            reader.GetDecimal(4), reader.GetString(5), reader.GetString(6), reader.GetFieldValue<DateTimeOffset>(7));

    private static DatabaseParameter[] Pair(string source, string destination) =>
        new[] { P("source", source), P("destination", destination) };

    private static DatabaseParameter P(string name, object? value, DbType? type = null) => new(name, value, type);

    private sealed record AccountState(string Number, Guid CustomerId, decimal Balance, string Status);
}
