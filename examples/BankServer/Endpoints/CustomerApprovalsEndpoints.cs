namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class CustomerApprovalsEndpoints
{
    public static void MapCustomerApprovalsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/customer-approvals", async (
            HttpRequest httpRequest, CustomerApprovalRepository approvals, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankRead", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            Guid? requestedBy = authorized.Principal!.IsInRole("Manager") ? null : Guid.Parse(authorized.Principal.IdentityId!);
            return Results.Ok(await approvals.ListAsync(requestedBy, cancellationToken));
        });

        app.MapGet("/api/v1/customer-approvals/{id:guid}", async (
            Guid id, HttpRequest httpRequest, CustomerApprovalRepository approvals, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankRead", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            var approval = await approvals.GetAsync(id, cancellationToken);
            if (approval is null) return Results.NotFound();
            if (!authorized.Principal!.IsInRole("Manager") &&
                approval.RequestedBy != Guid.Parse(authorized.Principal.IdentityId!)) return Results.StatusCode(403);
            return Results.Ok(approval);
        });

        app.MapPost("/api/v1/customer-approvals/{id:guid}/approve", async (
            Guid id, HttpRequest httpRequest, CustomerApprovalRepository approvals, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
            await ResolveCustomerApprovalAsync(id, true, httpRequest, approvals, tokens, authorization, cancellationToken));

        app.MapPost("/api/v1/customer-approvals/{id:guid}/reject", async (
            Guid id, HttpRequest httpRequest, CustomerApprovalRepository approvals, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
            await ResolveCustomerApprovalAsync(id, false, httpRequest, approvals, tokens, authorization, cancellationToken));
    }

    private static async Task<IResult> ResolveCustomerApprovalAsync(
        Guid id, bool approve, HttpRequest request, CustomerApprovalRepository approvals,
        BankTokenStore tokens, IAuthorizationService authorization, CancellationToken cancellationToken)
    {
        var authorized = await AuthorizeAsync(request, tokens, authorization, "BankManage", "approve", cancellationToken);
        if (authorized.Error is not null) return authorized.Error;
        try
        {
            return Results.Ok(await approvals.ResolveAsync(id, Guid.Parse(authorized.Principal!.IdentityId!), approve, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(new { error = exception.Message });
        }
        catch (Npgsql.PostgresException exception) when (exception.SqlState is "23505" or "23503")
        {
            return Results.Conflict(new { error = "The change conflicts with existing customer data." });
        }
    }
}
