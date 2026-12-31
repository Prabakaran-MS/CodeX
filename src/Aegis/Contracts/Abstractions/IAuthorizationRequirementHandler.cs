namespace CoreX.Aegis.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Identity;

/// <summary>Evaluates authorization requirements using an identity and request resource.</summary>
public interface IAuthorizationRequirementHandler
{
    /// <summary>Indicates whether this handler supports the supplied requirement.</summary>
    bool CanHandle(IAuthorizationRequirement requirement);

    /// <summary>Evaluates a supported requirement.</summary>
    Task<AuthorizationRequirementResult> EvaluateAsync(
        UserPrincipal principal,
        IAuthorizationRequirement requirement,
        object? resource,
        string? operation,
        CancellationToken cancellationToken = default);
}
