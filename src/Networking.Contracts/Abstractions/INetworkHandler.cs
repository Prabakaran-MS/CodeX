namespace CoreX.Networking.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;

/// <summary>
/// Defines the contract for handling incoming network requests.
/// </summary>
public interface INetworkHandler
{
    /// <summary>
    /// Processes an incoming network request and returns a response.
    /// </summary>
    Task<NetworkResponse> HandleAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default);
}