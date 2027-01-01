namespace CoreX.Licentara.Policies;

using System;
using CoreX.Licentara.Models;

public sealed record LicensePolicyDecision(bool Allowed, bool IsAdvisory, LicenseValidationResult Validation);
