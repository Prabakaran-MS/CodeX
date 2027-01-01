namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class AccountsEndpoints
{
    public static void MapAccountsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/accounts", async (
            HttpRequest httpRequest,
            Guid? customerId,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankAuthenticated", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            if (authorized.Principal!.IsInRole("Customer"))
            {
                Guid? ownId = CustomerId(authorized.Principal);
                if (ownId is null || (customerId is not null && customerId != ownId)) return Results.StatusCode(403);
                customerId = ownId;
            }
            else if (!authorized.Principal.HasPermission("bank.read")) return Results.StatusCode(403);
            return Results.Ok(await repository.ListAccountsAsync(customerId, cancellationToken));
        });

        app.MapPost("/api/v1/accounts", async (
            HttpRequest httpRequest,
            OpenAccountRequest request,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                return Results.Created("/api/v1/accounts", await repository.OpenAccountAsync(request.CustomerId, cancellationToken));
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapPost("/api/v1/accounts/{accountNumber}/close", async (
            string accountNumber,
            HttpRequest httpRequest,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                await repository.CloseAccountAsync(accountNumber, cancellationToken);
                return Results.Ok(new { accountNumber, status = "CLOSED" });
            }
            catch (InvalidOperationException exception)
            {
                return Results.Conflict(new { error = exception.Message });
            }
        });

        app.MapPost("/api/v1/accounts/{accountNumber}/credit", async (
            string accountNumber,
            HttpRequest httpRequest,
            TransactionRequest request,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                decimal balance = await repository.CreditAsync(accountNumber, request, cancellationToken);
                return Results.Ok(new { accountNumber, balance });
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapPost("/api/v1/accounts/{accountNumber}/debit", async (
            string accountNumber,
            HttpRequest httpRequest,
            TransactionRequest request,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                decimal balance = await repository.DebitAsync(accountNumber, request, cancellationToken);
                return Results.Ok(new { accountNumber, balance });
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapGet("/api/v1/accounts/{accountNumber}/passbook", async (
            string accountNumber,
            HttpRequest httpRequest,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankAuthenticated", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            if (authorized.Principal!.IsInRole("Customer"))
            {
                Guid? ownId = CustomerId(authorized.Principal);
                if (ownId is null) return Results.StatusCode(403);
                var accounts = await repository.ListAccountsAsync(ownId, cancellationToken);
                if (!accounts.Any(account => string.Equals(account.AccountNumber, accountNumber, StringComparison.Ordinal)))
                    return Results.StatusCode(403);
            }
            else if (!authorized.Principal.HasPermission("bank.read")) return Results.StatusCode(403);
            return Results.Ok(await repository.GetPassbookAsync(accountNumber, cancellationToken));
        });
    }
}
