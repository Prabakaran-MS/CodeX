namespace CoreX.BankClient.Tests;

using System.Text;
using System.Text.Json;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;
using Xunit;

public sealed class BankApiClientTests
{
    [Fact]
    public async Task LoginAndRequestsKeepTokensPerCall()
    {
        var channel = new FakeChannel(request => request.Path == "/api/v1/auth/login"
            ? Json(200, "{\"token\":\"session-one\",\"user\":\"admin\",\"roles\":[\"Manager\"]}")
            : Json(200, "[]"));
        var client = new BankApiClient(channel);

        string token = await client.LoginAsync("admin", "example");
        await client.ListCustomersAsync(token);
        await client.ListCustomersAsync("session-two");

        Assert.False(channel.Requests[0].Headers.ContainsKey("X-Bank-Token"));
        Assert.Equal("session-one", channel.Requests[1].Headers["X-Bank-Token"]);
        Assert.Equal("session-two", channel.Requests[2].Headers["X-Bank-Token"]);
    }

    [Fact]
    public async Task EmployeeCustomerChangesReturnApprovalInsteadOfCustomer()
    {
        var channel = new FakeChannel(_ => Json(202,
            "{\"id\":\"00000000-0000-0000-0000-000000000001\",\"operation\":\"CREATE\",\"customerId\":null,\"fullName\":\"Test\",\"email\":\"test@example.invalid\",\"requestedBy\":\"00000000-0000-0000-0000-000000000002\",\"status\":\"PENDING\",\"createdAt\":\"2026-01-01T00:00:00Z\"}"));
        var client = new BankApiClient(channel);

        CustomerChange result = await client.CreateCustomerAsync("token", "Test", "test@example.invalid");

        Assert.Null(result.Customer);
        Assert.Equal("PENDING", result.Approval!.Status);
    }

    [Fact]
    public async Task AccountOperationsUseExpectedPathsAndPayload()
    {
        var channel = new FakeChannel(request => request.Method == "POST" && request.Path.EndsWith("/credit")
            ? Json(200, "{\"accountNumber\":\"IN123\",\"balance\":10.25}")
            : request.Method == "POST"
                ? Json(200, "{\"accountNumber\":\"IN123\",\"customerId\":\"00000000-0000-0000-0000-000000000001\",\"balance\":0,\"status\":\"ACTIVE\",\"openedAt\":\"2026-01-01T00:00:00Z\"}")
                : Json(200, "[]"));
        var client = new BankApiClient(channel);
        var customerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

        Account account = await client.OpenAccountAsync("token", customerId);
        BalanceResponse balance = await client.CreditAsync("token", account.AccountNumber, 10.25m, "deposit");
        await client.ListAccountsAsync("token", customerId);
        await client.PassbookAsync("token", account.AccountNumber);

        Assert.Equal(10.25m, balance.Balance);
        Assert.Equal("/api/v1/accounts/IN123/credit", channel.Requests[1].Path);
        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(channel.Requests[1].Payload));
        Assert.Equal(10.25m, payload.RootElement.GetProperty("amount").GetDecimal());
        Assert.Equal($"/api/v1/accounts?customerId={customerId:D}", channel.Requests[2].Path);
        Assert.Equal("/api/v1/accounts/IN123/passbook", channel.Requests[3].Path);
    }

    [Fact]
    public async Task ServerErrorIsSurfacedWithStatusAndMessage()
    {
        var client = new BankApiClient(new FakeChannel(_ => Json(400, "{\"error\":\"Insufficient funds.\"}")));
        var error = await Assert.ThrowsAsync<BankApiException>(() => client.DebitAsync("token", "IN123", 10m, "test"));
        Assert.Equal(400, error.StatusCode);
        Assert.Equal("Insufficient funds.", error.Message);
    }

    [Fact]
    public async Task InvalidResponseAndInvalidCommandAreRejected()
    {
        var client = new BankApiClient(new FakeChannel(_ => Json(200, "not json")));
        await Assert.ThrowsAsync<InvalidDataException>(() => client.ListCustomersAsync("token"));
        Assert.ThrowsAny<JsonException>(() => { _ = client.CommandAsync("token", "customers", "list", "{"); });
        Assert.Throws<ArgumentException>(() => { _ = client.NetworkReadAsync("token", "other"); });
    }

    private static NetworkResponse Json(int status, string body) =>
        new() { StatusCode = status, Payload = Encoding.UTF8.GetBytes(body) };

    private sealed class FakeChannel : INetworkChannel
    {
        private readonly Func<NetworkRequest, NetworkResponse> _response;
        public FakeChannel(Func<NetworkRequest, NetworkResponse> response) => _response = response;
        public List<NetworkRequest> Requests { get; } = new();
        public bool IsConnected => true;
        public Task ConnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DisconnectAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<NetworkResponse> SendAsync(NetworkRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(_response(request));
        }
    }
}
