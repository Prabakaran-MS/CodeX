namespace CoreX.Networking.Server;

using CoreX.Networking.Contracts.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

public static class NetworkingServerExtensions
{
    public static IServiceCollection AddNetworkingServer<THandler>(
        this IServiceCollection services,
        Action<NetworkingServerOptions> configure)
        where THandler : class, INetworkHandler =>
        NetworkingServerServices.AddNetworkingServer<THandler>(services, configure);

    public static IEndpointConventionBuilder MapNetworkingHttp(
        this IEndpointRouteBuilder endpoints,
        string pattern) =>
        NetworkingEndpoints.MapNetworkingHttp(endpoints, pattern);

    public static IEndpointConventionBuilder MapNetworkingGrpc(
        this IEndpointRouteBuilder endpoints) =>
        NetworkingEndpoints.MapNetworkingGrpc(endpoints);
}
