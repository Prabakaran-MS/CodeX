namespace CoreX.Licentara.Services;

using System;
using System.Linq;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class EntitlementEvaluator : IEntitlementEvaluator
{
    public bool IsGranted(License license, string entitlement)
    {
        ArgumentNullException.ThrowIfNull(license);
        if (string.IsNullOrWhiteSpace(entitlement)) throw new ArgumentException("An entitlement is required.", nameof(entitlement));
        return license.Entitlements.Contains(entitlement, StringComparer.Ordinal);
    }
}
