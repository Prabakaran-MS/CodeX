namespace CoreX.Aegis.Authentication;

using System;
using CoreX.Aegis.Identity;

/// <summary>Represents a standardized authentication outcome.</summary>
public sealed class AuthenticationResult
{
    private AuthenticationResult(AuthenticationStatus status, UserPrincipal? principal)
    {
        Status = status;
        Principal = principal;
    }

    /// <summary>Gets the authentication outcome category.</summary>
    public AuthenticationStatus Status { get; }

    /// <summary>Gets the authenticated principal, or <see langword="null"/> on failure.</summary>
    public UserPrincipal? Principal { get; }

    /// <summary>Gets whether authentication succeeded.</summary>
    public bool Succeeded => Status == AuthenticationStatus.Succeeded;

    /// <summary>Creates a successful result for an authenticated principal.</summary>
    /// <param name="principal">The authenticated identity.</param>
    /// <returns>A successful result.</returns>
    public static AuthenticationResult Success(UserPrincipal principal)
    {
        if (principal is null)
        {
            throw new ArgumentNullException(nameof(principal));
        }

        if (!principal.IsAuthenticated)
        {
            throw new ArgumentException("The principal must be authenticated.", nameof(principal));
        }

        return new AuthenticationResult(AuthenticationStatus.Succeeded, principal);
    }

    /// <summary>Creates a failure result without retaining or exposing submitted credentials.</summary>
    /// <param name="status">A failure status; <see cref="AuthenticationStatus.Succeeded"/> is not valid.</param>
    /// <returns>A failed result with no principal.</returns>
    public static AuthenticationResult Failure(AuthenticationStatus status)
    {
        if (status == AuthenticationStatus.Succeeded || !Enum.IsDefined(typeof(AuthenticationStatus), status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), "A valid failure status is required.");
        }

        return new AuthenticationResult(status, null);
    }
}
