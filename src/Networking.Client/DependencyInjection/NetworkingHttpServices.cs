namespace CoreX.Networking.DependencyInjection;

using System.Net.Http;
using CoreX.Networking.Channels.Http;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

internal static class NetworkingHttpServices
{
    public static IServiceCollection AddNetworkingHttpClient(
        IServiceCollection services,
        Action<HttpOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddNetworking();
        services.Configure(configure);
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<HttpOptions>>().Value;
            return new NetworkingHttpClient(new HttpClient(new HttpClientHandler
            {
                MaxConnectionsPerServer = options.MaxConnectionsPerServer,
                AllowAutoRedirect = options.AllowAutoRedirect
            })
            {
                Timeout = options.Timeout
            });
        });
        services.AddTransient(sp => new HttpEndpointMapper(
            sp.GetRequiredService<IOptions<HttpOptions>>().Value));
        services.AddTransient<HttpRequestAdapter>();
        services.AddTransient<HttpResponseAdapter>();
        services.AddTransient<INetworkChannel>(sp => new HttpChannel(
            sp.GetRequiredService<NetworkingHttpClient>().Client,
            sp.GetRequiredService<HttpRequestAdapter>(),
            sp.GetRequiredService<HttpResponseAdapter>(),
            sp.GetRequiredService<HttpEndpointMapper>()));
        return services;
    }
}
