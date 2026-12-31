namespace CoreX.Vectra.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;

/// <summary>Coordinates the complete request processing pipeline.</summary>
public interface IRequestProcessor
{
    /// <summary>Processes a request and returns its standardized outcome.</summary>
    /// <remarks>Cancellation is represented by a result with the canceled error code.</remarks>
    Task<VectraResult> ProcessAsync(VectraRequest request, CancellationToken cancellationToken = default);
}