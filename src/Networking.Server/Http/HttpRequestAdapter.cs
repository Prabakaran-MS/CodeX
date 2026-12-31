namespace CoreX.Networking.Server.Http;

using CoreX.Networking.Contracts.Requests;
using Microsoft.AspNetCore.Http;

internal static class HttpRequestAdapter
{
    public static async Task<NetworkRequest> AdaptAsync(HttpContext context)
    {
        using var body = new MemoryStream();
        await context.Request.Body.CopyToAsync(body, context.RequestAborted);

        return new NetworkRequest
        {
            Method = context.Request.Method,
            Path = context.Request.PathBase + context.Request.Path + context.Request.QueryString,
            Headers = context.Request.Headers.ToDictionary(
                header => header.Key, header => header.Value.ToString(),
                StringComparer.OrdinalIgnoreCase),
            Payload = body.Length == 0 ? null : body.ToArray()
        };
    }
}
