namespace CoreX.Licentara.Security;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;
using Microsoft.IdentityModel.Tokens;

/// <summary>Verifies JWS tokens against explicitly trusted public keys before reading license claims.</summary>
public sealed class LicenseSignatureVerifier : ILicenseSignatureVerifier
{
    private const int MaximumTokenLength = 131072;
    private readonly Dictionary<string, string> _keys;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeSpan _skew;
    private readonly ILicenseClock _clock;

    public LicenseSignatureVerifier(LicentaraOptions options, ILicenseClock clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
            throw new ArgumentException("Issuer and audience are required.", nameof(options));
        if (options.ClockSkew < TimeSpan.Zero || options.ClockSkew > TimeSpan.FromDays(1))
            throw new ArgumentException("Clock skew must be between zero and one day.", nameof(options));
        _issuer = options.Issuer;
        _audience = options.Audience;
        _skew = options.ClockSkew;
        _keys = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (LicenseVerificationKey key in options.VerificationKeys)
        {
            if (!ValidText(key.KeyId, 128) || string.IsNullOrWhiteSpace(key.PublicKeyPem) ||
                key.PublicKeyPem.Contains("PRIVATE KEY", StringComparison.OrdinalIgnoreCase) ||
                !_keys.TryAdd(key.KeyId, key.PublicKeyPem))
                throw new ArgumentException("Verification keys must be unique public keys with non-empty identifiers.", nameof(options));
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(key.PublicKeyPem);
            if (rsa.KeySize < 2048) throw new ArgumentException("RSA verification keys must be at least 2048 bits.", nameof(options));
        }
        if (_keys.Count == 0) throw new ArgumentException("At least one verification key is required.", nameof(options));
    }

    public LicenseValidationResult Verify(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaximumTokenLength)
            return LicenseValidationResult.Failure("invalid_token", "The license token is missing or malformed.");
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        try
        {
            if (!handler.CanReadToken(token))
                return LicenseValidationResult.Failure("invalid_token", "The license token is malformed.");
            JwtSecurityToken header = handler.ReadJwtToken(token);
            if (!string.Equals(header.Header.Alg, LicenseSigningAlgorithm.Rs256, StringComparison.Ordinal))
                return LicenseValidationResult.Failure("unsupported_algorithm", "The signing algorithm is not allowed.");
            if (string.IsNullOrWhiteSpace(header.Header.Kid) || !_keys.TryGetValue(header.Header.Kid, out string? pem))
                return LicenseValidationResult.Failure("unknown_key", "The signing key is not trusted.");

            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            var validation = new TokenValidationParameters
            {
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false },
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new RsaSecurityKey(rsa) { KeyId = header.Header.Kid },
                TryAllIssuerSigningKeys = false,
                ValidAlgorithms = new[] { LicenseSigningAlgorithm.Rs256 },
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                IgnoreTrailingSlashWhenValidatingAudience = false,
                ValidateLifetime = true,
                ClockSkew = _skew,
                LifetimeValidator = (notBefore, expires, _, _) =>
                {
                    if (!notBefore.HasValue || !expires.HasValue)
                        throw new SecurityTokenInvalidLifetimeException("License lifetime is required.");
                    DateTimeOffset now = _clock.UtcNow;
                    if (new DateTimeOffset(DateTime.SpecifyKind(expires.Value, DateTimeKind.Utc)) <= now - _skew)
                        throw new SecurityTokenExpiredException("License expired.");
                    if (new DateTimeOffset(DateTime.SpecifyKind(notBefore.Value, DateTimeKind.Utc)) > now + _skew)
                        throw new SecurityTokenNotYetValidException("License is not yet valid.");
                    return true;
                }
            };
            handler.ValidateToken(token, validation, out SecurityToken validated);
            if (validated is not JwtSecurityToken verified)
                return LicenseValidationResult.Failure("invalid_token", "The license token is malformed.");
            return ReadVerifiedClaims(verified);
        }
        catch (SecurityTokenExpiredException)
        {
            return LicenseValidationResult.Failure("expired", "The license has expired.");
        }
        catch (SecurityTokenNotYetValidException)
        {
            return LicenseValidationResult.Failure("not_yet_valid", "The license is not yet valid.");
        }
        catch (SecurityTokenInvalidLifetimeException)
        {
            return LicenseValidationResult.Failure("invalid_lifetime", "The license is expired or not yet valid.");
        }
        catch (SecurityTokenException)
        {
            return LicenseValidationResult.Failure("verification_failed", "The license could not be verified.");
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or JsonException or OverflowException)
        {
            return LicenseValidationResult.Failure("invalid_token", "The license token or its claims are malformed.");
        }
    }

    private LicenseValidationResult ReadVerifiedClaims(JwtSecurityToken jwt)
    {
        using JsonDocument document = JsonDocument.Parse(jwt.Payload.SerializeToJson());
        JsonElement payload = document.RootElement;
        if (!TryString(payload, "jti", out string idText) || !Guid.TryParse(idText, out Guid id) || id == Guid.Empty ||
            !TryString(payload, "sub", out string organization) || !TryString(payload, "product_id", out string product) ||
            !ValidText(product, 128) || !TryString(payload, "plan", out string plan) || !ValidText(plan, 128) ||
            !TryString(payload, "status", out string status) ||
            !TryInt64(payload, "iat", out long issued) || !TryInt64(payload, "nbf", out long start) ||
            !TryInt64(payload, "exp", out long end) || !TryInt64(payload, "license_version", out long version) || version != 1 ||
            !payload.TryGetProperty("entitlements", out JsonElement entitlements) || entitlements.ValueKind != JsonValueKind.Array ||
            !payload.TryGetProperty("quotas", out JsonElement quotas) || quotas.ValueKind != JsonValueKind.Object)
            return LicenseValidationResult.Failure("invalid_claims", "Required license claims are missing or invalid.");

        var grants = new HashSet<string>(StringComparer.Ordinal);
        if (entitlements.GetArrayLength() > 256)
            return LicenseValidationResult.Failure("invalid_claims", "License entitlements are invalid.");
        foreach (JsonElement entitlement in entitlements.EnumerateArray())
            if (entitlement.ValueKind != JsonValueKind.String || !ValidText(entitlement.GetString(), 128) ||
                !grants.Add(entitlement.GetString()!))
                return LicenseValidationResult.Failure("invalid_claims", "License entitlements are invalid.");
        var limits = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (JsonProperty quota in quotas.EnumerateObject())
            if (limits.Count >= 256 || !ValidText(quota.Name, 128) || quota.Value.ValueKind != JsonValueKind.Number ||
                !quota.Value.TryGetInt64(out long limit) || limit < 0 || !limits.TryAdd(quota.Name, limit))
                return LicenseValidationResult.Failure("invalid_claims", "License quotas are invalid.");
        DateTimeOffset issuedAt = DateTimeOffset.FromUnixTimeSeconds(issued);
        DateTimeOffset notBefore = DateTimeOffset.FromUnixTimeSeconds(start);
        DateTimeOffset expiresAt = DateTimeOffset.FromUnixTimeSeconds(end);
        if (expiresAt <= notBefore || issuedAt > _clock.UtcNow + _skew)
            return LicenseValidationResult.Failure("invalid_lifetime", "The license lifetime is invalid.");
        return LicenseValidationResult.Success(new License(id, _issuer, _audience, organization, product, plan, status,
            issuedAt, notBefore, expiresAt, grants, limits, jwt.Header.Kid, (int)version));
    }

    private static bool TryString(JsonElement payload, string name, out string value)
    {
        value = "";
        if (!payload.TryGetProperty(name, out JsonElement element) || element.ValueKind != JsonValueKind.String) return false;
        value = element.GetString() ?? "";
        return ValidText(value, 256);
    }

    private static bool TryInt64(JsonElement payload, string name, out long value)
    {
        value = 0;
        return payload.TryGetProperty(name, out JsonElement element) &&
            element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out value);
    }

    private static bool ValidText(string? value, int maximumLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximumLength &&
        value == value.Trim() && !value.Any(char.IsControl);
}
