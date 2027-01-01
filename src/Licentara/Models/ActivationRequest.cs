namespace CoreX.Licentara.Models;

using System;

public sealed record ActivationRequest(string LicenseId, string InstallationId);
