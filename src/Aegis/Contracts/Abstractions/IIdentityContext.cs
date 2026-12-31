namespace CoreX.Aegis.Contracts.Abstractions;

using System.Collections.Generic;
using System.Security.Claims;
using CoreX.Aegis.Identity;

/// <summary>Provides the identity associated with the current execution scope.</summary>
/// <remarks>Implementations must isolate identity state per execution/request scope.</remarks>
public interface IIdentityContext
{
    /// <summary>Gets the current identity, or <see langword="null"/> when no identity is established.</summary>
    UserPrincipal? Current { get; }

    /// <summary>Gets whether the current identity is authenticated.</summary>
    bool IsAuthenticated { get; }

    /// <summary>Gets the current identity identifier, if available.</summary>
    string? IdentityId { get; }

    /// <summary>Gets the current identity's claims, or an empty collection when there is no identity.</summary>
    IReadOnlyCollection<Claim> Claims { get; }
}
