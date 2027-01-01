namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class CustomersEndpoints
{
    public static void MapCustomersEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/customers", async (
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
                var ownCustomer = await repository.GetCustomerAsync(ownId.Value, cancellationToken);
                return Results.Ok(ownCustomer is null ? Array.Empty<CustomerResponse>() : new[] { ownCustomer });
            }
            if (!authorized.Principal.HasPermission("bank.read")) return Results.StatusCode(403);
            return Results.Ok(await repository.ListCustomersAsync(cancellationToken));
        });

        app.MapPost("/api/v1/customers", async (
            HttpRequest httpRequest,
            CreateCustomerRequest request,
            BankRepository repository,
            CustomerApprovalRepository approvals,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                if (authorized.Principal!.IsInRole("Employee"))
                {
                    var pending = await approvals.SubmitAsync("CREATE", null, request.FullName, request.Email,
                        Guid.Parse(authorized.Principal.IdentityId!), cancellationToken);
                    return Results.Accepted($"/api/v1/customer-approvals/{pending.Id:D}", pending);
                }
                CustomerResponse created = await repository.CreateCustomerAsync(request, cancellationToken);
                return Results.Created($"/api/v1/customers/{created.Id:D}", created);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapGet("/api/v1/customers/{id:guid}", async (
            Guid id,
            HttpRequest httpRequest,
            BankRepository repository,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankAuthenticated", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            if (authorized.Principal!.IsInRole("Customer")
                ? CustomerId(authorized.Principal) != id
                : !authorized.Principal.HasPermission("bank.read"))
                return Results.StatusCode(403);
            var customer = await repository.GetCustomerAsync(id, cancellationToken);
            return customer is null ? Results.NotFound(new { error = "customer_not_found" }) : Results.Ok(customer);
        });

        app.MapPut("/api/v1/customers/{id:guid}", async (
            Guid id,
            HttpRequest httpRequest,
            UpdateCustomerRequest request,
            BankRepository repository,
            CustomerApprovalRepository approvals,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankAuthenticated", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            if (authorized.Principal!.IsInRole("Customer")
                ? CustomerId(authorized.Principal) != id
                : !authorized.Principal.HasPermission("bank.write"))
                return Results.StatusCode(403);
            try
            {
                if (authorized.Principal.IsInRole("Employee"))
                {
                    var pending = await approvals.SubmitAsync("UPDATE", id, request.FullName, request.Email,
                        Guid.Parse(authorized.Principal.IdentityId!), cancellationToken);
                    return Results.Accepted($"/api/v1/customer-approvals/{pending.Id:D}", pending);
                }
                return Results.Ok(await repository.UpdateCustomerAsync(id, request, cancellationToken));
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
        });

        app.MapDelete("/api/v1/customers/{id:guid}", async (
            Guid id,
            HttpRequest httpRequest,
            BankRepository repository,
            CustomerApprovalRepository approvals,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankWrite", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                if (authorized.Principal!.IsInRole("Employee"))
                {
                    var pending = await approvals.SubmitAsync("DELETE", id, null, null,
                        Guid.Parse(authorized.Principal.IdentityId!), cancellationToken);
                    return Results.Accepted($"/api/v1/customer-approvals/{pending.Id:D}", pending);
                }
                await repository.DeleteCustomerAsync(id, cancellationToken);
                return Results.NoContent();
            }
            catch (InvalidOperationException exception)
            {
                return Results.Conflict(new { error = exception.Message });
            }
        });
    }
}
