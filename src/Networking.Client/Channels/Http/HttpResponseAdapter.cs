namespace CoreX.Networking.Channels.Http;

using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Networking.Contracts.Responses;

public sealed class HttpResponseAdapter
{
    public async Task<NetworkResponse> AdaptAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(response);

        var headers = new Dictionary<string, string>();

        foreach (var header in response.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }

        if (response.Content is not null)
        {
            foreach (var header in response.Content.Headers)
            {
                headers[header.Key] = string.Join(",", header.Value);
            }
        }

        byte[]? payload = response.Content is null
            ? null
            : await response.Content.ReadAsByteArrayAsync(
                cancellationToken);

        return new NetworkResponse
        {
            StatusCode = (int)response.StatusCode,
            Message = response.ReasonPhrase,
            Headers = headers,
            Payload = payload
        };
    }
}