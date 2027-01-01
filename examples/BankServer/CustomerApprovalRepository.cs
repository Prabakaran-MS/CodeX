namespace CoreX.BankServer;

using System.Data;
using System.Data.Common;
using CoreX.DbNexus.Contracts;

/// <summary>A submitted customer-record change and its approval status.</summary>
public sealed record CustomerApprovalResponse(Guid Id, string Operation, Guid? CustomerId, string? FullName,
    string? Email, Guid RequestedBy, string Status, DateTimeOffset CreatedAt);

internal sealed class CustomerApprovalRepository
{
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;

    public CustomerApprovalRepository(IDatabaseConnectionManager connections, IDatabaseCommandExecutor commands)
    {
        _connections = connections;
        _commands = commands;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        await _commands.ExecuteAsync(connection, @"CREATE TABLE IF NOT EXISTS bank_customer_approvals (
    id uuid PRIMARY KEY,
    operation varchar(10) NOT NULL CHECK (operation IN ('CREATE', 'UPDATE', 'DELETE')),
    customer_id uuid,
    full_name varchar(160),
    email varchar(254),
    requested_by uuid NOT NULL REFERENCES bank_users(id),
    status varchar(10) NOT NULL CHECK (status IN ('PENDING', 'APPROVED', 'REJECTED')),
    created_at timestamptz NOT NULL DEFAULT now(),
    resolved_by uuid REFERENCES bank_users(id),
    resolved_at timestamptz
)", cancellationToken: cancellationToken);
    }

    public async Task<CustomerApprovalResponse> SubmitAsync(string operation, Guid? customerId, string? fullName,
        string? email, Guid requestedBy, CancellationToken cancellationToken)
    {
        if (operation is not ("CREATE" or "UPDATE" or "DELETE") ||
            (operation == "CREATE") == customerId.HasValue)
            throw new ArgumentException("Invalid customer change.");
        if (operation != "DELETE")
            BankRepository.ValidateCustomer(fullName!, email!);
        Guid id = Guid.NewGuid();
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            @"INSERT INTO bank_customer_approvals (id, operation, customer_id, full_name, email, requested_by, status)
SELECT @id, @operation, @customer_id, @full_name, @email, @requested_by, 'PENDING'
WHERE @customer_id IS NULL OR EXISTS (SELECT 1 FROM bank_customers WHERE id = @customer_id)
RETURNING id, operation, customer_id, full_name, email, requested_by, status, created_at",
            Map, new[] { P("id", id, DbType.Guid), P("operation", operation), P("customer_id", customerId, DbType.Guid),
                P("full_name", fullName?.Trim()), P("email", email?.Trim()), P("requested_by", requestedBy, DbType.Guid) },
            cancellationToken: cancellationToken);
        return rows.Count == 0 ? throw new InvalidOperationException("Customer was not found.") : rows[0];
    }

    public async Task<IReadOnlyList<CustomerApprovalResponse>> ListAsync(Guid? requestedBy, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.QueryAsync(connection,
            @"SELECT id, operation, customer_id, full_name, email, requested_by, status, created_at
FROM bank_customer_approvals WHERE (@requested_by IS NULL OR requested_by = @requested_by)
ORDER BY created_at, id",
            Map, new[] { P("requested_by", requestedBy, DbType.Guid) }, cancellationToken: cancellationToken);
    }

    public async Task<CustomerApprovalResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        var rows = await _commands.QueryAsync(connection,
            "SELECT id, operation, customer_id, full_name, email, requested_by, status, created_at FROM bank_customer_approvals WHERE id = @id",
            Map, new[] { P("id", id, DbType.Guid) }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<CustomerApprovalResponse> ResolveAsync(Guid id, Guid managerId, bool approve, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenConnectionAsync("bank", cancellationToken);
        return await _commands.ExecuteInTransactionAsync(connection, async (conn, transaction, token) =>
        {
            var requests = await _commands.QueryAsync(conn,
                "SELECT id, operation, customer_id, full_name, email, requested_by, status, created_at FROM bank_customer_approvals WHERE id = @id FOR UPDATE",
                Map, new[] { P("id", id, DbType.Guid) }, transaction, token);
            if (requests.Count == 0 || requests[0].Status != "PENDING")
                throw new InvalidOperationException("Pending approval was not found.");
            CustomerApprovalResponse request = requests[0];
            Guid? customerId = request.CustomerId;
            if (approve)
                customerId = await ApplyAsync(conn, transaction, request, token);
            var rows = await _commands.QueryAsync(conn,
                @"UPDATE bank_customer_approvals SET status = @status, customer_id = @customer_id, resolved_by = @manager, resolved_at = now()
WHERE id = @id RETURNING id, operation, customer_id, full_name, email, requested_by, status, created_at",
                Map, new[] { P("status", approve ? "APPROVED" : "REJECTED"), P("manager", managerId, DbType.Guid),
                    P("customer_id", customerId, DbType.Guid), P("id", id, DbType.Guid) }, transaction, token);
            return rows[0];
        }, IsolationLevel.ReadCommitted, cancellationToken);
    }

    private async Task<Guid> ApplyAsync(DbConnection connection, DbTransaction transaction, CustomerApprovalResponse request, CancellationToken cancellationToken)
    {
        Guid customerId = request.CustomerId ?? Guid.NewGuid();
        var parameters = new[] { P("id", customerId, DbType.Guid),
            P("full_name", request.FullName), P("email", request.Email) };
        string sql = request.Operation switch
        {
            "CREATE" => "INSERT INTO bank_customers (id, full_name, email) VALUES (@id, @full_name, @email)",
            "UPDATE" => "UPDATE bank_customers SET full_name = @full_name, email = @email WHERE id = @id",
            "DELETE" => "DELETE FROM bank_customers WHERE id = @id AND NOT EXISTS (SELECT 1 FROM bank_accounts WHERE customer_id = @id)",
            _ => throw new InvalidOperationException("Unsupported customer change.")
        };
        int changed = await _commands.ExecuteAsync(connection, sql, parameters, transaction, cancellationToken);
        if (changed != 1) throw new InvalidOperationException("Customer was not found or still has bank accounts.");
        return customerId;
    }

    private static CustomerApprovalResponse Map(DbDataReader reader) =>
        new(reader.GetGuid(0), reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetGuid(2),
            reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.GetGuid(5), reader.GetString(6), reader.GetFieldValue<DateTimeOffset>(7));

    private static DatabaseParameter P(string name, object? value, DbType? type = null) => new(name, value, type);
}
