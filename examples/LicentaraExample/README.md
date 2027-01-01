# Licentara test app

Run from the repository root:

```powershell
$dir = Join-Path $env:TEMP ("LicentaraDemo-" + [guid]::NewGuid().ToString("N"))
dotnet run --project examples\LicentaraExample\LicentaraExample.csproj --framework net8.0 -- --output $dir
Get-ChildItem $dir
Get-Content (Join-Path $dir '1-day.license.json')
```

Use `--framework net10.0` to run with .NET 10. The app creates and validates
six independently signed licenses: one day, seven days, thirty days, one year,
expired, and not yet valid. It displays each license's UTC start and expiry,
validation result, entitlement check, and quota decision. The app exits with
code 1 if the expected validation or access decisions do not match, or if an
output file already exists. Choose a new output directory for each run. If a
run fails partway through, files already written remain in that directory.

The output directory contains `public.pem` and one JSON file per scenario
(`1-day.license.json`, `7-day.license.json`, `30-day.license.json`,
`1-year.license.json`, `expired.license.json` and
`not-yet-valid.license.json`). Each JSON file contains a signed JWT wrapper:

```json
{
  "format": "CoreX.Licentara",
  "formatVersion": 1,
  "tokenType": "JWT",
  "licenseId": "<license-id>",
  "token": "<signed-JWT>"
}
```

The app loads these files through `FileLicenseStore` and verifies the JWT
against the generated public key. Wrapper metadata is editable and is not
proof of validity; the signed token is authoritative. The RSA private key and
its passphrase exist only in memory and are discarded when the app exits.
Quota state is also in memory. There is no database or network service. Clock
skew is zero to demonstrate validity boundaries clearly.

The example's scenario definitions, issuer and validator are kept in separate
classes. Generated licenses should not be committed to the repository.

This example references the issuer solely to generate test licenses in the
same process. Real customer applications must not contain issuer private keys
or signing functionality; issue licenses separately and configure trusted public
keys through a secure channel. Do not trust a key merely because it appears
beside a license file. See [Licentara](../../src/Licentara/README.md) and
[the issuer](../../tools/Licentara.Issuer/README.md) for deployment guidance.
