# CoreX.DbNexus Example

Runs a parameterized PostgreSQL query and transaction using the separate DbNexus PostgreSQL provider. The connection string is read from the environment and is never written to source or output.

Set `DBNEXUS_POSTGRES_CONNECTION_STRING` to a PostgreSQL connection string, then run from the repository root:

```powershell
$secret = Read-Host -Prompt 'PostgreSQL connection string' -AsSecureString
$env:DBNEXUS_POSTGRES_CONNECTION_STRING = [System.Net.NetworkCredential]::new('', $secret).Password
dotnet run --project examples/DbNexusExample/DbNexusExample.csproj
```

The account needs permission to connect to the configured database and run `SELECT`. This example does not create databases or schemas.
