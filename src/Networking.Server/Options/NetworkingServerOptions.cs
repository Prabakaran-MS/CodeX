namespace CoreX.Networking.Server;

public sealed class NetworkingServerOptions
{
    public IList<string> GrpcMethods { get; } = new List<string>();
}
