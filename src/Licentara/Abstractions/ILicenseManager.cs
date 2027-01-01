namespace CoreX.Licentara.Abstractions;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;

public interface ILicenseManager
{
    Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken = default);
    Task<bool> HasEntitlementAsync(string entitlement, CancellationToken cancellationToken = default);
    Task<QuotaDecision> ConsumeQuotaAsync(string quota, long amount, CancellationToken cancellationToken = default);
}
