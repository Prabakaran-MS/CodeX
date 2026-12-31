namespace CoreX.Networking.Server;

using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Server.Grpc;
using global::Grpc.Core;

public sealed class NetworkingGrpcService
{
    private readonly INetworkHandler _handler;

    public NetworkingGrpcService(INetworkHandler handler)
    {
        _handler = handler;
    }

    public async Task<byte[]> HandleAsync(byte[] payload, ServerCallContext context)
    {
        var request = GrpcRequestAdapter.Adapt(payload, context);
        var response = await _handler.HandleAsync(request, context.CancellationToken);
        return GrpcResponseAdapter.Adapt(response, context);
    }
}
