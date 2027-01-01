namespace CoreX.BankServer.Endpoints;

using System.Text.Json;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;
using CoreX.BankServer.Plugins;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;
using static CoreX.BankServer.Endpoints.BankEndpointAuthorization;

internal static class CommandsEndpoints
{
    public static void MapCommandsEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/commands/{command}", async (
            string command,
            string? subcommand,
            HttpRequest httpRequest,
            JsonElement payload,
            BankVectraHandler handler,
            BankPluginRegistry plugins,
            BankTokenStore tokens,
            IAuthorizationService authorization,
            CancellationToken cancellationToken) =>
        {
            var authorized = await AuthorizeAsync(
                httpRequest, tokens, authorization, "BankAuthenticated", "execute", cancellationToken);
            if (authorized.Error is not null) return authorized.Error;
            UserPrincipal principal = authorized.Principal!;
            bool isDeclarative = plugins.TryGetOperation(command, subcommand, out DeclarativeBankCommand? operation);
            bool isPlugin = plugins.TryGetLegacy(command, out IBankCommandPlugin? plugin);
            if (!isDeclarative && !isPlugin && plugins.HasOwner(command))
                return Results.NotFound(new { error = "unknown_plugin_operation" });
            string requiredPermission = isDeclarative ? operation!.Handler.RequiredPermission
                : isPlugin ? plugin!.RequiredPermission : "bank.manage";
            if (!principal.HasPermission(requiredPermission))
                return Results.StatusCode(403);

            IReadOnlyDictionary<string, object?> parameters;
            if (isDeclarative)
            {
                var bound = operation!.Bind(httpRequest.Query, principal);
                if (bound.Error is not null) return Results.BadRequest(new { error = bound.Error });
                parameters = bound.Parameters!;
            }
            else
            {
                var legacyParameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in httpRequest.Query)
                    legacyParameters[pair.Key] = pair.Value.ToString();
                parameters = legacyParameters;
            }

            var request = new VectraRequest
            {
                Command = command,
                Subcommands = subcommand is null ? Array.Empty<string>() : new[] { subcommand },
                Payload = payload,
                RawText = command + (subcommand is null ? "" : " " + subcommand),
                Metadata = new RequestMetadata
                {
                    RequestId = Guid.NewGuid().ToString("N"),
                    Source = "BankServer.Rest"
                }
            };
            var context = new VectraExecutionContext(
                request,
                isDeclarative ? operation!.Descriptor : new CommandDescriptor { Signature = new CommandSignature() },
                parameters);
            VectraResult result = isDeclarative
                ? await operation!.Handler.HandleAsync(context, cancellationToken)
                : isPlugin
                    ? await plugin!.ExecuteAsync(context, principal, cancellationToken)
                    : await handler.HandleAsync(context, cancellationToken);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
    }
}
