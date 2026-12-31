namespace CoreX.Aegis.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Identity;

/// <summary>Evaluates whether an identity may perform a requested operation.</summary>
public interface IAuthorizationService
{
    /// <summary>Evaluates policy-based authorization for the principal and optional resource.</summary>
    Task<AuthorizationResult> AuthorizeAsync(
        UserPrincipal principal,
        AuthorizationRequest request,
        CancellationToken cancellationToken = default);
}
