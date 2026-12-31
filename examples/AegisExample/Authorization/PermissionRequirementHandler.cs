namespace CoreX.AegisExample.Authorization;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;

/// <summary>Evaluates demo permission requirements using principal claims.</summary>
internal sealed class PermissionRequirementHandler : IAuthorizationRequirementHandler
{
    public bool CanHandle(IAuthorizationRequirement requirement) => requirement is PermissionRequirement;

    public Task<AuthorizationRequirementResult> EvaluateAsync(
        UserPrincipal principal,
        IAuthorizationRequirement requirement,
        object? resource,
        string? operation,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (requirement is not PermissionRequirement permissionRequirement)
        {
            return Task.FromResult(AuthorizationRequirementResult.NotSatisfied("unsupported_requirement"));
        }

        return Task.FromResult(principal.HasPermission(permissionRequirement.Permission)
            ? AuthorizationRequirementResult.Satisfied()
            : AuthorizationRequirementResult.NotSatisfied("permission_missing"));
    }
}
