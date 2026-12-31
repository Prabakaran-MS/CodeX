# CoreX.DbNexus.PostgreSql

PostgreSQL provider for CoreX.DbNexus, implemented with Npgsql. The provider currently supplies pooled Npgsql connection creation and reports support for connections, SQL execution, transactions, and a `SELECT 1` health check.

It does not yet implement database lifecycle administration, schema/migrations, bulk operations, backups, maintenance, security administration, replication, or failover. Those capabilities must not be inferred from PostgreSQL itself; they will be advertised only when implemented here.

Register with `AddDbNexusPostgreSql`, provide named settings through `DbNexusOptions`, and keep connection strings in a secret store or environment variable. Never log the connection string.
