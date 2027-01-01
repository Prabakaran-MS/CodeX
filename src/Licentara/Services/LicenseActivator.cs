namespace CoreX.Licentara.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class LicenseActivator : ILicenseActivator
{
    private readonly IActivationProvider _provider;
    public LicenseActivator(IActivationProvider provider) => _provider = provider ?? throw new ArgumentNullException(nameof(provider));
    public Task<ActivationResult> ActivateAsync(ActivationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.LicenseId) || string.IsNullOrWhiteSpace(request.InstallationId))
            throw new ArgumentException("License and installation identifiers are required.", nameof(request));
        return _provider.ActivateAsync(request, cancellationToken);
    }
}
