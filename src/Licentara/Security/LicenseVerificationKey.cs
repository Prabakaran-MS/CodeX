namespace CoreX.Licentara.Security;

/// <summary>A trusted RSA public key in PEM format and its issuer-assigned identifier.</summary>
public sealed record LicenseVerificationKey(string KeyId, string PublicKeyPem);
