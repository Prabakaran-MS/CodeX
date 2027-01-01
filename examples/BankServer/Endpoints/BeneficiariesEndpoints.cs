namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class BeneficiariesEndpoints
{
    public static void MapBeneficiariesEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/beneficiaries", async (
            HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            return Results.Ok(await transfers.ListBeneficiariesAsync(customer.Id!.Value, cancellationToken));
        });

        app.MapGet("/api/v1/beneficiaries/{id:guid}", async (
            Guid id, HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            var beneficiary = await transfers.GetBeneficiaryAsync(customer.Id!.Value, id, cancellationToken);
            return beneficiary is null ? Results.NotFound() : Results.Ok(beneficiary);
        });

        app.MapPost("/api/v1/beneficiaries", async (
            HttpRequest httpRequest, CreateBeneficiaryRequest request, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            try
            {
                var beneficiary = await transfers.AddBeneficiaryAsync(customer.Id!.Value, request, cancellationToken);
                return Results.Created($"/api/v1/beneficiaries/{beneficiary.Id:D}", beneficiary);
            }
            catch (ArgumentException exception) { return Results.BadRequest(new { error = exception.Message }); }
            catch (InvalidOperationException exception) { return Results.Conflict(new { error = exception.Message }); }
        });

        app.MapPut("/api/v1/beneficiaries/{id:guid}", async (
            Guid id, HttpRequest httpRequest, UpdateBeneficiaryRequest request, TransferRepository transfers,
            BankTokenStore tokens, IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            try { return Results.Ok(await transfers.UpdateBeneficiaryAsync(customer.Id!.Value, id, request.Nickname, cancellationToken)); }
            catch (ArgumentException exception) { return Results.BadRequest(new { error = exception.Message }); }
            catch (InvalidOperationException exception) { return Results.NotFound(new { error = exception.Message }); }
        });

        app.MapDelete("/api/v1/beneficiaries/{id:guid}", async (
            Guid id, HttpRequest httpRequest, TransferRepository transfers, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var customer = await AuthorizeCustomerAsync(httpRequest, tokens, authorization, cancellationToken);
            if (customer.Error is not null) return customer.Error;
            try
            {
                await transfers.DeleteBeneficiaryAsync(customer.Id!.Value, id, cancellationToken);
                return Results.NoContent();
            }
            catch (InvalidOperationException exception) { return Results.NotFound(new { error = exception.Message }); }
        });
    }
}
