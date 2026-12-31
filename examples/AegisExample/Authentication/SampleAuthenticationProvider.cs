namespace CoreX.AegisExample.Authentication;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authentication;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;
using Microsoft.AspNetCore.Identity;

/// <summary>Non-production provider that hashes environment-provisioned demo passwords at startup.</summary>
internal sealed class SampleAuthenticationProvider : IAuthenticationProvider
{
    private readonly IPasswordHasher<SampleAccount> _passwordHasher;
    private readonly Dictionary<string, SampleCredential> _credentials =
        new Dictionary<string, SampleCredential>(StringComparer.OrdinalIgnoreCase);

    public SampleAuthenticationProvider(IPasswordHasher<SampleAccount> passwordHasher)
    {
        _passwordHasher = passwordHasher;
        foreach (SampleAccount account in GetDemoAccounts())
        {
            string? password = Environment.GetEnvironmentVariable(account.PasswordEnvironmentVariable);
            if (string.IsNullOrEmpty(password))
            {
                continue;
            }

            string passwordHash = _passwordHasher.HashPassword(account, password);
            _credentials.Add(account.UserName, new SampleCredential(account, passwordHash));
        }
    }

    public string Scheme => "sample-password";

    public IReadOnlyCollection<string> ConfiguredUserNames =>
        Array.AsReadOnly(_credentials.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray());

    public bool CanHandle(AuthenticationRequest request) =>
        request is SampleAuthenticationRequest &&
        string.Equals(request.Scheme, Scheme, StringComparison.OrdinalIgnoreCase);

    public Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request is not SampleAuthenticationRequest sampleRequest || !CanHandle(request))
        {
            return Task.FromResult(
                AuthenticationResult.Failure(AuthenticationStatus.UnsupportedAuthenticationMethod));
        }

        if (string.IsNullOrWhiteSpace(sampleRequest.UserName) || string.IsNullOrEmpty(sampleRequest.Password) ||
            !_credentials.TryGetValue(sampleRequest.UserName.Trim(), out SampleCredential? credential))
        {
            return Task.FromResult(AuthenticationResult.Failure(AuthenticationStatus.InvalidCredentials));
        }

        PasswordVerificationResult verification = _passwordHasher.VerifyHashedPassword(
            credential.Account,
            credential.PasswordHash,
            sampleRequest.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Task.FromResult(AuthenticationResult.Failure(AuthenticationStatus.InvalidCredentials));
        }

        Claim[] claims = new Claim[credential.Account.Permissions.Count + 2];
        claims[0] = new Claim(ClaimTypes.Name, credential.Account.UserName);
        claims[1] = new Claim(ClaimTypes.Role, credential.Account.Role);
        for (int index = 0; index < credential.Account.Permissions.Count; index++)
        {
            claims[index + 2] = new Claim(AegisClaimTypes.Permission, credential.Account.Permissions.ElementAt(index));
        }

        var principal = new UserPrincipal(
            "sample:" + credential.Account.UserName.ToLowerInvariant(),
            IdentityType.User,
            isAuthenticated: true,
            claims);

        return Task.FromResult(AuthenticationResult.Success(principal));
    }

    private static IEnumerable<SampleAccount> GetDemoAccounts()
    {
        yield return new SampleAccount("administrator", "Administrator", "AEGIS_DEMO_ADMINISTRATOR_PASSWORD",
            "device.read", "device.execute", "user.manage", "audit.read", "system.configure");
        yield return new SampleAccount("operator", "Operator", "AEGIS_DEMO_OPERATOR_PASSWORD",
            "device.read", "device.execute");
        yield return new SampleAccount("viewer", "Viewer", "AEGIS_DEMO_VIEWER_PASSWORD", "device.read");
        yield return new SampleAccount("auditor", "Auditor", "AEGIS_DEMO_AUDITOR_PASSWORD", "audit.read", "user.read");
    }

    private sealed class SampleCredential
    {
        public SampleCredential(SampleAccount account, string passwordHash)
        {
            Account = account;
            PasswordHash = passwordHash;
        }

        public SampleAccount Account { get; }

        public string PasswordHash { get; }
    }
}
