namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Contracts.Abstractions;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class UsersEndpoints
{
    public static void MapUsersEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/users", async (
            HttpRequest httpRequest, BankUserRepository users, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankManage", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            return Results.Ok(await users.ListAsync(cancellationToken));
        });

        app.MapGet("/api/v1/users/{id:guid}", async (
            Guid id, HttpRequest httpRequest, BankUserRepository users, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankManage", "read", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            var user = await users.GetAsync(id, cancellationToken);
            return user is null ? Results.NotFound() : Results.Ok(user);
        });

        app.MapPost("/api/v1/users", async (
            HttpRequest httpRequest, CreateBankUserRequest request, BankUserRepository users, BankTokenStore tokens,
            IAuthorizationService authorization, CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(httpRequest, tokens, authorization, "BankManage", "write", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            try
            {
                BankUserResponse user = await users.CreateAsync(request, cancellationToken);
                return Results.Created($"/api/v1/users/{user.Id:D}", user);
            }
            catch (ArgumentException exception)
            {
                return Results.BadRequest(new { error = exception.Message });
            }
            catch (InvalidOperationException exception)
            {
                return Results.Conflict(new { error = exception.Message });
            }
        });
    }
}
