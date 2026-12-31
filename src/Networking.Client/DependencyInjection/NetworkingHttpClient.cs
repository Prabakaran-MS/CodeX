namespace CoreX.Networking.DependencyInjection;

using System.Net.Http;

internal sealed class NetworkingHttpClient : IDisposable
{
    public NetworkingHttpClient(HttpClient client)
    {
        Client = client;
    }

    public HttpClient Client { get; }

    public void Dispose() => Client.Dispose();
}
