namespace CoreX.Aegis.Authorization;

using System;

/// <summary>Represents the outcome of evaluating one authorization requirement.</summary>
public sealed class AuthorizationRequirementResult
{
    private AuthorizationRequirementResult(bool succeeded, AuthorizationFailure? failure)
    {
        Succeeded = succeeded;
        Failure = failure;
    }

    /// <summary>Gets whether the requirement was satisfied.</summary>
    public bool Succeeded { get; }

    /// <summary>Gets a non-sensitive failure reason when the requirement was not satisfied.</summary>
    public AuthorizationFailure? Failure { get; }

    /// <summary>Creates a satisfied result.</summary>
    public static AuthorizationRequirementResult Satisfied() =>
        new AuthorizationRequirementResult(true, null);

    /// <summary>Creates an unsatisfied result with a stable failure code.</summary>
    public static AuthorizationRequirementResult NotSatisfied(string failureCode) =>
        new AuthorizationRequirementResult(false, new AuthorizationFailure(failureCode));
}
