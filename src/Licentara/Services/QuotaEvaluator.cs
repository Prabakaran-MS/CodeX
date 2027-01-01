namespace CoreX.Licentara.Services;

using System;
using System.Linq;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class QuotaEvaluator : IQuotaEvaluator
{
    public QuotaDecision Evaluate(License license, string quota, long current, long requested)
    {
        ArgumentNullException.ThrowIfNull(license);
        if (string.IsNullOrWhiteSpace(quota)) throw new ArgumentException("A quota is required.", nameof(quota));
        if (current < 0) throw new ArgumentOutOfRangeException(nameof(current), "Usage must be non-negative.");
        if (requested <= 0) throw new ArgumentOutOfRangeException(nameof(requested), "The request must be positive.");
        if (!license.Quotas.TryGetValue(quota, out long limit))
            return new QuotaDecision(false, "quota_not_granted", 0, current, requested);
        bool allowed = current <= limit && requested <= limit - current;
        return new QuotaDecision(allowed, allowed ? "within_quota" : "quota_exceeded", limit, current, requested);
    }
}
