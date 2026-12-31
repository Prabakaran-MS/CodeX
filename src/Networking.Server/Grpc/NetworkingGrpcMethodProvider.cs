namespace CoreX.Networking.Server.Grpc;

using global::Grpc.AspNetCore.Server.Model;
using Microsoft.Extensions.Options;

internal sealed class NetworkingGrpcMethodProvider : IServiceMethodProvider<NetworkingGrpcService>
{
    private readonly NetworkingServerOptions _options;

    public NetworkingGrpcMethodProvider(IOptions<NetworkingServerOptions> options)
    {
        _options = options.Value;
    }

    public void OnServiceMethodDiscovery(ServiceMethodProviderContext<NetworkingGrpcService> context)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (string methodPath in _options.GrpcMethods)
        {
            var method = GrpcMethodFactory.Create(methodPath);
            if (!paths.Add(method.FullName))
            {
                throw new ArgumentException(
                    $"Invalid or duplicate gRPC method path: {methodPath}.",
                    nameof(_options.GrpcMethods));
            }

            context.AddUnaryMethod(method, new List<object>(),
                (service, request, callContext) => service.HandleAsync(request, callContext));
        }
    }
}
