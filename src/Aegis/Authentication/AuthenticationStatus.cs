namespace CoreX.Aegis.Authentication;

/// <summary>Describes the outcome category of an authentication attempt.</summary>
public enum AuthenticationStatus
{
    /// <summary>Authentication succeeded and produced an authenticated principal.</summary>
    Succeeded,

    /// <summary>The supplied credentials were not accepted.</summary>
    InvalidCredentials,

    /// <summary>The supplied credential has expired.</summary>
    ExpiredCredentials,

    /// <summary>The supplied token is invalid.</summary>
    InvalidToken,

    /// <summary>The identity is disabled.</summary>
    IdentityDisabled,

    /// <summary>The identity is locked.</summary>
    IdentityLocked,

    /// <summary>No provider supports the requested authentication method.</summary>
    UnsupportedAuthenticationMethod,

    /// <summary>An authentication provider failed to complete the request.</summary>
    ProviderFailure
}
