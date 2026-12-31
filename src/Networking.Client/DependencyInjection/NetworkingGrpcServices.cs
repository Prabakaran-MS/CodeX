namespace CoreX.Networking.DependencyInjection;

using CoreX.Networking.Channels.Grpc;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using GrpcNetworkChannel = CoreX.Networking.Channels.Grpc.GrpcChannel;

internal static class NetworkingGrpcServices
{
    public static IServiceCollection AddNetworkingGrpcClient(
        IServiceCollection services,
        Action<GrpcOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddNetworking();
        services.Configure(configure);
        services.AddTransient(sp => sp.GetRequiredService<IOptions<GrpcOptions>>().Value);
        services.AddTransient<GrpcServiceMapper>();
        services.AddTransient<GrpcRequestAdapter>();
        services.AddTransient<GrpcResponseAdapter>();
        services.AddTransient<INetworkChannel, GrpcNetworkChannel>();
        return services;
    }
}
