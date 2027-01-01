namespace CoreX.BankServer.Endpoints;

using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;

internal static class BankEndpointAuthorization
{
    internal static async Task<(IResult? Error, UserPrincipal? Principal)> AuthorizeAsync(
        HttpRequest request,
        BankTokenStore tokens,
        IAuthorizationService authorization,
        string policy,
        string operation,
        CancellationToken cancellationToken)
    {
        if (!request.Headers.TryGetValue("X-Bank-Token", out var tokenValue) ||
            !tokens.TryGet(tokenValue.ToString(), out var principal) ||
            principal is null)
        {
            return (Results.Json(new { error = "unauthorized" }, statusCode: 401), null);
        }

        AuthorizationResult result = await authorization.AuthorizeAsync(
            principal,
            new AuthorizationRequest(policy, "bank", operation),
            cancellationToken);
        if (!result.Succeeded)
            return (Results.Json(new { error = "forbidden" }, statusCode: 403), principal);

        return (null, principal);
    }

    internal static Guid? CustomerId(UserPrincipal principal)
    {
        string? value = principal.Claims.FirstOrDefault(claim => claim.Type == "bank.customer_id")?.Value;
        return Guid.TryParse(value, out Guid result) ? result : null;
    }

    internal static async Task<(IResult? Error, Guid? Id)> AuthorizeCustomerAsync(
        HttpRequest request, BankTokenStore tokens, IAuthorizationService authorization, CancellationToken cancellationToken)
    {
        var authorized = await AuthorizeAsync(request, tokens, authorization, "BankAuthenticated", "customer", cancellationToken);
        if (authorized.Error is not null) return (authorized.Error, null);
        Guid? id = authorized.Principal!.IsInRole("Customer") ? CustomerId(authorized.Principal) : null;
        return id is null ? (Results.StatusCode(403), null) : (null, id);
    }
}
