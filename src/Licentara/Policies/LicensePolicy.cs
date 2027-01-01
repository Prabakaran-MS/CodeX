namespace CoreX.Licentara.Policies;

using System;
using CoreX.Licentara.Models;

/// <summary>Advisory mode reports failures but does not permit quota consumption.</summary>
public sealed class LicensePolicy
{
    public LicensePolicy(LicenseEnforcementMode mode = LicenseEnforcementMode.Strict)
    {
        if (!Enum.IsDefined(typeof(LicenseEnforcementMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        Mode = mode;
    }

    public LicenseEnforcementMode Mode { get; }
    public LicensePolicyDecision Evaluate(LicenseValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        bool advisory = !result.IsValid && Mode == LicenseEnforcementMode.Advisory;
        return new LicensePolicyDecision(result.IsValid || advisory, advisory, result);
    }
}
