namespace CoreX.Networking.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;

/// <summary>
/// Defines a protocol-independent network communication channel.
/// </summary>
public interface INetworkChannel
{
    /// <summary>
    /// Gets whether the network channel is currently connected.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Establishes a connection to the remote endpoint.
    /// </summary>
    Task ConnectAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a network request and returns the corresponding response.
    /// </summary>
    Task<NetworkResponse> SendAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Closes the network connection.
    /// </summary>
    Task DisconnectAsync(
        CancellationToken cancellationToken = default);
}