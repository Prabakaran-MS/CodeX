# CodeX
A modular and extensible .NET backend framework for dynamic plugins, request routing, and multi-transport communication.

## Networking

`Networking.Client` provides outbound HTTP and unary gRPC channels.
`Networking.Server` integrates inbound HTTP and unary gRPC with ASP.NET Core.
Both use the request, response and handler types in `Networking.Contracts`;
their existing `CoreX.Networking` namespaces remain unchanged.

Client channels are grouped by transport under `Channels`, with registration
under `DependencyInjection`. Server HTTP and gRPC code is grouped by
transport; endpoint mapping, service registration, options, and payload
serialization have separate folders. Protocol adapters translate messages,
while endpoints and services dispatch them to the application handler. Public
extension methods delegate to transport-specific registration and mapping code.

Register a handler and map endpoints in an ASP.NET Core application:

```csharp
using CoreX.Networking.Server;

builder.Services.AddNetworkingServer<MyHandler>(options =>
    options.GrpcMethods.Add("/sample.Echo/Send"));

var app = builder.Build();
app.MapNetworkingHttp("/api/{**path}");
app.MapNetworkingGrpc();
app.Run();
```

`MyHandler` implements `INetworkHandler` and is resolved per request. HTTP
handlers receive the method, full path including query string, headers, and
body bytes. Their response status is an HTTP status code. Unary gRPC handlers
receive `"Unary"` as the method, the registered gRPC path, string metadata,
and raw message bytes; response status codes use `Grpc.Core.StatusCode`, and
response headers are sent as trailers. Non-success gRPC statuses surface as
`RpcException` on the client. Payloads may be bytes, strings (UTF-8), or
objects serialized as JSON. gRPC messages are raw bytes, not automatically
encoded protobuf messages. Configure Kestrel for HTTP/2 for gRPC.

Register one outbound transport per service provider:

```csharp
using CoreX.Networking.DependencyInjection;

services.AddNetworkingHttpClient(options =>
    options.BaseAddress = new Uri("https://example.com"));
// Alternatively:
// services.AddNetworkingGrpcClient(options =>
//     options.Address = new Uri("https://example.com"));
```

Resolve `INetworkChannel`, call `ConnectAsync`, then `SendAsync`, and finally
`DisconnectAsync`. The service provider owns and disposes resolved channels
and its HTTP client. For gRPC, use a registered `/package.Service/Method`
path. Existing manually constructed channels continue to work.

The example starts a local server, sends a request using the client, and exits:

```powershell
dotnet run --project examples\NetworkingExample --framework net8.0 -- http
dotnet run --project examples\NetworkingExample --framework net8.0 -- grpc
```

Omit the final argument to use the provider in the example's configuration.
