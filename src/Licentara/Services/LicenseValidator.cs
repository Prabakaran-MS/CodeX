namespace CoreX.Licentara.Services;

using System;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;

public sealed class LicenseValidator : ILicenseValidator
{
    private readonly ILicenseSignatureVerifier _verifier;
    private readonly string _product;
    private readonly string _organization;

    public LicenseValidator(ILicenseSignatureVerifier verifier, LicentaraOptions options)
    {
        _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ProductId) || string.IsNullOrWhiteSpace(options.Organization))
            throw new ArgumentException("Expected product and organization are required.", nameof(options));
        _product = options.ProductId;
        _organization = options.Organization;
    }

    public LicenseValidationResult Validate(string token)
    {
        LicenseValidationResult result = _verifier.Verify(token);
        if (!result.IsValid) return result;
        License license = result.License ?? throw new InvalidOperationException("The verifier returned no verified license.");
        if (!string.Equals(license.ProductId, _product, StringComparison.Ordinal))
            return LicenseValidationResult.Failure("wrong_product", "The license is for a different product.");
        if (!string.Equals(license.Organization, _organization, StringComparison.Ordinal))
            return LicenseValidationResult.Failure("wrong_organization", "The license is for a different organization.");
        if (!string.Equals(license.Status, "active", StringComparison.Ordinal))
            return LicenseValidationResult.Failure("inactive", "The license is not active.");
        return result;
    }
}
