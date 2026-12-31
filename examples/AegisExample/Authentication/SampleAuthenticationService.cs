namespace CoreX.AegisExample.Authentication;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authentication;
using CoreX.Aegis.Contracts.Abstractions;

/// <summary>Small example coordinator that dispatches requests to an available provider.</summary>
/// <remarks>This is sample composition code, not the production Aegis orchestration service.</remarks>
internal sealed class SampleAuthenticationService : IAuthenticationService
{
    private readonly IEnumerable<IAuthenticationProvider> _providers;

    public SampleAuthenticationService(IEnumerable<IAuthenticationProvider> providers)
    {
        _providers = providers;
    }

    public async Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        foreach (IAuthenticationProvider provider in _providers)
        {
            if (provider.CanHandle(request))
            {
                return await provider.AuthenticateAsync(request, cancellationToken).ConfigureAwait(false);
            }
        }

        return AuthenticationResult.Failure(AuthenticationStatus.UnsupportedAuthenticationMethod);
    }
}
