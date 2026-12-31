using System.Net;
using System.Text;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;
using CoreX.Networking.DependencyInjection;
using CoreX.Networking.Server;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class NetworkingIntegrationTests
{
    [Theory]
    [InlineData("invalid", false)]
    [InlineData("/sample.Echo/Send", true)]
    public async Task Grpc_registration_rejects_invalid_or_duplicate_methods(string path, bool duplicate)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddNetworkingServer<EchoHandler>(options =>
        {
            options.GrpcMethods.Add(path);
            if (duplicate)
                options.GrpcMethods.Add(path.Trim('/'));
        });

        await using var app = builder.Build();
        var error = Assert.Throws<ArgumentException>(() =>
            NetworkingServerExtensions.MapNetworkingGrpc(app));
        Assert.Equal("GrpcMethods", error.ParamName);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    public async Task Client_and_server_exchange_requests(bool grpc, bool fail, bool empty)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.ConfigureKestrel(options => options.Listen(
            IPAddress.Loopback, 0,
            listen => listen.Protocols = grpc ? HttpProtocols.Http2 : HttpProtocols.Http1));
        builder.Services.AddNetworkingServer<EchoHandler>(
            options => options.GrpcMethods.Add("/sample.Echo/Send"));

        await using var app = builder.Build();
        app.MapNetworkingHttp("/echo");
        app.MapNetworkingGrpc();
        await app.StartAsync();

        var address = new Uri(app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        var services = new ServiceCollection();
        using var existingHttpClient = new HttpClient();
        services.AddSingleton(existingHttpClient);
        if (grpc)
            services.AddNetworkingGrpcClient(options => options.Address = address);
        else
            services.AddNetworkingHttpClient(options => options.BaseAddress = address);

        using var provider = services.BuildServiceProvider();
        Assert.Same(existingHttpClient, provider.GetRequiredService<HttpClient>());
        var channel = provider.GetRequiredService<INetworkChannel>();
        await channel.ConnectAsync();
        var request = new NetworkRequest
        {
            Method = grpc ? "Unary" : "POST",
            Path = grpc ? "/sample.Echo/Send" : "/echo?value=1",
            Headers = new Dictionary<string, string>
            {
                ["x-test"] = fail ? "fail" : empty ? "empty" : "request-header"
            },
            Payload = empty ? null : Encoding.UTF8.GetBytes("request-body")
        };

        if (fail)
        {
            var error = await Assert.ThrowsAsync<RpcException>(() => channel.SendAsync(request));
            Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
            Assert.Equal("response-header", error.Trailers.GetValue("x-reply"));
        }
        else
        {
            var response = await channel.SendAsync(request);
            Assert.Equal(grpc ? 0 : empty ? 200 : 201, response.StatusCode);
            Assert.Equal("response-header", response.Headers["x-reply"]);
            Assert.Equal(
                empty
                    ? "{\"value\":\"empty\"}"
                    : $"{(grpc ? "Unary:/sample.Echo/Send" : "POST:/echo?value=1")}:request-header:request-body",
                Encoding.UTF8.GetString(Assert.IsType<byte[]>(response.Payload)));
        }
        await channel.DisconnectAsync();
        Assert.False(channel.IsConnected);
    }

    public sealed class EchoHandler : INetworkHandler
    {
        public Task<NetworkResponse> HandleAsync(NetworkRequest request, CancellationToken cancellationToken = default)
        {
            if (request.Headers["x-test"] == "empty")
            {
                Assert.Null(request.Payload);
                return Task.FromResult(new NetworkResponse
                {
                    StatusCode = 200,
                    Headers = new Dictionary<string, string> { ["x-reply"] = "response-header" },
                    Payload = new { value = "empty" }
                });
            }

            var payload = Encoding.UTF8.GetString(Assert.IsType<byte[]>(request.Payload));
            return Task.FromResult(new NetworkResponse
            {
                StatusCode = request.Headers["x-test"] == "fail"
                    ? (int)StatusCode.InvalidArgument
                    : request.Method == "Unary" ? 0 : 201,
                Headers = new Dictionary<string, string> { ["x-reply"] = "response-header" },
                Payload = $"{request.Method}:{request.Path}:{request.Headers["x-test"]}:{payload}"
            });
        }
    }
}
