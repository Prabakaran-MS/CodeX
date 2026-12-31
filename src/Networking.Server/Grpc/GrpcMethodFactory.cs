namespace CoreX.Networking.Server.Grpc;

using global::Grpc.Core;

internal static class GrpcMethodFactory
{
    private static readonly Marshaller<byte[]> Marshaller =
        Marshallers.Create<byte[]>(value => value, value => value);

    public static Method<byte[], byte[]> Create(string methodPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(methodPath);
        string[] parts = methodPath.Trim('/').Split('/');
        if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) ||
            string.IsNullOrWhiteSpace(parts[1]))
        {
            throw new ArgumentException(
                $"Invalid or duplicate gRPC method path: {methodPath}.",
                nameof(NetworkingServerOptions.GrpcMethods));
        }

        return new Method<byte[], byte[]>(
            MethodType.Unary, parts[0], parts[1], Marshaller, Marshaller);
    }
}
