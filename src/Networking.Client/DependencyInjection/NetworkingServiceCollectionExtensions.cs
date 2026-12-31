namespace CoreX.Networking.DependencyInjection;

using System;
using Microsoft.Extensions.DependencyInjection;
using CoreX.Networking.Options;

public static class NetworkingServiceCollectionExtensions
{
    public static IServiceCollection AddNetworking(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<NetworkingOptions>();
        services.AddOptions<HttpOptions>();
        services.AddOptions<GrpcOptions>();

        return services;
    }

    public static IServiceCollection AddNetworkingHttpClient(
        this IServiceCollection services,
        Action<HttpOptions> configure) =>
        NetworkingHttpServices.AddNetworkingHttpClient(services, configure);

    public static IServiceCollection AddNetworkingGrpcClient(
        this IServiceCollection services,
        Action<GrpcOptions> configure) =>
        NetworkingGrpcServices.AddNetworkingGrpcClient(services, configure);
}