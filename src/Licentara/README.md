# CoreX.Licentara

Licentara is an offline .NET licensing library. The separately deployed
`CoreX.Licentara.Issuer` tool creates RS256-signed JWTs; customer applications
receive only public verification keys. Licensing is separate from Aegis
authentication and authorization.

## Project organization and API names

Interfaces, models, services, security, storage and policies are organized in
their corresponding folders. `IQuotaStore` and `IActivationProvider` remain
separate extension points for application-provided quota and activation
implementations.

The reorganized API uses `ILicenseClock`, `LicenseSignatureVerifier`,
`LicenseVerificationKey`, `LicenseSigningAlgorithm`, `LicenseEnforcementMode`,
`LicenseActivator` and `LicenseException`. These replace the previous
`IClock`, `JwtLicenseSignatureVerifier`, `VerificationKey`, `SigningAlgorithms`,
`EnforcementMode`, `LicenseActivationService` and `LicensingException` names.
Update existing callers when upgrading.

## Trust and format

The JWT is the authoritative signed artifact. It includes `iss`, `aud`, `sub`
(organization identifier), `jti` (license GUID), `iat`, `nbf`, `exp`, `kid`,
`product_id`, `plan`, `status`, `license_version`, `entitlements`, and `quotas`.
The issuer emits version 1 and status `active`. Do not put secrets or
confidential customer data in a JWT: its payload is encoded, not encrypted.

The optional JSON transport wrapper has this shape:

```json
{
  "format": "CoreX.Licentara",
  "formatVersion": 1,
  "tokenType": "JWT",
  "licenseId": "untrusted-wrapper-metadata",
  "token": "<signed-JWT>"
}
```

The file store reads only `token` from the wrapper; all wrapper metadata can be
edited and is never evidence of authenticity. A raw JWT file is also accepted.
`FileLicenseStore.SaveAsync` writes a raw JWT.

The verifier uses the untrusted header only to select an explicitly configured
`kid` and reject non-RS256 algorithms. It then verifies the signature, issuer,
audience and lifetime before using any payload claim. The validator additionally
checks the exact product, organization and signed status. Keys must be RSA
public PEMs of at least 2048 bits; the issuer generates 3072-bit keys. Register
multiple distinct IDs during a key rotation and remove old keys when their
licenses should no longer be trusted.

## Application integration

Reference `src\Licentara\Licentara.csproj` and register a license store and an
atomic quota store. This example uses process-local quota state **only for local
testing**:

```csharp
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.DependencyInjection;
using CoreX.Licentara.Security;
using CoreX.Licentara.Storage;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddSingleton<ILicenseStore>(new FileLicenseStore(@"C:\licenses\license.json"));
services.AddSingleton<IQuotaStore, InMemoryQuotaStore>(); // demo only
services.AddLicentara(options =>
{
    options.Issuer = "example-issuer";
    options.Audience = "example-app";
    options.ProductId = "example-product";
    options.Organization = "example-org";
    options.ClockSkew = TimeSpan.FromMinutes(2);
    options.VerificationKeys.Add(new LicenseVerificationKey("key-2027", publicKeyPem));
});

// In application code, resolve ILicenseManager from the configured container.
var result = await manager.ValidateAsync(cancellationToken);
if (!result.IsValid) throw new InvalidOperationException(result.Message);
bool reportsAllowed = await manager.HasEntitlementAsync("reports", cancellationToken);
var quota = await manager.ConsumeQuotaAsync("users", 1, cancellationToken);
```

`publicKeyPem`, `manager`, and `cancellationToken` are supplied by the
application. DI intentionally supplies neither an `ILicenseStore` nor an
`IQuotaStore` by default. A production quota store must perform the limit check
and increment atomically and durably across all application instances.
`InMemoryQuotaStore` resets on restart and cannot enforce a distributed quota.
`IQuotaEvaluator` can instead evaluate a caller-supplied current usage count;
that check alone does not reserve capacity. Consumption is cumulative: the
included in-memory store does not track user/device identity or releases.
Deployments needing reusable seats must supply an appropriate durable
reservation/usage implementation.

`LicenseManager` validates the currently stored token on every check and fails
closed for invalid licenses and missing entitlements or quotas. `LicensePolicy`
provides an explicitly selected `Strict` or `Advisory` decision for applications;
advisory decisions do not alter manager quota enforcement. A returned license is
a validation snapshot: revalidate before a later protected operation.

## Activation, revocation and deployment

`ILicenseActivator` delegates to an application-provided `IActivationProvider`;
no remote activation provider is included or silently simulated. Offline
signature validation cannot provide real-time revocation. Signed inactive
status and removal of a trusted public key are local checks, not online
revocation. Add a separately designed online activation/revocation service when
required.

Protect issuer private keys with a KMS or HSM and strict operational access
controls. The sample issuer uses encrypted PKCS#8 PEM files, not a KMS/HSM.
Protect passphrases separately, restrict file ACLs, rotate keys, secure backups,
and never commit keys or generated licenses. Treat environment variables as
potentially visible to the process owner and child processes; use a secret
manager or interactive input where possible. Do not log tokens or sensitive
customer data. Use a trustworthy system clock; local clock rollback cannot be
prevented by offline JWT validation alone. Review and test the complete host,
storage, issuer and operational deployment before production use.

For key generation and issuer commands, see
[the issuer README](../../tools/Licentara.Issuer/README.md).
For a standalone demonstration of multiple validity periods, see
[the test app](../../examples/LicentaraExample/README.md).
