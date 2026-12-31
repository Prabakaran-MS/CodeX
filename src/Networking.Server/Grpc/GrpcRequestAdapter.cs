namespace CoreX.Networking.Server.Grpc;

using CoreX.Networking.Contracts.Requests;
using global::Grpc.Core;

internal static class GrpcRequestAdapter
{
    public static NetworkRequest Adapt(byte[] payload, ServerCallContext context)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in context.RequestHeaders)
        {
            if (!header.IsBinary)
                headers[header.Key] = header.Value;
        }

        return new NetworkRequest
        {
            Method = "Unary",
            Path = context.Method,
            Headers = headers,
            Payload = payload
        };
    }
}
