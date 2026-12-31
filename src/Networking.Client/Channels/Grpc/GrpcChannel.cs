namespace CoreX.Networking.Channels.Grpc;

using global::Grpc.Core;
using global::Grpc.Net.Client;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;
using CoreX.Networking.Options;

public sealed class GrpcChannel : INetworkChannel, IDisposable
{
    private readonly GrpcOptions _options;
    private readonly GrpcServiceMapper _serviceMapper;
    private readonly GrpcRequestAdapter _requestAdapter;
    private readonly GrpcResponseAdapter _responseAdapter;

    private global::Grpc.Net.Client.GrpcChannel? _channel;
    private bool _disposed;

    public GrpcChannel(
        GrpcOptions options,
        GrpcServiceMapper serviceMapper,
        GrpcRequestAdapter requestAdapter,
        GrpcResponseAdapter responseAdapter)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(serviceMapper);
        ArgumentNullException.ThrowIfNull(requestAdapter);
        ArgumentNullException.ThrowIfNull(responseAdapter);

        _options = options;
        _serviceMapper = serviceMapper;
        _requestAdapter = requestAdapter;
        _responseAdapter = responseAdapter;
    }

    public bool IsConnected => _channel is not null;

    public Task ConnectAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        if (_channel is not null)
            return Task.CompletedTask;

        if (_options.Address is null)
        {
            throw new InvalidOperationException(
                "gRPC server address is not configured.");
        }

        _channel = global::Grpc.Net.Client.GrpcChannel.ForAddress(
            _options.Address,
            new GrpcChannelOptions
            {
                MaxReceiveMessageSize = _options.MaxReceiveMessageSize,
                MaxSendMessageSize = _options.MaxSendMessageSize
            });

        return Task.CompletedTask;
    }

    public async Task<NetworkResponse> SendAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_channel is null)
        {
            throw new InvalidOperationException(
                "gRPC channel is not connected. Call ConnectAsync first.");
        }

        Method<byte[], byte[]> method =
            _serviceMapper.Map(request.Path);

        byte[] payload = _requestAdapter.Adapt(request);
        var headers = new Metadata();
        foreach (var header in request.Headers)
            headers.Add(header.Key, header.Value);

        CallInvoker invoker = _channel.CreateCallInvoker();

        using AsyncUnaryCall<byte[]> call = invoker.AsyncUnaryCall(
            method,
            host: null,
            options: new CallOptions(
                headers: headers,
                cancellationToken: cancellationToken),
            request: payload);

        byte[] response = await call.ResponseAsync;

        return _responseAdapter.Adapt(
            response,
            call.GetStatus(),
            call.GetTrailers());
    }

    public Task DisconnectAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_channel is not null)
        {
            _channel.Dispose();
            _channel = null;
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _channel?.Dispose();
        _channel = null;
        _disposed = true;
    }
}