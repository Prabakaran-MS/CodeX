namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Authentication;
using CoreX.Aegis.Contracts.Abstractions;

internal static class AuthenticationEndpoints
{
    public static void MapAuthenticationEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/auth/login", async (
            LoginRequest request,
            IAuthenticationService authenticationService,
            BankTokenStore tokens,
            CancellationToken cancellationToken) =>
        {
            AuthenticationResult result = await authenticationService.AuthenticateAsync(
                new BankLoginRequest(request.Username, request.Password), cancellationToken);
            if (!result.Succeeded || result.Principal is null)
                return Results.Json(new { error = "invalid_credentials" }, statusCode: 401);

            string token = tokens.Create(result.Principal);
            return Results.Ok(new { token, user = result.Principal.Name, roles = result.Principal.Roles });
        });
    }
}
