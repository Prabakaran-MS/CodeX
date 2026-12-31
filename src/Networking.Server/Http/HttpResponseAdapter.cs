namespace CoreX.Networking.Server.Http;

using CoreX.Networking.Contracts.Responses;
using CoreX.Networking.Server.Serialization;
using Microsoft.AspNetCore.Http;

internal static class HttpResponseAdapter
{
    public static async Task WriteAsync(NetworkResponse response, HttpContext context)
    {
        context.Response.StatusCode = response.StatusCode;
        foreach (var header in response.Headers)
            context.Response.Headers[header.Key] = header.Value;

        if (response.Payload is not null)
        {
            byte[] payload = NetworkingPayload.Serialize(response.Payload);
            await context.Response.Body.WriteAsync(payload, context.RequestAborted);
        }
    }
}
