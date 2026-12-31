# CoreX.DbNexus Bank Demo

Interactive PostgreSQL-backed test application using `CoreX.DbNexus` and its PostgreSQL provider. It demonstrates multiple customer records, accounts per customer, account opening/closing, credit/debit ledger entries, and a passbook view with INR formatting.

This is a local demo, not a real banking system. It has no authentication, authorization, regulatory controls, KYC, interest, fees, payment rails, or production audit process. Never use it to hold or process real money.

## Run

Set `DBNEXUS_POSTGRES_CONNECTION_STRING` in PowerShell. The prompt below masks typed input:

```powershell
$secret = Read-Host -Prompt 'PostgreSQL connection string' -AsSecureString
$env:DBNEXUS_POSTGRES_CONNECTION_STRING = [System.Net.NetworkCredential]::new('', $secret).Password
dotnet run --project examples/BankExample/BankExample.csproj
```

The app also reads `ConnectionStrings:BankDb` from `Config/appsettings.json`.
Use the environment variable for local passwords; it overrides the config file.

The configured PostgreSQL role needs permission to create tables and indexes in the selected database. The application initializes its demo tables on startup.

## Ledger behavior

Credit and debit operations run in a database transaction, lock the account row, validate available balance, update the balance, and append an immutable ledger entry. Debits cannot make the balance negative. User deletion is rejected while accounts exist. Account closure retains all ledger entries. Amounts use decimal precision to two fraction digits; input uses a period as the decimal separator.
