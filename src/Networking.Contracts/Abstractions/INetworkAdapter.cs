namespace CoreX.Networking.Contracts.Abstractions;

using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;

/// <summary>
/// Converts between protocol-specific messages and
/// common networking models.
/// </summary>
public interface INetworkAdapter
{
    NetworkRequest AdaptRequest(object message);

    object AdaptResponse(NetworkResponse response);
}