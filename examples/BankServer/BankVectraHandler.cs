namespace CoreX.BankServer;

using System.Text.Json;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Execution;

public sealed class BankVectraHandler : ICommandHandler
{
    private readonly BankRepository _repository;

    public BankVectraHandler(BankRepository repository)
    {
        _repository = repository;
    }

    public async Task<VectraResult> HandleAsync(
        ExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            object? data = context.Request.Command?.ToLowerInvariant() switch
            {
                "customers" => context.Request.Subcommands.FirstOrDefault()?.ToLowerInvariant() switch
                {
                    "list" => await _repository.ListCustomersAsync(cancellationToken).ConfigureAwait(false),
                    "create" => await _repository.CreateCustomerAsync(
                        Payload<CreateCustomerRequest>(context.Request.Payload), cancellationToken).ConfigureAwait(false),
                    "update" => await _repository.UpdateCustomerAsync(
                        Guid.Parse(Parameter(context, "id")),
                        Payload<UpdateCustomerRequest>(context.Request.Payload),
                        cancellationToken).ConfigureAwait(false),
                    "delete" => await DeleteCustomerAsync(context, cancellationToken).ConfigureAwait(false),
                    _ => null
                },
                "accounts" => context.Request.Subcommands.FirstOrDefault()?.ToLowerInvariant() switch
                {
                    "list" => await _repository.ListAccountsAsync(
                        context.Parameters.TryGetValue("customerId", out var customerId) && customerId is not null
                            ? Guid.Parse(customerId.ToString()!)
                            : null,
                        cancellationToken).ConfigureAwait(false),
                    "open" => await _repository.OpenAccountAsync(
                        Payload<OpenAccountRequest>(context.Request.Payload).CustomerId,
                        cancellationToken).ConfigureAwait(false),
                    "close" => await CloseAccountAsync(context, cancellationToken).ConfigureAwait(false),
                    _ => null
                },
                "ledger" => context.Request.Subcommands.FirstOrDefault()?.ToLowerInvariant() switch
                {
                    "credit" => await _repository.CreditAsync(
                        Parameter(context, "account"),
                        Payload<TransactionRequest>(context.Request.Payload),
                        cancellationToken).ConfigureAwait(false),
                    "debit" => await _repository.DebitAsync(
                        Parameter(context, "account"),
                        Payload<TransactionRequest>(context.Request.Payload),
                        cancellationToken).ConfigureAwait(false),
                    "passbook" => await _repository.GetPassbookAsync(
                        Parameter(context, "account"),
                        cancellationToken).ConfigureAwait(false),
                    _ => null
                },
                _ => null
            };

            return data is null
                ? new VectraResult { Success = false, Code = "unknown_command", Message = "Unknown bank command." }
                : new VectraResult
                {
                    Success = true,
                    Code = "ok",
                    Data = data,
                    CorrelationId = context.Request.Metadata.RequestId
                };
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return new VectraResult { Success = false, Code = "invalid_operation", Message = exception.Message };
        }
    }

    private async Task<object?> DeleteCustomerAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        await _repository.DeleteCustomerAsync(Guid.Parse(Parameter(context, "id")), cancellationToken).ConfigureAwait(false);
        return new { Deleted = true };
    }

    private async Task<object?> CloseAccountAsync(ExecutionContext context, CancellationToken cancellationToken)
    {
        await _repository.CloseAccountAsync(Parameter(context, "account"), cancellationToken).ConfigureAwait(false);
        return new { Closed = true };
    }

    private static T Payload<T>(object? payload)
    {
        if (payload is T value) return value;
        if (payload is JsonElement element)
            return element.Deserialize<T>() ?? throw new ArgumentException("A valid JSON payload is required.");
        if (payload is not null)
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(payload))
                ?? throw new ArgumentException("A valid JSON payload is required.");
        throw new ArgumentException("A JSON payload is required.");
    }

    private static string Parameter(ExecutionContext context, string name) =>
        context.Parameters.TryGetValue(name, out var value) && value is not null
            ? value.ToString()!
            : throw new ArgumentException($"Required parameter '{name}' was not provided.");
}
