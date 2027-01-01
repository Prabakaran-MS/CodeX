namespace CoreX.Licentara.Issuer;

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
using CoreX.Licentara.Models;
using Microsoft.IdentityModel.Tokens;

public static class JwtLicenseSigner
{
    public static string CreateToken(LicenseCreationOptions request, string encryptedPrivatePem, string password, DateTimeOffset issuedAt)
    {
        ValidateRequest(request, issuedAt);
        if (string.IsNullOrEmpty(encryptedPrivatePem) || string.IsNullOrEmpty(password))
            throw new ArgumentException("An encrypted private key and passphrase are required.");
        using RSA rsa = RSA.Create();
        rsa.ImportFromEncryptedPem(encryptedPrivatePem, password);
        if (rsa.KeySize < 2048) throw new ArgumentException("RSA signing keys must be at least 2048 bits.");
        var key = new RsaSecurityKey(rsa)
        {
            KeyId = request.KeyId,
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }
        };
        var payload = new JwtPayload
        {
            ["iss"] = request.Issuer,
            ["aud"] = request.Audience,
            ["sub"] = request.Organization,
            ["jti"] = request.Id.ToString("D"),
            ["iat"] = issuedAt.ToUnixTimeSeconds(),
            ["nbf"] = request.NotBefore.ToUnixTimeSeconds(),
            ["exp"] = request.ExpiresAt.ToUnixTimeSeconds(),
            ["product_id"] = request.ProductId,
            ["plan"] = request.Plan,
            ["status"] = "active",
            ["license_version"] = 1,
            ["entitlements"] = request.Entitlements.ToArray(),
            ["quotas"] = new Dictionary<string, long> { ["users"] = request.MaxUsers, ["devices"] = request.MaxDevices }
        };
        var header = new JwtHeader(new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(header, payload));
    }

    private static void ValidateRequest(LicenseCreationOptions request, DateTimeOffset issuedAt)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Id == Guid.Empty || !ValidText(request.Issuer, 256) || !ValidText(request.Audience, 256) ||
            !ValidText(request.Organization, 256) || !ValidText(request.ProductId, 128) ||
            !ValidText(request.Plan, 128) || !ValidText(request.KeyId, 128))
            throw new ArgumentException("License ID and bounded, non-empty issuer, audience, organization, product, plan and key ID are required.");
        if (request.NotBefore.ToUnixTimeSeconds() >= request.ExpiresAt.ToUnixTimeSeconds() ||
            request.ExpiresAt.ToUnixTimeSeconds() <= issuedAt.ToUnixTimeSeconds())
            throw new ArgumentException("Expiration must be after the start and issuance times.");
        if (request.MaxUsers < 0 || request.MaxDevices < 0)
            throw new ArgumentException("Quota limits must be non-negative.");
        if (request.Entitlements is null || request.Entitlements.Count > 256 || request.Entitlements.Any(value => !ValidText(value, 128)) ||
            request.Entitlements.Distinct(StringComparer.Ordinal).Count() != request.Entitlements.Count)
            throw new ArgumentException("Entitlements must be non-empty and unique.");
    }

    private static bool ValidText(string? value, int maximumLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength &&
        value == value.Trim() && !value.Any(char.IsControl);
}
