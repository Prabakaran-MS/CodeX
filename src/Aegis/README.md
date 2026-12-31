# CoreX.Aegis

CoreX.Aegis provides identity, authentication, authorization, and identity-management contracts for the CoreX ecosystem. It targets .NET 8 and .NET 10 using the repository's shared build configuration and has no direct database or transport dependency.

## Current capabilities

- Typed authentication requests and standardized outcomes through `IAuthenticationProvider`, `IAuthenticationService`, and `AuthenticationResult`.
- Extensible authorization contracts for policies, requirements, custom requirement handlers, resource-aware requests, and structured decisions.
- Immutable `UserPrincipal` identities with claim, role, and permission lookup.
- Authorized user and role CRUD through `IdentityManagementService` and the provider-neutral `IIdentityDirectory` contract.
- `InMemoryIdentityDirectory` for tests and demonstrations. It is process-local and does not persist data.

## Identity management

Every `IdentityManagementService` operation checks its required policy using the supplied `IAuthorizationService`. A consumer must register policies for the names in `IdentityManagementPolicies`; unregistered policies should result in denial. User and role changes are performed through `IIdentityDirectory`, allowing a persistent store to replace the in-memory implementation.

Operations include creating, reading, listing, updating, and deleting users and roles, plus assigning and revoking roles. Deleting a role that is still assigned returns a conflict. The management models contain no password fields or secrets.

## Security and integration boundaries

Aegis defines provider and authorization extension points; it does not currently include production authentication orchestration, a production authorization engine, an `AddAegis` dependency-injection extension, or a persistent identity store. The example app contains demonstration-only implementations. Its username/password demo uses Microsoft's `PasswordHasher`, but that hasher is not a dependency of the Aegis core library.

JWT, OAuth/OpenID Connect, API-key, password-storage, database, and transport integrations should be supplied as separate providers or integration packages. Do not treat the example's in-memory directory or username/password provider as production-ready.

## Build and test

From the repository root:

```powershell
dotnet build src/Aegis/Aegis.csproj
dotnet test test/Aegis.Tests/Aegis.Tests.csproj
```

The shared repository configuration targets both .NET 8 and .NET 10. To build each explicitly:

```powershell
dotnet build src/Aegis/Aegis.csproj --framework net8.0
dotnet build src/Aegis/Aegis.csproj --framework net10.0
```

## Example

See [the Aegis example](../../examples/AegisExample/README.md) for a runnable demonstration of authentication, identity context, and policy evaluation.
