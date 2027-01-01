namespace CoreX.Licentara.Models;

using System;

/// <summary>A validation outcome. A license is present only on success.</summary>
public sealed record LicenseValidationResult(bool IsValid, string Code, string Message, License? License)
{
    public static LicenseValidationResult Success(License license) => new(true, "valid", "License is valid.", license);
    public static LicenseValidationResult Failure(string code, string message) => new(false, code, message, null);
}
