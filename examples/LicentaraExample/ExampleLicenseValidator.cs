namespace CoreX.LicentaraExample;

using System;
using System.IO;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using CoreX.Licentara.Storage;

internal sealed class ExampleLicenseValidator
{
    private readonly ILicenseValidator _validator;
    private readonly IQuotaStore _quotas = new InMemoryQuotaStore();

    private ExampleLicenseValidator(string publicKey)
    {
        var options = new LicentaraOptions
        {
            Issuer = ExampleLicenseSettings.Issuer,
            Audience = ExampleLicenseSettings.Audience,
            Organization = ExampleLicenseSettings.Organization,
            ProductId = ExampleLicenseSettings.Product,
            ClockSkew = TimeSpan.Zero
        };
        options.VerificationKeys.Add(new LicenseVerificationKey(ExampleLicenseSettings.KeyId, publicKey));
        _validator = new LicenseValidator(new LicenseSignatureVerifier(options, new SystemClock()), options);
    }

    internal static async Task<ExampleLicenseValidator> CreateAsync(string publicKeyPath) =>
        new(await File.ReadAllTextAsync(publicKeyPath));

    internal async Task<ScenarioResult> ValidateAsync(string path)
    {
        ILicenseManager manager = new LicenseManager(new FileLicenseStore(path), _validator,
            new EntitlementEvaluator(), _quotas);
        LicenseValidationResult validation = await manager.ValidateAsync();
        bool reports = await manager.HasEntitlementAsync("reports");
        QuotaDecision quota = await manager.ConsumeQuotaAsync("users", 1);
        return new ScenarioResult(validation, reports, quota.Allowed);
    }
}

internal sealed record ScenarioResult(LicenseValidationResult Validation, bool Reports, bool QuotaAllowed);
