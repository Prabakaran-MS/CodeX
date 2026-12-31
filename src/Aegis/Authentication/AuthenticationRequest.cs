namespace CoreX.Aegis.Authentication;

using System;

/// <summary>Base type for strongly typed, provider-specific authentication requests.</summary>
/// <remarks>Derived requests should never expose credentials through logs or diagnostic text.</remarks>
public abstract class AuthenticationRequest
{
    /// <summary>Initializes an authentication request for the named scheme.</summary>
    /// <param name="scheme">A non-empty, non-secret authentication scheme name.</param>
    protected AuthenticationRequest(string scheme)
    {
        if (string.IsNullOrWhiteSpace(scheme))
        {
            throw new ArgumentException("A scheme name is required.", nameof(scheme));
        }

        Scheme = scheme;
    }

    /// <summary>Gets the scheme used to select an authentication provider.</summary>
    public string Scheme { get; }
}
