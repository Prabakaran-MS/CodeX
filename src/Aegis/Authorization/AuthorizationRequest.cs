namespace CoreX.Aegis.Authorization;

using System;

/// <summary>Describes a policy and operation to be evaluated against an optional resource.</summary>
public sealed class AuthorizationRequest
{
    /// <summary>Initializes an authorization request.</summary>
    /// <param name="policyName">The policy name to evaluate.</param>
    /// <param name="resource">The optional resource being accessed.</param>
    /// <param name="operation">The optional operation performed on the resource.</param>
    public AuthorizationRequest(string policyName, object? resource = null, string? operation = null)
    {
        if (string.IsNullOrWhiteSpace(policyName))
        {
            throw new ArgumentException("A policy name is required.", nameof(policyName));
        }

        if (operation is not null && string.IsNullOrWhiteSpace(operation))
        {
            throw new ArgumentException("An operation must be non-empty when supplied.", nameof(operation));
        }

        PolicyName = policyName;
        Resource = resource;
        Operation = operation;
    }

    /// <summary>Gets the policy name.</summary>
    public string PolicyName { get; }

    /// <summary>Gets the optional resource being accessed.</summary>
    public object? Resource { get; }

    /// <summary>Gets the optional operation being performed.</summary>
    public string? Operation { get; }
}
