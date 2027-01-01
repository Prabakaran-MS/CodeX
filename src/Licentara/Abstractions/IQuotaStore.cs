namespace CoreX.Licentara.Abstractions;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;

/// <summary>Implementations must atomically test and increment usage across their consistency boundary.</summary>
public interface IQuotaStore
{
    Task<QuotaDecision> TryConsumeAsync(Guid licenseId, string quota, long limit, long amount, CancellationToken cancellationToken = default);
}
