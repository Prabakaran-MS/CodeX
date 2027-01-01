namespace CoreX.Licentara.Options;

using System;
using System.Collections.Generic;
using CoreX.Licentara.Security;

public sealed class LicentaraOptions
{
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string ProductId { get; set; } = "";
    public string Organization { get; set; } = "";
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(2);
    public IList<LicenseVerificationKey> VerificationKeys { get; } = new List<LicenseVerificationKey>();
}
