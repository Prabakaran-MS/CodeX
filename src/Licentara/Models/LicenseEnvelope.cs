namespace CoreX.Licentara.Models;

using System;

/// <summary>Transport wrapper; its metadata is not authenticated independently of the token.</summary>
public sealed record LicenseEnvelope(string Format, int FormatVersion, string TokenType, string LicenseId, string Token);
