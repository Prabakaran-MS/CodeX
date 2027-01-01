namespace CoreX.Licentara.Models;

using System;

public sealed record QuotaDecision(bool Allowed, string Reason, long Limit, long Current, long Requested);
