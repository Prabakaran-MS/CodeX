namespace CoreX.Aegis.Authorization;

using System;

/// <summary>Describes a non-sensitive reason an authorization requirement was not satisfied.</summary>
public sealed class AuthorizationFailure
{
    /// <summary>Initializes a failure with a stable, non-sensitive reason code.</summary>
    /// <param name="code">A non-empty code suitable for application handling.</param>
    public AuthorizationFailure(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("A failure code is required.", nameof(code));
        }

        Code = code;
    }

    /// <summary>Gets the stable failure code without exposing internal details.</summary>
    public string Code { get; }
}
