namespace CoreX.Aegis.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authentication;

/// <summary>Authenticates requests for a particular mechanism or provider.</summary>
public interface IAuthenticationProvider
{
    /// <summary>Gets the provider's stable, non-secret scheme name.</summary>
    string Scheme { get; }

    /// <summary>Indicates whether this provider can handle the supplied request type and scheme.</summary>
    bool CanHandle(AuthenticationRequest request);

    /// <summary>Validates the request and returns a standardized authentication result.</summary>
    Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default);
}
