namespace CoreX.BankServer;

using System.Text;
using System.Text.Json;
using CoreX.Networking.Contracts.Abstractions;
using CoreX.Networking.Contracts.Requests;
using CoreX.Networking.Contracts.Responses;

public sealed class BankNetworkHandler : INetworkHandler
{
    private readonly BankRepository _repository;
    private readonly BankTokenStore _tokens;

    public BankNetworkHandler(BankRepository repository, BankTokenStore tokens)
    {
        _repository = repository;
        _tokens = tokens;
    }

    public async Task<NetworkResponse> HandleAsync(
        NetworkRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Path.Contains("/health", StringComparison.OrdinalIgnoreCase))
            return JsonResponse(200, "ok", new { status = "healthy" });

        if (!request.Headers.TryGetValue("X-Bank-Token", out var token) ||
            !_tokens.TryGet(token, out var principal) || principal is null)
        {
            return JsonResponse(401, "Unauthorized", new { error = "unauthorized" });
        }

        if (!principal.HasPermission("bank.read"))
            return JsonResponse(403, "Forbidden", new { error = "forbidden" });

        try
        {
            if (request.Path.Contains("/customers", StringComparison.OrdinalIgnoreCase))
            {
                var customers = await _repository.ListCustomersAsync(cancellationToken).ConfigureAwait(false);
                return JsonResponse(200, "ok", customers);
            }

            if (request.Path.Contains("/accounts", StringComparison.OrdinalIgnoreCase))
            {
                var accounts = await _repository.ListAccountsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                return JsonResponse(200, "ok", accounts);
            }

            return JsonResponse(404, "Not found", new { error = "unknown_network_route" });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return JsonResponse(400, "Bad request", new { error = exception.Message });
        }
    }

    private static NetworkResponse JsonResponse(int statusCode, string message, object payload) =>
        new()
        {
            StatusCode = statusCode,
            Message = message,
            Headers = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/json"
            },
            Payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload))
        };
}
