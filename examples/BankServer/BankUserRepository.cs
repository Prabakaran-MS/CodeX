namespace CoreX.BankServer;

using System.Data;
using CoreX.DbNexus.Contracts;
using Microsoft.AspNetCore.Identity;

internal sealed record BankUser(Guid Id, string Username, string Role, Guid? CustomerId, string PasswordHash, bool Enabled);

/// <summary>Public, non-secret information about a demo login.</summary>
public sealed record BankUserResponse(Guid Id, string Username, string Role, Guid? CustomerId, bool Enabled);

/// <summary>Details for a new demo login.</summary>
public sealed record CreateBankUserRequest(string Username, string Password, string Role, Guid? CustomerId);

internal sealed class BankUserRepository
{
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;
    private readonly IPasswordHasher<BankUser> _hasher;

    public BankUserRepository(IDatabaseConnectionManager connections, IDatabaseCommandExecutor commands, IPasswordHasher<BankUser> hasher)
    {
        _connections = connections;
        _commands = commands;
        _hasher = hasher;
    }

    public async Task InitializeAsync(string username, string password, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_users (
    id uuid PRIMARY KEY,
    username varchar(80) NOT NULL,
    password_hash text NOT NULL,
    role varchar(16) NOT NULL CHECK (role IN ('Manager', 'Employee', 'Customer')),
    customer_id uuid REFERENCES bank_customers(id) ON DELETE RESTRICT,
    enabled boolean NOT NULL DEFAULT true,
    CHECK ((role = 'Customer') = (customer_id IS NOT NULL))
)", cancellationToken: cancellationToken);
        await _commands.ExecuteAsync(connection,
            "CREATE UNIQUE INDEX IF NOT EXISTS ux_bank_users_username ON bank_users (lower(username))",
            cancellationToken: cancellationToken);
        ValidateCredentials(username, password);
        var manager = new BankUser(Guid.NewGuid(), username.Trim(), "Manager", null, "", true);
        string hash = _hasher.HashPassword(manager, password);
        await _commands.ExecuteAsync(connection,
            "INSERT INTO bank_users (id, username, password_hash, role) VALUES (@id, @username, @hash, 'Manager') ON CONFLICT DO NOTHING",
            new[] { P("id", manager.Id, DbType.Guid), P("username", manager.Username), P("hash", hash) },
            cancellationToken: cancellationToken);
    }

    public async Task<BankUser?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            "SELECT id, username, role, customer_id, password_hash, enabled FROM bank_users WHERE lower(username) = lower(@username)",
            Map, new[] { P("username", username.Trim()) }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    public bool VerifyPassword(BankUser user, string password) =>
        user.Enabled && _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    public async Task<BankUserResponse> CreateAsync(CreateBankUserRequest request, CancellationToken cancellationToken)
    {
        ValidateCredentials(request.Username, request.Password);
        if (request.Role is not ("Manager" or "Employee" or "Customer") ||
            (request.Role == "Customer") != request.CustomerId.HasValue)
            throw new ArgumentException("Choose a valid role and provide a customer ID only for a customer login.");
        var user = new BankUser(Guid.NewGuid(), request.Username.Trim(), request.Role, request.CustomerId, "", true);
        string hash = _hasher.HashPassword(user, request.Password);
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            @"INSERT INTO bank_users (id, username, password_hash, role, customer_id)
SELECT @id, @username, @hash, @role, @customer_id
WHERE @customer_id IS NULL OR EXISTS (SELECT 1 FROM bank_customers WHERE id = @customer_id)
ON CONFLICT DO NOTHING
RETURNING id, username, role, customer_id, enabled",
            reader => new BankUserResponse(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetGuid(3), reader.GetBoolean(4)),
            new[] { P("id", user.Id, DbType.Guid), P("username", user.Username), P("hash", hash),
                P("role", user.Role), P("customer_id", user.CustomerId, DbType.Guid) },
            cancellationToken: cancellationToken);
        if (rows.Count == 0)
            throw new InvalidOperationException("The username already exists or the customer was not found.");
        return rows[0];
    }

    public async Task<IReadOnlyList<BankUserResponse>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.QueryAsync(connection,
            "SELECT id, username, role, customer_id, enabled FROM bank_users ORDER BY username",
            reader => new BankUserResponse(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetGuid(3), reader.GetBoolean(4)),
            cancellationToken: cancellationToken);
    }

    public async Task<BankUserResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            "SELECT id, username, role, customer_id, enabled FROM bank_users WHERE id = @id",
            reader => new BankUserResponse(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetGuid(3), reader.GetBoolean(4)),
            new[] { P("id", id, DbType.Guid) }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    private static BankUser Map(System.Data.Common.DbDataReader reader) =>
        new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetGuid(3), reader.GetString(4), reader.GetBoolean(5));

    private static void ValidateCredentials(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 80)
            throw new ArgumentException("A username of at most 80 characters is required.");
        if (string.IsNullOrWhiteSpace(password) || password.Length > 1024)
            throw new ArgumentException("A non-empty password of at most 1024 characters is required.");
    }

    private static DatabaseParameter P(string name, object? value, DbType? type = null) => new(name, value, type);
}
