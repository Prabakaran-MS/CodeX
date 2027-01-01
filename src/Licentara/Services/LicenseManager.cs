namespace CoreX.Licentara.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class LicenseManager : ILicenseManager
{
    private readonly ILicenseStore _store;
    private readonly ILicenseValidator _validator;
    private readonly IEntitlementEvaluator _entitlements;
    private readonly IQuotaStore _quotas;

    public LicenseManager(ILicenseStore store, ILicenseValidator validator, IEntitlementEvaluator entitlements, IQuotaStore quotas)
    {
        _store = store;
        _validator = validator;
        _entitlements = entitlements;
        _quotas = quotas;
    }

    public async Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken = default)
    {
        string? token = await _store.LoadAsync(cancellationToken).ConfigureAwait(false);
        return token is null ? LicenseValidationResult.Failure("not_found", "No license is installed.") : _validator.Validate(token);
    }

    public async Task<bool> HasEntitlementAsync(string entitlement, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entitlement)) throw new ArgumentException("An entitlement is required.", nameof(entitlement));
        LicenseValidationResult result = await ValidateAsync(cancellationToken).ConfigureAwait(false);
        return result.IsValid && _entitlements.IsGranted(result.License!, entitlement);
    }

    public async Task<QuotaDecision> ConsumeQuotaAsync(string quota, long amount, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(quota)) throw new ArgumentException("A quota is required.", nameof(quota));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        LicenseValidationResult result = await ValidateAsync(cancellationToken).ConfigureAwait(false);
        if (!result.IsValid) return new QuotaDecision(false, result.Code, 0, 0, amount);
        License license = result.License!;
        if (!license.Quotas.TryGetValue(quota, out long limit))
            return new QuotaDecision(false, "quota_not_granted", 0, 0, amount);
        return await _quotas.TryConsumeAsync(license.Id, quota, limit, amount, cancellationToken).ConfigureAwait(false);
    }
}
