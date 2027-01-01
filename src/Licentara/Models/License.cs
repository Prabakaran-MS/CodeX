namespace CoreX.Licentara.Models;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CoreX.Licentara.Security;

/// <summary>Claims extracted from a successfully verified license.</summary>
public sealed class License
{
    internal License(Guid id, string issuer, string audience, string organization, string productId, string plan,
        string status, DateTimeOffset issuedAt, DateTimeOffset notBefore, DateTimeOffset expiresAt,
        IEnumerable<string> entitlements, IDictionary<string, long> quotas, string keyId, int version)
    {
        Identity = new LicenseIdentity(id, issuer, audience);
        Subject = new LicenseSubject(organization, productId);
        PlanDetails = new LicensePlan(plan);
        Status = status;
        Validity = new LicenseValidity(issuedAt, notBefore, expiresAt);
        Signature = new LicenseSignature(LicenseSigningAlgorithm.Rs256, keyId);
        Entitlements = Array.AsReadOnly(new List<string>(entitlements).ToArray());
        Quotas = new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(quotas, StringComparer.Ordinal));
        EntitlementDetails = Array.AsReadOnly(Entitlements.Select(name => new LicenseEntitlement(name)).ToArray());
        QuotaDetails = Array.AsReadOnly(Quotas.Select(pair => new LicenseQuota(pair.Key, pair.Value)).ToArray());
        Version = version;
    }

    public LicenseIdentity Identity { get; }
    public LicenseSubject Subject { get; }
    public LicensePlan PlanDetails { get; }
    public LicenseValidity Validity { get; }
    public LicenseSignature Signature { get; }
    public IReadOnlyList<LicenseEntitlement> EntitlementDetails { get; }
    public IReadOnlyList<LicenseQuota> QuotaDetails { get; }
    public Guid Id => Identity.Id;
    public string Issuer => Identity.Issuer;
    public string Audience => Identity.Audience;
    public string Organization => Subject.Organization;
    public string ProductId => Subject.ProductId;
    public string Plan => PlanDetails.Name;
    public string Status { get; }
    public DateTimeOffset IssuedAt => Validity.IssuedAt;
    public DateTimeOffset NotBefore => Validity.NotBefore;
    public DateTimeOffset ExpiresAt => Validity.ExpiresAt;
    public IReadOnlyList<string> Entitlements { get; }
    public IReadOnlyDictionary<string, long> Quotas { get; }
    public string KeyId => Signature.KeyId;
    public int Version { get; }
}
