# CoreX.Licentara.Issuer

This console tool generates encrypted RSA private keys, public verification
keys, RS256 license JWTs and JSON wrappers. Run it only in the issuer
environment. Omit all options to enter them interactively when a console is
available; when supplying options, provide all required values.

Commands, command-line parsing, license creation, signing, key management and
file output are separated into their respective folders. For programmatic issuer
use, `LicenseCreationOptions`, `SigningKeyManager`, `JwtLicenseSigner` and
`LicenseFileWriter` replace the former `LicenseIssueRequest` and `LicenseIssuer`
API. These issuer components belong only in the issuer environment.

## PowerShell example

Run from the repository root. Choose a protected directory **outside** the
repository and restrict access to the private key and directory.

```powershell
$dir = Join-Path $env:USERPROFILE 'LicentaraDemo'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$issuerTool = 'tools\Licentara.Issuer\Licentara.Issuer.csproj'

# The encrypted private key and public key are never overwritten.
# This prompts twice for a passphrase of at least 12 characters.
dotnet run --project $issuerTool --framework net8.0 -- key generate `
  --private "$dir\issuer-private.pem" --public "$dir\issuer-public.pem"

$start = (Get-Date).ToUniversalTime().AddMinutes(-1).ToString('O')
$expiry = (Get-Date).ToUniversalTime().AddYears(1).ToString('O')
dotnet run --project $issuerTool --framework net8.0 -- license create `
  --issuer 'example-issuer' --audience 'example-app' `
  --organization 'example-org' --product 'example-product' --plan 'pro' `
  --start $start --expiry $expiry --entitlements 'reports,export' `
  --max-users 10 --max-devices 20 --kid 'key-2027' `
  --key "$dir\issuer-private.pem" --out $dir
```

Creation prompts for the private-key passphrase. For non-interactive use, set
`LICENTARA_KEY_PASSWORD` in the issuer process environment using your secret
manager; do not put it on the command line. Environment variables can be
visible to the process owner and child processes.

Each verification command requires trusted expected values and a public key:

```powershell
$verifyArgs = @(
  '--license', "$dir\license.jwt",
  '--public', "$dir\issuer-public.pem",
  '--kid', 'key-2027',
  '--issuer', 'example-issuer',
  '--audience', 'example-app',
  '--product', 'example-product',
  '--organization', 'example-org'
)
dotnet run --project $issuerTool --framework net8.0 -- license inspect @verifyArgs
dotnet run --project $issuerTool --framework net8.0 -- license verify @verifyArgs
dotnet run --project $issuerTool --framework net8.0 -- license export @verifyArgs `
  --out "$dir\exported-license.json"
```

The `inspect` and `export` commands verify first; they do not treat unverified
claims as authoritative. `license create` creates both `license.jwt` and
`license.json` without overwriting existing files. Export also refuses to
overwrite. `--license-id <guid>` is optional; otherwise a new ID is generated.
Dates are interpreted as UTC if no offset is supplied. Exit code 0 indicates
success; errors return 1. `--help` lists commands.

On Unix, the encrypted private key is created with owner read/write permissions.
On Windows it inherits the destination directory's ACL; restrict that ACL
before generation. The tool uses encrypted PKCS#8 with AES-256 and PBKDF2;
the passphrase is never stored alongside the key. Protect the passphrase and
the issuer host separately. For production key management prefer a KMS/HSM;
this file-based tool does not itself implement a KMS/HSM integration.
Never commit private keys, passphrases or generated licenses.

See [the library README](../../src/Licentara/README.md) for validation,
enforcement, rotation and offline limitations.
