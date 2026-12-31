namespace CoreX.Aegis.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;

/// <summary>Registers and retrieves authorization policy definitions.</summary>
public interface IAuthorizationPolicyProvider
{
    /// <summary>Registers a policy definition.</summary>
    /// <param name="policy">The policy to register.</param>
    /// <remarks>Implementations should reject duplicate policy names rather than silently replacing policies.</remarks>
    void RegisterPolicy(AuthorizationPolicy policy);

    /// <summary>Gets a policy by name, or <see langword="null"/> when it is not registered.</summary>
    Task<AuthorizationPolicy?> GetPolicyAsync(
        string policyName,
        CancellationToken cancellationToken = default);
}
