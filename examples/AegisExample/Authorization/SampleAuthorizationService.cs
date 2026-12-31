namespace CoreX.AegisExample.Authorization;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;

/// <summary>Sample policy evaluator; production evaluation belongs in CoreX.Aegis.</summary>
internal sealed class SampleAuthorizationService : IAuthorizationService
{
    private readonly IAuthorizationPolicyProvider _policyProvider;
    private readonly IEnumerable<IAuthorizationRequirementHandler> _handlers;

    public SampleAuthorizationService(
        IAuthorizationPolicyProvider policyProvider,
        IEnumerable<IAuthorizationRequirementHandler> handlers)
    {
        _policyProvider = policyProvider;
        _handlers = handlers;
    }

    public async Task<AuthorizationResult> AuthorizeAsync(
        UserPrincipal principal,
        AuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!principal.IsAuthenticated)
        {
            return AuthorizationResult.Denied(new[] { new AuthorizationFailure("authentication_required") });
        }

        AuthorizationPolicy? policy = await _policyProvider
            .GetPolicyAsync(request.PolicyName, cancellationToken)
            .ConfigureAwait(false);

        if (policy is null)
        {
            return AuthorizationResult.PolicyNotFound();
        }

        var failures = new List<AuthorizationFailure>();
        foreach (IAuthorizationRequirement requirement in policy.Requirements)
        {
            IAuthorizationRequirementHandler[] matchingHandlers = _handlers
                .Where(handler => handler.CanHandle(requirement))
                .ToArray();

            if (matchingHandlers.Length == 0)
            {
                failures.Add(new AuthorizationFailure("unsupported_requirement"));
                continue;
            }

            bool requirementSatisfied = false;
            foreach (IAuthorizationRequirementHandler handler in matchingHandlers)
            {
                AuthorizationRequirementResult result = await handler
                    .EvaluateAsync(principal, requirement, request.Resource, request.Operation, cancellationToken)
                    .ConfigureAwait(false);

                if (result.Succeeded)
                {
                    requirementSatisfied = true;
                    break;
                }

                if (result.Failure is not null)
                {
                    failures.Add(result.Failure);
                }
            }

            if (!requirementSatisfied && failures.Count == 0)
            {
                failures.Add(new AuthorizationFailure("requirement_not_satisfied"));
            }
        }

        return failures.Count == 0
            ? AuthorizationResult.Allowed()
            : AuthorizationResult.Denied(failures);
    }
}
