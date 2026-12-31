namespace CoreX.Networking.Channels.Http;

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;
using CoreX.Networking.Options;

public sealed class HttpChannel : INetworkChannel
{
    private readonly HttpClient _client;
    private readonly HttpRequestAdapter _requestAdapter;
    private readonly HttpResponseAdapter _responseAdapter;
    private readonly HttpEndpointMapper _endpointMapper;

    private bool _isConnected = true;

    public HttpChannel(
        HttpClient client,
        HttpRequestAdapter requestAdapter,
        HttpResponseAdapter responseAdapter,
        HttpEndpointMapper endpointMapper)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(requestAdapter);
        ArgumentNullException.ThrowIfNull(responseAdapter);
        ArgumentNullException.ThrowIfNull(endpointMapper);

        _client = client;
        _requestAdapter = requestAdapter;
        _responseAdapter = responseAdapter;
        _endpointMapper = endpointMapper;
    }

    public bool IsConnected => _isConnected;

    public Task ConnectAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _isConnected = true;

        return Task.CompletedTask;
    }

    public async Task<NetworkResponse> SendAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_isConnected)
        {
            throw new InvalidOperationException(
                "HTTP channel is disconnected.");
        }

        using var message = _requestAdapter.Adapt(request);

        message.RequestUri = _endpointMapper.Map(request.Path);

        using HttpResponseMessage response = await _client.SendAsync(
            message,
            cancellationToken);

        return await _responseAdapter.AdaptAsync(
            response,
            cancellationToken);
    }

    public Task DisconnectAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _isConnected = false;

        return Task.CompletedTask;
    }
}