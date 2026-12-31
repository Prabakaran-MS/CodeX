# CoreX.Aegis Example

A small console test app demonstrating typed authentication requests/results, `UserPrincipal`, scoped identity context, permission claims, policy lookup, and authorization results. Demo passwords are supplied through environment variables and verified using Microsoft's standard `PasswordHasher`; the app retains only password hashes.

> **Demo only:** this is an in-memory sample, not a production identity store. Do not use demo credentials in production.

Run from the repository root:

```powershell
dotnet run --project examples/AegisExample/AegisExample.csproj
```

Configure one or more account passwords before launching. In PowerShell, each command prompts without echoing the entered password:

```powershell
$env:AEGIS_DEMO_ADMINISTRATOR_PASSWORD = [Net.NetworkCredential]::new('', (Read-Host -Prompt 'Administrator demo password' -AsSecureString)).Password
$env:AEGIS_DEMO_OPERATOR_PASSWORD = [Net.NetworkCredential]::new('', (Read-Host -Prompt 'Operator demo password' -AsSecureString)).Password
$env:AEGIS_DEMO_VIEWER_PASSWORD = [Net.NetworkCredential]::new('', (Read-Host -Prompt 'Viewer demo password' -AsSecureString)).Password
$env:AEGIS_DEMO_AUDITOR_PASSWORD = [Net.NetworkCredential]::new('', (Read-Host -Prompt 'Auditor demo password' -AsSecureString)).Password
```

The app prompts for a configured username and a masked password, then evaluates device read/execute, user management, audit read, and system configuration policies. `administrator` receives all sample permissions; `operator` can read and execute devices; `viewer` can only read devices; `auditor` can read audit data and user records. Its orchestration services are sample implementations; production Aegis services and the `AddAegis` registration API are not implemented yet.
