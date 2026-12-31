namespace CoreX.Networking.Server;

using CoreX.Networking.Server.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

internal static class NetworkingEndpoints
{
    public static IEndpointConventionBuilder MapNetworkingHttp(
        IEndpointRouteBuilder endpoints,
        string pattern)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        return endpoints.Map(pattern, NetworkingHttpEndpoint.HandleAsync);
    }

    public static IEndpointConventionBuilder MapNetworkingGrpc(
        IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        return endpoints.MapGrpcService<NetworkingGrpcService>();
    }
}
