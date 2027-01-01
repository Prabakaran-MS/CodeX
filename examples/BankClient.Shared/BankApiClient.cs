namespace CoreX.BankClient;

using System.Text.Json;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;

public sealed record Customer(Guid Id, string FullName, string Email, DateTimeOffset CreatedAt);
public sealed record Account(string AccountNumber, Guid CustomerId, decimal Balance, string Status, DateTimeOffset OpenedAt);
public sealed record PassbookEntry(long EntryId, string TransactionType, decimal Amount, decimal BalanceAfter, string Description, DateTimeOffset CreatedAt);
public sealed record LoginResponse(string Token, string User, string[] Roles);
public sealed record BalanceResponse(string AccountNumber, decimal Balance);
public sealed record BankUser(Guid Id, string Username, string Role, Guid? CustomerId, bool Enabled);
public sealed record CustomerApproval(Guid Id, string Operation, Guid? CustomerId, string? FullName,
    string? Email, Guid RequestedBy, string Status, DateTimeOffset CreatedAt);
public sealed record CustomerChange(Customer? Customer, CustomerApproval? Approval);
public sealed record Beneficiary(Guid Id, string AccountNumber, string Nickname, DateTimeOffset CreatedAt);
public sealed record Transfer(Guid Id, Guid CustomerId, string SourceAccount, string DestinationAccount,
    decimal Amount, string Description, string Status, DateTimeOffset CreatedAt);

public sealed class BankApiException : Exception
{
    public BankApiException(int statusCode, string message) : base(message) => StatusCode = statusCode;
    public int StatusCode { get; }
}

public sealed class BankApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly INetworkChannel _channel;

    public BankApiClient(INetworkChannel channel) => _channel = channel;

    public Task<JsonElement> HealthAsync(CancellationToken cancellationToken = default) =>
        SendAsync<JsonElement>("GET", "/health", null, null, cancellationToken);

    public async Task<LoginResponse> LoginDetailsAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<LoginResponse>("POST", "/api/v1/auth/login",
            new { username, password }, null, cancellationToken);
        if (string.IsNullOrWhiteSpace(result.Token))
            throw new InvalidDataException("BankServer returned a login response without a token.");
        if (result.Roles is null || result.Roles.Length == 0)
            throw new InvalidDataException("BankServer returned a login response without a role.");
        return result;
    }

    public async Task<string> LoginAsync(string username, string password, CancellationToken cancellationToken = default) =>
        (await LoginDetailsAsync(username, password, cancellationToken)).Token;

    public Task<Customer[]> ListCustomersAsync(string token, CancellationToken cancellationToken = default) =>
        SendAsync<Customer[]>("GET", "/api/v1/customers", null, token, cancellationToken);

    public Task<Customer> GetCustomerAsync(string token, Guid id, CancellationToken cancellationToken = default) =>
        SendAsync<Customer>("GET", $"/api/v1/customers/{id:D}", null, token, cancellationToken);

    public Task<CustomerChange> CreateCustomerAsync(string token, string fullName, string email, CancellationToken cancellationToken = default) =>
        CustomerChangeAsync("POST", "/api/v1/customers", new { fullName, email }, token, cancellationToken);

    public Task<CustomerChange> UpdateCustomerAsync(string token, Guid id, string fullName, string email, CancellationToken cancellationToken = default) =>
        CustomerChangeAsync("PUT", $"/api/v1/customers/{id:D}", new { fullName, email }, token, cancellationToken);

    public Task<CustomerChange> DeleteCustomerAsync(string token, Guid id, CancellationToken cancellationToken = default) =>
        CustomerChangeAsync("DELETE", $"/api/v1/customers/{id:D}", null, token, cancellationToken);

    public Task<BankUser[]> ListUsersAsync(string token, CancellationToken cancellationToken = default) =>
        SendAsync<BankUser[]>("GET", "/api/v1/users", null, token, cancellationToken);

    public Task<BankUser> CreateUserAsync(string token, string username, string password, string role, Guid? customerId, CancellationToken cancellationToken = default) =>
        SendAsync<BankUser>("POST", "/api/v1/users", new { username, password, role, customerId }, token, cancellationToken);

    public Task<CustomerApproval[]> ListCustomerApprovalsAsync(string token, CancellationToken cancellationToken = default) =>
        SendAsync<CustomerApproval[]>("GET", "/api/v1/customer-approvals", null, token, cancellationToken);

    public Task<CustomerApproval> ResolveCustomerApprovalAsync(string token, Guid id, bool approve, CancellationToken cancellationToken = default) =>
        SendAsync<CustomerApproval>("POST", $"/api/v1/customer-approvals/{id:D}/{(approve ? "approve" : "reject")}", null, token, cancellationToken);

    public Task<Beneficiary[]> ListBeneficiariesAsync(string token, CancellationToken cancellationToken = default) =>
        SendAsync<Beneficiary[]>("GET", "/api/v1/beneficiaries", null, token, cancellationToken);

    public Task<Beneficiary> AddBeneficiaryAsync(string token, string accountNumber, string nickname, CancellationToken cancellationToken = default) =>
        SendAsync<Beneficiary>("POST", "/api/v1/beneficiaries", new { accountNumber, nickname }, token, cancellationToken);

    public Task<Beneficiary> UpdateBeneficiaryAsync(string token, Guid id, string nickname, CancellationToken cancellationToken = default) =>
        SendAsync<Beneficiary>("PUT", $"/api/v1/beneficiaries/{id:D}", new { nickname }, token, cancellationToken);

    public async Task DeleteBeneficiaryAsync(string token, Guid id, CancellationToken cancellationToken = default) =>
        await SendAsync("DELETE", $"/api/v1/beneficiaries/{id:D}", null, token, cancellationToken);

    public Task<Transfer[]> ListTransfersAsync(string token, CancellationToken cancellationToken = default) =>
        SendAsync<Transfer[]>("GET", "/api/v1/transfers", null, token, cancellationToken);

    public Task<Transfer> CreateTransferAsync(string token, Guid requestId, string sourceAccount, string destinationAccount,
        decimal amount, string description, CancellationToken cancellationToken = default) =>
        SendAsync<Transfer>("POST", "/api/v1/transfers", new { requestId, sourceAccount, destinationAccount, amount, description }, token, cancellationToken);

    public Task<Transfer> ResolveTransferAsync(string token, Guid id, bool approve, CancellationToken cancellationToken = default) =>
        SendAsync<Transfer>("POST", $"/api/v1/transfers/{id:D}/{(approve ? "approve" : "reject")}", null, token, cancellationToken);

    public Task<Account> OpenAccountAsync(string token, Guid customerId, CancellationToken cancellationToken = default) =>
        SendAsync<Account>("POST", "/api/v1/accounts", new { customerId }, token, cancellationToken);

    public Task<Account[]> ListAccountsAsync(string token, Guid? customerId = null, CancellationToken cancellationToken = default) =>
        SendAsync<Account[]>("GET", customerId is null ? "/api/v1/accounts" : $"/api/v1/accounts?customerId={customerId:D}",
            null, token, cancellationToken);

    public async Task CloseAccountAsync(string token, string accountNumber, CancellationToken cancellationToken = default) =>
        await SendAsync("POST", AccountPath(accountNumber, "close"), null, token, cancellationToken);

    public Task<BalanceResponse> CreditAsync(string token, string accountNumber, decimal amount, string description, CancellationToken cancellationToken = default) =>
        SendAsync<BalanceResponse>("POST", AccountPath(accountNumber, "credit"), new { amount, description }, token, cancellationToken);

    public Task<BalanceResponse> DebitAsync(string token, string accountNumber, decimal amount, string description, CancellationToken cancellationToken = default) =>
        SendAsync<BalanceResponse>("POST", AccountPath(accountNumber, "debit"), new { amount, description }, token, cancellationToken);

    public Task<PassbookEntry[]> PassbookAsync(string token, string accountNumber, CancellationToken cancellationToken = default) =>
        SendAsync<PassbookEntry[]>("GET", AccountPath(accountNumber, "passbook"), null, token, cancellationToken);

    public Task<JsonElement> CommandAsync(string token, string command, string subcommand, string json,
        string? parameterName = null, string? parameterValue = null, CancellationToken cancellationToken = default)
    {
        using var document = JsonDocument.Parse(json);
        string path = $"/api/v1/commands/{Uri.EscapeDataString(command)}?subcommand={Uri.EscapeDataString(subcommand)}";
        if (!string.IsNullOrWhiteSpace(parameterName))
            path += $"&{Uri.EscapeDataString(parameterName)}={Uri.EscapeDataString(parameterValue ?? string.Empty)}";
        return SendAsync<JsonElement>("POST", path, document.RootElement.Clone(), token, cancellationToken);
    }

    public Task<JsonElement> NetworkReadAsync(string token, string resource, CancellationToken cancellationToken = default)
    {
        if (resource is not ("health" or "customers" or "accounts"))
            throw new ArgumentException("Networking resource must be health, customers, or accounts.", nameof(resource));
        return SendAsync<JsonElement>("GET", $"/network/bank/{resource}", null, token, cancellationToken);
    }

    private static string AccountPath(string accountNumber, string operation)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            throw new ArgumentException("An account number is required.", nameof(accountNumber));
        return $"/api/v1/accounts/{Uri.EscapeDataString(accountNumber.Trim())}/{operation}";
    }

    private async Task<T> SendAsync<T>(string method, string path, object? payload, string? token, CancellationToken cancellationToken)
    {
        NetworkResponse response = await SendAsync(method, path, payload, token, cancellationToken);
        return Deserialize<T>(response);
    }

    private async Task<CustomerChange> CustomerChangeAsync(string method, string path, object? payload, string token, CancellationToken cancellationToken)
    {
        NetworkResponse response = await SendAsync(method, path, payload, token, cancellationToken);
        if (response.StatusCode == 202)
            return new CustomerChange(null, Deserialize<CustomerApproval>(response));
        if (response.StatusCode == 204)
            return new CustomerChange(null, null);
        return new CustomerChange(Deserialize<Customer>(response), null);
    }

    private static T Deserialize<T>(NetworkResponse response)
    {
        if (response.Payload is not byte[] bytes || bytes.Length == 0)
            throw new InvalidDataException("BankServer returned an empty response.");
        try
        {
            return JsonSerializer.Deserialize<T>(bytes, JsonOptions)
                ?? throw new InvalidDataException("BankServer returned an empty JSON response.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("BankServer returned invalid JSON.", exception);
        }
    }

    private async Task<NetworkResponse> SendAsync(string method, string path, object? payload, string? token, CancellationToken cancellationToken)
    {
        var headers = new Dictionary<string, string>();
        if (token is not null)
            headers.Add("X-Bank-Token", token);
        var response = await _channel.SendAsync(new NetworkRequest
        {
            Method = method,
            Path = path,
            Payload = payload,
            Headers = headers
        }, cancellationToken);
        if (response.StatusCode is < 200 or >= 300)
        {
            string message = $"BankServer returned HTTP {response.StatusCode}.";
            if (response.Payload is byte[] bytes && bytes.Length > 0)
            {
                try
                {
                    using var document = JsonDocument.Parse(bytes);
                    if (document.RootElement.ValueKind == JsonValueKind.Object &&
                        document.RootElement.TryGetProperty("error", out var error) &&
                        error.ValueKind == JsonValueKind.String)
                        message = error.GetString() ?? message;
                }
                catch (JsonException)
                {
                    // The status code remains available when the error body is not JSON.
                }
            }
            throw new BankApiException(response.StatusCode, message);
        }
        return response;
    }
}
