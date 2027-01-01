namespace CoreX.Licentara.Tests;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.DependencyInjection;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;
using CoreX.Licentara.Policies;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using CoreX.Licentara.Storage;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class LicensingTests
{
    [Fact]
    public void ValidatesClaimsAndTimeAfterSignature()
    {
        using var fixture = new Fixture();
        string token = fixture.Token();
        var result = fixture.Validator().Validate(token);
        Assert.True(result.IsValid);
        Assert.Equal(fixture.Id, result.License!.Id);
        Assert.Equal("pro", result.License.Plan);
        Assert.Equal("wrong_product", fixture.Validator(product: "other").Validate(token).Code);
        Assert.Equal("wrong_organization", fixture.Validator(organization: "other").Validate(token).Code);
        Assert.Equal("verification_failed", fixture.Validator(issuer: "wrong").Validate(token).Code);
        Assert.Equal("verification_failed", fixture.Validator(audience: "wrong").Validate(token).Code);
        Assert.Equal("inactive", fixture.Validator().Validate(fixture.Token(status: "inactive")).Code);
        Assert.Equal("expired", fixture.Validator().Validate(fixture.Token(expiry: fixture.Now.AddSeconds(-1))).Code);
        Assert.Equal("not_yet_valid", fixture.Validator().Validate(fixture.Token(start: fixture.Now.AddMinutes(1))).Code);
        Assert.Equal("invalid_claims", fixture.Validator().Validate(fixture.Token(includeQuotas: false)).Code);
    }

    [Fact]
    public void RejectsTamperingWrongKeysAndAlgorithms()
    {
        using var fixture = new Fixture();
        string token = fixture.Token();
        string[] pieces = token.Split('.');
        byte[] payload = Base64UrlEncoder.DecodeBytes(pieces[1]);
        string changed = Encoding.UTF8.GetString(payload).Replace("customer-one", "customer-two", StringComparison.Ordinal);
        pieces[1] = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(changed));
        Assert.False(fixture.Validator().Validate(string.Join(".", pieces)).IsValid);
        using RSA other = RSA.Create(2048);
        Assert.False(fixture.Validator().Validate(fixture.Token(signingRsa: other)).IsValid);
        var handler = new JwtSecurityTokenHandler();
        var symmetric = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)) { KeyId = "key-1" };
        var hs = new JwtSecurityToken(new JwtHeader(new SigningCredentials(symmetric, SecurityAlgorithms.HmacSha256)),
            new JwtPayload { ["sub"] = "customer-one" });
        Assert.Equal("unsupported_algorithm", fixture.Validator().Validate(handler.WriteToken(hs)).Code);
        Assert.Equal("unknown_key", fixture.Validator().Validate(fixture.Token(keyId: "unknown")).Code);
        Assert.Equal("invalid_token", fixture.Validator().Validate("bad").Code);
    }

    [Fact]
    public void ClockSkewAndKeyRotationAreExplicit()
    {
        using var fixture = new Fixture();
        using RSA rotated = RSA.Create(2048);
        var options = new LicentaraOptions
        {
            Issuer = "issuer", Audience = "audience", ProductId = "product", Organization = "customer-one",
            ClockSkew = TimeSpan.FromMinutes(2)
        };
        options.VerificationKeys.Add(new LicenseVerificationKey("key-1", fixture.PublicKey));
        options.VerificationKeys.Add(new LicenseVerificationKey("key-2", rotated.ExportSubjectPublicKeyInfoPem()));
        var validator = new LicenseValidator(new LicenseSignatureVerifier(options, new TestClock(fixture.Now)), options);
        Assert.True(validator.Validate(fixture.Token(signingRsa: rotated, keyId: "key-2", expiry: fixture.Now.AddMinutes(-1))).IsValid);
        Assert.Equal("expired", validator.Validate(fixture.Token(signingRsa: rotated, keyId: "key-2", expiry: fixture.Now.AddMinutes(-3))).Code);
        options.VerificationKeys.RemoveAt(1);
        var afterRemoval = new LicenseValidator(new LicenseSignatureVerifier(options, new TestClock(fixture.Now)), options);
        Assert.Equal("unknown_key", afterRemoval.Validate(fixture.Token(signingRsa: rotated, keyId: "key-2")).Code);
    }

    [Fact]
    public async Task DependencyInjectionResolvesConfiguredStores()
    {
        using var fixture = new Fixture();
        var store = new InMemoryLicenseStore();
        await store.SaveAsync(fixture.Token());
        var services = new ServiceCollection();
        services.AddSingleton<ILicenseStore>(store);
        services.AddSingleton<IQuotaStore, InMemoryQuotaStore>();
        services.AddSingleton<ILicenseClock>(new TestClock(fixture.Now));
        services.AddLicentara(options =>
        {
            options.Issuer = "issuer"; options.Audience = "audience"; options.ProductId = "product";
            options.Organization = "customer-one"; options.ClockSkew = TimeSpan.Zero;
            options.VerificationKeys.Add(new LicenseVerificationKey("key-1", fixture.PublicKey));
        });
        using ServiceProvider provider = services.BuildServiceProvider();
        var manager = provider.GetRequiredService<ILicenseManager>();
        Assert.True((await manager.ValidateAsync()).IsValid);
        Assert.True(await manager.HasEntitlementAsync("reports"));
        Assert.True((await manager.ConsumeQuotaAsync("users", 1)).Allowed);
    }

    [Fact]
    public async Task ActivationIsDelegatedToTheConfiguredProvider()
    {
        var provider = new TestActivationProvider();
        var service = new LicenseActivator(provider);
        ActivationResult result = await service.ActivateAsync(new ActivationRequest("license-id", "installation-id"));
        Assert.True(result.Succeeded);
        Assert.Equal("license-id", provider.LastRequest!.LicenseId);
        await Assert.ThrowsAsync<ArgumentException>(() => service.ActivateAsync(new ActivationRequest("", "installation-id")));
    }

    [Fact]
    public void EvaluatesEntitlementsAndQuotaBoundaries()
    {
        using var fixture = new Fixture();
        var license = fixture.Validator().Validate(fixture.Token()).License!;
        var entitlements = new EntitlementEvaluator();
        Assert.True(entitlements.IsGranted(license, "reports"));
        Assert.False(entitlements.IsGranted(license, "Reports"));
        var quotas = new QuotaEvaluator();
        Assert.True(quotas.Evaluate(license, "users", 4, 1).Allowed);
        Assert.False(quotas.Evaluate(license, "users", 5, 1).Allowed);
        Assert.False(quotas.Evaluate(license, "missing", 0, 1).Allowed);
        Assert.False(quotas.Evaluate(license, "users", long.MaxValue, long.MaxValue).Allowed);
    }

    [Fact]
    public async Task QuotasAreAtomicAndManagerFailsClosed()
    {
        using var fixture = new Fixture();
        var tokenStore = new InMemoryLicenseStore();
        var quotaStore = new InMemoryQuotaStore();
        var manager = new LicenseManager(tokenStore, fixture.Validator(), new EntitlementEvaluator(), quotaStore);
        Assert.False(await manager.HasEntitlementAsync("reports"));
        Assert.False((await manager.ConsumeQuotaAsync("users", 1)).Allowed);
        await tokenStore.SaveAsync(fixture.Token());
        Assert.True(await manager.HasEntitlementAsync("reports"));
        var results = await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => manager.ConsumeQuotaAsync("users", 1)));
        Assert.Equal(5, results.Count(result => result.Allowed));
    }

    [Fact]
    public void AdvisoryPolicyReportsTheUnderlyingFailure()
    {
        var failure = LicenseValidationResult.Failure("expired", "Expired.");
        Assert.False(new LicensePolicy().Evaluate(failure).Allowed);
        LicensePolicyDecision advisory = new LicensePolicy(LicenseEnforcementMode.Advisory).Evaluate(failure);
        Assert.True(advisory.Allowed);
        Assert.True(advisory.IsAdvisory);
        Assert.Equal("expired", advisory.Validation.Code);
    }

    [Fact]
    public async Task FileStoreLoadsTokenAndIgnoresEnvelopeMetadata()
    {
        string file = Path.Combine(Path.GetTempPath(), "licentara-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var store = new FileLicenseStore(file);
            Assert.Null(await store.LoadAsync());
            await store.SaveAsync("header.payload.signature");
            Assert.Equal("header.payload.signature", await store.LoadAsync());
            await File.WriteAllTextAsync(file, JsonSerializer.Serialize(new { licenseId = "untrusted", token = "signed.token.value" }));
            Assert.Equal("signed.token.value", await store.LoadAsync());
        }
        finally { File.Delete(file); }
    }

    private sealed class Fixture : IDisposable
    {
        private readonly RSA _rsa = RSA.Create(2048);
        public readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
        public readonly Guid Id = Guid.NewGuid();
        public string PublicKey => _rsa.ExportSubjectPublicKeyInfoPem();

        public LicenseValidator Validator(string issuer = "issuer", string audience = "audience", string product = "product", string organization = "customer-one")
        {
            var options = new LicentaraOptions { Issuer = issuer, Audience = audience, ProductId = product, Organization = organization, ClockSkew = TimeSpan.Zero };
            options.VerificationKeys.Add(new LicenseVerificationKey("key-1", _rsa.ExportSubjectPublicKeyInfoPem()));
            return new LicenseValidator(new LicenseSignatureVerifier(options, new TestClock(Now)), options);
        }

        public string Token(DateTimeOffset? start = null, DateTimeOffset? expiry = null, string status = "active",
            bool includeQuotas = true, RSA? signingRsa = null, string keyId = "key-1")
        {
            var payload = new JwtPayload
            {
                ["iss"] = "issuer", ["aud"] = "audience", ["sub"] = "customer-one", ["jti"] = Id.ToString("D"),
                ["iat"] = Now.AddHours(-2).ToUnixTimeSeconds(),
                ["nbf"] = (start ?? Now.AddHours(-1)).ToUnixTimeSeconds(),
                ["exp"] = (expiry ?? Now.AddHours(1)).ToUnixTimeSeconds(),
                ["product_id"] = "product", ["plan"] = "pro", ["status"] = status, ["license_version"] = 1,
                ["entitlements"] = new[] { "reports" }
            };
            if (includeQuotas) payload["quotas"] = new Dictionary<string, long> { ["users"] = 5, ["devices"] = 2 };
            var key = new RsaSecurityKey(signingRsa ?? _rsa) { KeyId = keyId };
            return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
                new JwtHeader(new SigningCredentials(key, SecurityAlgorithms.RsaSha256)), payload));
        }

        public void Dispose() => _rsa.Dispose();
    }

    private sealed record TestClock(DateTimeOffset UtcNow) : ILicenseClock;

    private sealed class TestActivationProvider : IActivationProvider
    {
        public ActivationRequest? LastRequest { get; private set; }
        public Task<ActivationResult> ActivateAsync(ActivationRequest request, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastRequest = request;
            return Task.FromResult(new ActivationResult(true, "activated", "Activated."));
        }
    }
}
