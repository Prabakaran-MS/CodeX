namespace CoreX.BankExample.Data;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.DbNexus.Contracts;

internal sealed class BankDatabaseInitializer
{
    private readonly IDatabaseConnectionManager _connections;
    private readonly IDatabaseCommandExecutor _commands;

    public BankDatabaseInitializer(
        IDatabaseConnectionManager connections,
        IDatabaseCommandExecutor commands)
    {
        _connections = connections;
        _commands = commands;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connections
            .OpenConnectionAsync("bank", cancellationToken)
            .ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE TABLE IF NOT EXISTS bank_customers (
    id uuid PRIMARY KEY,
    full_name varchar(160) NOT NULL,
    email varchar(254) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE UNIQUE INDEX IF NOT EXISTS ux_bank_customers_email_normalized
ON bank_customers (lower(email))", cancellationToken: cancellationToken).ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE TABLE IF NOT EXISTS bank_accounts (
    account_number varchar(18) PRIMARY KEY,
    customer_id uuid NOT NULL REFERENCES bank_customers(id) ON DELETE RESTRICT,
    balance numeric(18, 2) NOT NULL DEFAULT 0 CHECK (balance >= 0),
    status varchar(12) NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE', 'CLOSED')),
    opened_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE INDEX IF NOT EXISTS ix_bank_accounts_customer_id
ON bank_accounts (customer_id)", cancellationToken: cancellationToken).ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE TABLE IF NOT EXISTS bank_ledger_entries (
    entry_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    account_number varchar(18) NOT NULL REFERENCES bank_accounts(account_number) ON DELETE RESTRICT,
    transaction_type varchar(12) NOT NULL CHECK (transaction_type IN ('OPENING', 'CREDIT', 'DEBIT')),
    amount numeric(18, 2) NOT NULL CHECK (amount >= 0),
    balance_after numeric(18, 2) NOT NULL CHECK (balance_after >= 0),
    description varchar(240) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
)", cancellationToken: cancellationToken).ConfigureAwait(false);

        await _commands.ExecuteAsync(connection, @"
CREATE INDEX IF NOT EXISTS ix_bank_ledger_account_created
ON bank_ledger_entries (account_number, created_at, entry_id)", cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}
