namespace CoreX.Networking.Channels.Grpc;

using System;
using global::Grpc.Core;

public sealed class GrpcServiceMapper
{
    private static readonly Marshaller<byte[]> ByteArrayMarshaller =
        Marshallers.Create<byte[]>(
            value => value,
            value => value);

    public Method<byte[], byte[]> Map(string methodPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(methodPath);

        string path = methodPath.Trim('/');
        int separatorIndex = path.LastIndexOf('/');

        if (separatorIndex <= 0 || separatorIndex == path.Length - 1)
        {
            throw new ArgumentException(
                "gRPC method path must follow /package.Service/Method format.",
                nameof(methodPath));
        }

        string serviceName = path[..separatorIndex];
        string methodName = path[(separatorIndex + 1)..];

        return new Method<byte[], byte[]>(
            MethodType.Unary,
            serviceName,
            methodName,
            ByteArrayMarshaller,
            ByteArrayMarshaller);
    }
}