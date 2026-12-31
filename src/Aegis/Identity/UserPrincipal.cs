namespace CoreX.Aegis.Identity;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

/// <summary>Immutable representation of an authenticated or anonymous identity.</summary>
public sealed class UserPrincipal
{
    private readonly Claim[] _claims;

    /// <summary>Initializes a principal from trusted identity data.</summary>
    /// <param name="identityId">The identity identifier; required for authenticated identities.</param>
    /// <param name="identityType">The kind of identity.</param>
    /// <param name="isAuthenticated">Whether the identity has been authenticated by a trusted provider.</param>
    /// <param name="claims">Claims associated with the identity.</param>
    public UserPrincipal(
        string? identityId,
        IdentityType identityType,
        bool isAuthenticated,
        IEnumerable<Claim>? claims = null)
    {
        if (!Enum.IsDefined(typeof(IdentityType), identityType))
        {
            throw new ArgumentOutOfRangeException(nameof(identityType));
        }

        if (isAuthenticated && string.IsNullOrWhiteSpace(identityId))
        {
            throw new ArgumentException("An authenticated identity must have an identifier.", nameof(identityId));
        }

        if (identityType == IdentityType.Anonymous && isAuthenticated)
        {
            throw new ArgumentException("An anonymous identity cannot be authenticated.", nameof(isAuthenticated));
        }

        Claim[] copiedClaims = claims?.Select(static claim =>
        {
            if (claim is null)
            {
                throw new ArgumentException("Claims cannot contain null values.", "claims");
            }

            return CopyClaim(claim);
        }).ToArray() ?? Array.Empty<Claim>();

        IdentityId = identityId;
        IdentityType = identityType;
        IsAuthenticated = isAuthenticated;
        _claims = copiedClaims;
    }

    /// <summary>Gets an anonymous, unauthenticated principal.</summary>
    public static UserPrincipal Anonymous => new UserPrincipal(null, IdentityType.Anonymous, false);

    /// <summary>Gets the identity identifier, if available.</summary>
    public string? IdentityId { get; }

    /// <summary>Gets the kind of identity.</summary>
    public IdentityType IdentityType { get; }

    /// <summary>Gets whether the identity has been authenticated.</summary>
    public bool IsAuthenticated { get; }

    /// <summary>Gets the display name from the standard name claim, if present.</summary>
    public string? Name => FindFirstClaim(ClaimTypes.Name, "name")?.Value;

    /// <summary>Gets defensive copies of the claims associated with this identity.</summary>
    public IReadOnlyCollection<Claim> Claims => Array.AsReadOnly(_claims.Select(CopyClaim).ToArray());

    /// <summary>Gets the role values from standard role claims.</summary>
    public IReadOnlyCollection<string> Roles => GetDistinctClaimValues(ClaimTypes.Role, "role");

    /// <summary>Gets the permission values from Aegis permission claims.</summary>
    public IReadOnlyCollection<string> Permissions => GetDistinctClaimValues(AegisClaimTypes.Permission);

    /// <summary>Checks whether the principal has the specified role.</summary>
    public bool IsInRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return false;
        }

        return _claims.Any(claim => IsRoleClaim(claim.Type) &&
            string.Equals(claim.Value, role, StringComparison.Ordinal));
    }

    /// <summary>Checks whether the principal has the specified permission.</summary>
    public bool HasPermission(string permission)
    {
        if (string.IsNullOrWhiteSpace(permission))
        {
            return false;
        }

        return _claims.Any(claim => claim.Type == AegisClaimTypes.Permission &&
            string.Equals(claim.Value, permission, StringComparison.Ordinal));
    }

    private Claim? FindFirstClaim(params string[] claimTypes) =>
        _claims.FirstOrDefault(claim => claimTypes.Contains(claim.Type, StringComparer.Ordinal));

    private IReadOnlyCollection<string> GetDistinctClaimValues(params string[] claimTypes)
    {
        string[] values = _claims
            .Where(claim => claimTypes.Contains(claim.Type, StringComparer.Ordinal))
            .Select(static claim => claim.Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return Array.AsReadOnly(values);
    }

    private static Claim CopyClaim(Claim claim)
    {
        var copy = new Claim(claim.Type, claim.Value, claim.ValueType, claim.Issuer, claim.OriginalIssuer);
        foreach (KeyValuePair<string, string> property in claim.Properties)
        {
            copy.Properties[property.Key] = property.Value;
        }

        return copy;
    }

    private static bool IsRoleClaim(string claimType) =>
        claimType == ClaimTypes.Role || claimType == "role";
}
