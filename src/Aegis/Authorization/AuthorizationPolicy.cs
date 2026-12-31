namespace CoreX.Aegis.Authorization;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Immutable definition of an authorization policy and its requirements.</summary>
public sealed class AuthorizationPolicy
{
    private readonly IReadOnlyList<IAuthorizationRequirement> _requirements;

    /// <summary>Initializes a named policy with its requirements.</summary>
    /// <param name="name">A unique, non-empty policy name.</param>
    /// <param name="requirements">The requirements evaluated by the policy.</param>
    public AuthorizationPolicy(string name, IEnumerable<IAuthorizationRequirement> requirements)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A policy name is required.", nameof(name));
        }

        if (requirements is null)
        {
            throw new ArgumentNullException(nameof(requirements));
        }

        IAuthorizationRequirement[] copiedRequirements = requirements.ToArray();
        if (copiedRequirements.Any(static requirement => requirement is null))
        {
            throw new ArgumentException("Requirements cannot contain null values.", nameof(requirements));
        }

        Name = name;
        _requirements = Array.AsReadOnly(copiedRequirements);
    }

    /// <summary>Gets the policy name.</summary>
    public string Name { get; }

    /// <summary>Gets the policy's immutable requirement collection.</summary>
    public IReadOnlyList<IAuthorizationRequirement> Requirements => _requirements;
}
