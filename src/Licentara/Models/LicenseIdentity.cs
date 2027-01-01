namespace CoreX.Licentara.Models;

using System;

public sealed record LicenseIdentity(Guid Id, string Issuer, string Audience);
