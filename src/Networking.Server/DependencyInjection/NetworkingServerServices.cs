namespace CoreX.Networking.Server;

using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Server.Grpc;
using global::Grpc.AspNetCore.Server.Model;
using Microsoft.Extensions.DependencyInjection;

internal static class NetworkingServerServices
{
    public static IServiceCollection AddNetworkingServer<THandler>(
        IServiceCollection services,
        Action<NetworkingServerOptions> configure)
        where THandler : class, INetworkHandler
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        services.AddScoped<INetworkHandler, THandler>();
        services.AddGrpc();
        services.AddSingleton<IServiceMethodProvider<NetworkingGrpcService>, NetworkingGrpcMethodProvider>();
        return services;
    }
}
