namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class TransfersEndpoints
{
    public static void MapTransfersEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/transfers", async (
            HttpRequest httpRequest, CreateTransferRequest request, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            try
            {
                var transfer = await transfers.CreateAsync(customer.Id!.Value, request, cancellationToken);
                string location = $"/api/v1/transfers/{transfer.Id:D}";
                return transfer.Status switch
                {
                    "PENDING" => Results.Accepted(location, transfer),
                    "REJECTED" => Results.Ok(transfer),
                    _ => Results.Created(location, transfer)
                };
            }
            catch (ArgumentException exception) { return Results.BadRequest(new { error = exception.Message }); }
            catch (InvalidOperationException exception) { return Results.Conflict(new { error = exception.Message }); }
        });

        app.MapGet("/api/v1/transfers", async (
            HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankAuthenticated", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            Guid? id = authorized.Principal!.IsInRole("Customer") ? CustomerId(authorized.Principal) : null;
            if (authorized.Principal.IsInRole("Customer") ? id is null : !authorized.Principal.HasPermission("bank.read"))
                return Results.StatusCode(403);
            return Results.Ok(await transfers.ListAsync(id, cancellationToken));
        });

        app.MapGet("/api/v1/transfers/{id:guid}", async (
            Guid id, HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankAuthenticated", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            var transfer = await transfers.GetAsync(id, cancellationToken);
            if (transfer is null) return Results.NotFound();
            if (authorized.Principal!.IsInRole("Customer")
                ? CustomerId(authorized.Principal) != transfer.CustomerId
                : !authorized.Principal.HasPermission("bank.read"))
                return Results.StatusCode(403);
            return Results.Ok(transfer);
        });

        app.MapPost("/api/v1/transfers/{id:guid}/approve", async (
            Guid id, HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
            await ResolveTransferAsync(id, true, httpRequest, transfers, tokens, authorization, cancellationToken));

        app.MapPost("/api/v1/transfers/{id:guid}/reject", async (
            Guid id, HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
            await ResolveTransferAsync(id, false, httpRequest, transfers, tokens, authorization, cancellationToken));
    }

    private static async Task<IResult> ResolveTransferAsync(
        Guid id, bool approve, HttpRequest request, TransferRepository transfers,
        BankTokenStore tokens, IAuthorizationService authorization, CancellationToken cancellationToken)
    {
        var authorized = await AuthorizeAsync(request, tokens, authorization, "BankManage", "approve", cancellationToken);
        if (authorized.Error is not null) return authorized.Error;
        try
        {
            return Results.Ok(await transfers.ResolveAsync(id, Guid.Parse(authorized.Principal!.IdentityId!), approve, cancellationToken));
        }
        catch (InvalidOperationException exception) { return Results.Conflict(new { error = exception.Message }); }
    }
}
