using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;
using Grpc.Core;
using System.Text.Json;

internal sealed class ExampleNetworkHandler : INetworkHandler
{
    public Task<NetworkResponse> HandleAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default)
    {
        bool grpc = request.Method == "Unary";
        string? greeting = null;
        if (grpc)
        {
            if (request.Payload is not byte[] payload)
                throw new InvalidOperationException("The gRPC request payload is missing.");

            using var json = JsonDocument.Parse(payload);
            string name = json.RootElement.GetProperty("name").GetString()
                ?? throw new InvalidOperationException("The gRPC request name is missing.");
            greeting = $"Hello, {name}!";
        }

        return Task.FromResult(new NetworkResponse
        {
            StatusCode = grpc ? (int)StatusCode.OK : 200,
            Payload = new
            {
                status = "healthy",
                service = "CoreX.Networking",
                transport = grpc ? "gRPC" : "HTTP",
                greeting
            }
        });
    }
}
