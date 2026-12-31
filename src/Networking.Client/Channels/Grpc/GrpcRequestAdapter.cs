namespace CoreX.Networking.Channels.Grpc;

using System;
using System.Text;
using System.Text.Json;
using CoreX.Networking.Contracts.Requests;

public sealed class GrpcRequestAdapter
{
    public byte[] Adapt(NetworkRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return request.Payload switch
        {
            null => Array.Empty<byte>(),
            byte[] bytes => bytes,
            string value => Encoding.UTF8.GetBytes(value),
            _ => JsonSerializer.SerializeToUtf8Bytes(request.Payload)
        };
    }
}