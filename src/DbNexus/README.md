# CoreX.DbNexus

CoreX.DbNexus is the provider-independent core for database provider registration, named connection resolution, ADO.NET parameterized execution, streamed query results, and transaction execution. The core references `System.Data.Common`; it does not depend on Npgsql or another database driver.

## Current implementation

- Thread-safe provider registry with duplicate detection and case-insensitive resolution.
- Capability flags reported by each provider; unsupported capabilities are not advertised.
- Named connection settings and options-based registration through `AddDbNexus`.
- Cancellable connection opening with disposal on failure and structured logs that omit connection strings.
- Parameterized non-query execution, mapped queries, streaming, and transaction commit/rollback.
- PostgreSQL support is in the separate `CoreX.DbNexus.PostgreSql` project.

Lifecycle administration, schema/migrations, bulk operations, transfer, backup/restore, maintenance, database security administration, auditing, and high availability are not implemented yet.

## Example

Set `DBNEXUS_POSTGRES_CONNECTION_STRING` and run `examples/DbNexusExample`. See [the example README](../../examples/DbNexusExample/README.md).

## Build and test

From the repository root:

```powershell
dotnet build src/DbNexus/DbNexus.csproj
dotnet build src/DbNexus.PostgreSql/DbNexus.PostgreSql.csproj
dotnet test test/DbNexus.Tests/DbNexus.Tests.csproj
```

The projects use the shared .NET 8 and .NET 10 target frameworks. PostgreSQL integration checks require an external test database and are not part of the provider-independent unit tests.
