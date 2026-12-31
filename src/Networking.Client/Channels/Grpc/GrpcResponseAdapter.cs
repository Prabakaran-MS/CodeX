namespace CoreX.Networking.Channels.Grpc;

using System;
using System.Collections.Generic;
using global::Grpc.Core;
using CoreX.Networking.Contracts.Responses;

public sealed class GrpcResponseAdapter
{
    public NetworkResponse Adapt(
        byte[] response,
        Status status,
        Metadata trailers)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(trailers);

        var headers = new Dictionary<string, string>();

        foreach (var entry in trailers)
        {
            if (entry.IsBinary)
                continue;

            headers[entry.Key] = entry.Value;
        }

        return new NetworkResponse
        {
            StatusCode = (int)status.StatusCode,
            Message = status.Detail,
            Headers = headers,
            Payload = response
        };
    }
}