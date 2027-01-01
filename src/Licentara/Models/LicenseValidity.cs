namespace CoreX.Licentara.Models;

using System;

public sealed record LicenseValidity(DateTimeOffset IssuedAt, DateTimeOffset NotBefore, DateTimeOffset ExpiresAt);
