namespace CoreX.Licentara.Storage;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

/// <summary>Process-local quota usage for testing; it is not durable or distributed.</summary>
public sealed class InMemoryQuotaStore : IQuotaStore
{
    private readonly object _gate = new();
    private readonly Dictionary<(Guid LicenseId, string Quota), long> _usage = new();

    public Task<QuotaDecision> TryConsumeAsync(Guid licenseId, string quota, long limit, long amount, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (licenseId == Guid.Empty || string.IsNullOrWhiteSpace(quota) || limit < 0 || amount <= 0)
            throw new ArgumentException("Invalid quota consumption request.");
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = (licenseId, quota);
            _usage.TryGetValue(key, out long current);
            bool allowed = current <= limit && amount <= limit - current;
            if (allowed) _usage[key] = current + amount;
            return Task.FromResult(new QuotaDecision(allowed, allowed ? "consumed" : "quota_exceeded", limit, current, amount));
        }
    }
}
