namespace CoreX.Networking.Server.Grpc;

using CoreX.Networking.Contracts.Responses;
using CoreX.Networking.Server.Serialization;
using global::Grpc.Core;

internal static class GrpcResponseAdapter
{
    public static byte[] Adapt(NetworkResponse response, ServerCallContext context)
    {
        if (!Enum.IsDefined(typeof(StatusCode), response.StatusCode))
            throw new InvalidOperationException("The handler returned an invalid gRPC status code.");

        foreach (var header in response.Headers)
            context.ResponseTrailers.Add(header.Key, header.Value);

        context.Status = new Status((StatusCode)response.StatusCode, response.Message ?? string.Empty);
        return NetworkingPayload.Serialize(response.Payload);
    }
}
