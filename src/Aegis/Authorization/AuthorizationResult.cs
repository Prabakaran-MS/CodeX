namespace CoreX.Aegis.Authorization;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Describes an authorization decision and any non-sensitive failure codes.</summary>
public sealed class AuthorizationResult
{
    private readonly IReadOnlyList<AuthorizationFailure> _failures;

    private AuthorizationResult(AuthorizationDecision decision, IEnumerable<AuthorizationFailure>? failures)
    {
        AuthorizationFailure[] copiedFailures = failures?.ToArray() ?? Array.Empty<AuthorizationFailure>();
        if (copiedFailures.Any(static failure => failure is null))
        {
            throw new ArgumentException("Failures cannot contain null values.", nameof(failures));
        }

        Decision = decision;
        _failures = Array.AsReadOnly(copiedFailures);
    }

    /// <summary>Gets the authorization decision.</summary>
    public AuthorizationDecision Decision { get; }

    /// <summary>Gets whether access was allowed.</summary>
    public bool Succeeded => Decision == AuthorizationDecision.Allowed;

    /// <summary>Gets non-sensitive failure codes; empty when access was allowed.</summary>
    public IReadOnlyList<AuthorizationFailure> Failures => _failures;

    /// <summary>Creates an allowed result.</summary>
    public static AuthorizationResult Allowed() => new AuthorizationResult(AuthorizationDecision.Allowed, null);

    /// <summary>Creates a denied result with optional failure codes.</summary>
    /// <param name="failures">Reasons for denial; omitted reasons do not reveal policy details.</param>
    public static AuthorizationResult Denied(IEnumerable<AuthorizationFailure>? failures = null) =>
        new AuthorizationResult(AuthorizationDecision.Denied, failures);

    /// <summary>Creates a result indicating that the requested policy was not found.</summary>
    public static AuthorizationResult PolicyNotFound() =>
        new AuthorizationResult(AuthorizationDecision.PolicyNotFound, null);
}

/// <summary>Possible outcomes of an authorization evaluation.</summary>
public enum AuthorizationDecision
{
    /// <summary>The requested operation is allowed.</summary>
    Allowed,

    /// <summary>The requested operation is denied.</summary>
    Denied,

    /// <summary>The requested policy is not registered.</summary>
    PolicyNotFound
}
