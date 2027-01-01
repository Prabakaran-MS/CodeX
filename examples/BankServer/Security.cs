namespace CoreX.BankServer;

using System.Collections.Concurrent;
using System.Security.Claims;
using CoreX.Aegis.Authentication;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;

public sealed class BankLoginRequest : AuthenticationRequest
{
    public BankLoginRequest(string username, string password)
        : base("bank-password")
    {
        Username = username;
        Password = password;
    }

    public string Username { get; }
    public string Password { get; }
}

internal sealed class BankAuthenticationProvider : IAuthenticationProvider
{
    private readonly BankUserRepository _users;

    public BankAuthenticationProvider(BankUserRepository users) => _users = users;

    public string Scheme => "bank-password";

    public bool CanHandle(AuthenticationRequest request) =>
        request is BankLoginRequest;

    public async Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is not BankLoginRequest login)
            return AuthenticationResult.Failure(AuthenticationStatus.UnsupportedAuthenticationMethod);

        if (string.IsNullOrWhiteSpace(login.Username) || string.IsNullOrEmpty(login.Password))
            return AuthenticationResult.Failure(AuthenticationStatus.InvalidCredentials);
        BankUser? user = await _users.FindByUsernameAsync(login.Username, cancellationToken);
        if (user is null || !_users.VerifyPassword(user, login.Password))
            return AuthenticationResult.Failure(AuthenticationStatus.InvalidCredentials);

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role)
        };
        if (user.Role is "Manager" or "Employee")
        {
            claims.Add(new Claim(AegisClaimTypes.Permission, "bank.read"));
            claims.Add(new Claim(AegisClaimTypes.Permission, "bank.write"));
        }
        if (user.Role == "Manager")
            claims.Add(new Claim(AegisClaimTypes.Permission, "bank.manage"));
        if (user.CustomerId is Guid customerId)
        {
            claims.Add(new Claim("bank.customer_id", customerId.ToString("D")));
            claims.Add(new Claim(AegisClaimTypes.Permission, "bank.customer"));
        }
        var principal = new UserPrincipal(
            user.Id.ToString("D"),
            IdentityType.User,
            true,
            claims);

        return AuthenticationResult.Success(principal);
    }
}

public sealed class BankAuthenticationService : IAuthenticationService
{
    private readonly IReadOnlyList<IAuthenticationProvider> _providers;

    public BankAuthenticationService(IEnumerable<IAuthenticationProvider> providers)
    {
        _providers = providers.ToArray();
    }

    public Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(candidate => candidate.CanHandle(request));
        return provider is null
            ? Task.FromResult(AuthenticationResult.Failure(AuthenticationStatus.UnsupportedAuthenticationMethod))
            : provider.AuthenticateAsync(request, cancellationToken);
    }
}

public sealed class BankPermissionRequirement : IAuthorizationRequirement
{
    public BankPermissionRequirement(string permission)
    {
        Permission = permission;
    }

    public string Permission { get; }
}

public sealed class BankPermissionHandler : IAuthorizationRequirementHandler
{
    public bool CanHandle(IAuthorizationRequirement requirement) =>
        requirement is BankPermissionRequirement;

    public Task<AuthorizationRequirementResult> EvaluateAsync(
        UserPrincipal principal,
        IAuthorizationRequirement requirement,
        object? resource,
        string? operation,
        CancellationToken cancellationToken = default)
    {
        if (requirement is BankPermissionRequirement permission &&
            principal.HasPermission(permission.Permission))
        {
            return Task.FromResult(AuthorizationRequirementResult.Satisfied());
        }

        return Task.FromResult(AuthorizationRequirementResult.NotSatisfied("permission_denied"));
    }
}

public sealed class BankAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _policies =
        new(StringComparer.OrdinalIgnoreCase);

    public void RegisterPolicy(AuthorizationPolicy policy) =>
        _policies.TryAdd(policy.Name, policy);

    public Task<AuthorizationPolicy?> GetPolicyAsync(
        string policyName,
        CancellationToken cancellationToken = default)
    {
        _policies.TryGetValue(policyName, out var policy);
        return Task.FromResult(policy);
    }
}

public sealed class BankAuthorizationService : IAuthorizationService
{
    private readonly IAuthorizationPolicyProvider _policies;
    private readonly IReadOnlyList<IAuthorizationRequirementHandler> _handlers;

    public BankAuthorizationService(
        IAuthorizationPolicyProvider policies,
        IEnumerable<IAuthorizationRequirementHandler> handlers)
    {
        _policies = policies;
        _handlers = handlers.ToArray();
    }

    public async Task<AuthorizationResult> AuthorizeAsync(
        UserPrincipal principal,
        AuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var policy = await _policies.GetPolicyAsync(request.PolicyName, cancellationToken).ConfigureAwait(false);
        if (policy is null) return AuthorizationResult.PolicyNotFound();

        var failures = new List<AuthorizationFailure>();
        foreach (var requirement in policy.Requirements)
        {
            var handler = _handlers.FirstOrDefault(candidate => candidate.CanHandle(requirement));
            if (handler is null)
            {
                failures.Add(new AuthorizationFailure("unsupported_requirement"));
                continue;
            }

            var result = await handler.EvaluateAsync(
                principal, requirement, request.Resource, request.Operation, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded && result.Failure is not null)
                failures.Add(result.Failure);
        }

        return failures.Count == 0 ? AuthorizationResult.Allowed() : AuthorizationResult.Denied(failures);
    }
}

public sealed class BankTokenStore
{
    private readonly ConcurrentDictionary<string, UserPrincipal> _tokens = new();

    public string Create(UserPrincipal principal)
    {
        string token = Convert.ToHexString(Guid.NewGuid().ToByteArray());
        _tokens[token] = principal;
        return token;
    }

    public bool TryGet(string token, out UserPrincipal? principal) =>
        _tokens.TryGetValue(token, out principal);
}
