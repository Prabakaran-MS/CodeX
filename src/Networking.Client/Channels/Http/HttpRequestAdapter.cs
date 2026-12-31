namespace CoreX.Networking.Channels.Http;

using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using CoreX.Networking.Contracts.Requests;

public sealed class HttpRequestAdapter
{
    public HttpRequestMessage Adapt(NetworkRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var message = new HttpRequestMessage(
            new HttpMethod(request.Method),
            request.Path);

        if (request.Payload is not null)
        {
            message.Content = request.Payload switch
            {
                HttpContent content => content,
                byte[] bytes => new ByteArrayContent(bytes),
                string value => new StringContent(
                    value,
                    Encoding.UTF8,
                    "application/json"),
                _ => new StringContent(
                    JsonSerializer.Serialize(request.Payload),
                    Encoding.UTF8,
                    "application/json")
            };
        }

        foreach (var header in request.Headers)
        {
            if (!message.Headers.TryAddWithoutValidation(
                header.Key,
                header.Value))
            {
                message.Content ??= new StringContent(string.Empty);

                message.Content.Headers.TryAddWithoutValidation(
                    header.Key,
                    header.Value);
            }
        }

        return message;
    }
}