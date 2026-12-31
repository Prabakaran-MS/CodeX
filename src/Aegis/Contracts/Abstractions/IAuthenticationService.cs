namespace CoreX.Aegis.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authentication;

/// <summary>Coordinates authentication using registered authentication providers.</summary>
public interface IAuthenticationService
{
    /// <summary>Authenticates a typed request without exposing credential details in the result.</summary>
    Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default);
}
