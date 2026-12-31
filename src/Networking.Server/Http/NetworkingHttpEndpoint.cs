namespace CoreX.Networking.Server.Http;

using CoreX.Networking.Contracts.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

internal static class NetworkingHttpEndpoint
{
    public static async Task HandleAsync(HttpContext context)
    {
        var request = await HttpRequestAdapter.AdaptAsync(context);
        var handler = context.RequestServices.GetRequiredService<INetworkHandler>();
        var response = await handler.HandleAsync(request, context.RequestAborted);
        await HttpResponseAdapter.WriteAsync(response, context);
    }
}
