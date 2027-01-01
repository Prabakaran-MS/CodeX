namespace CoreX.BankServer.Plugins;

using CoreX.Aegis.Identity;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

/// <summary>A trusted legacy bank command; use <see cref="IBankDeclarativeCommand"/> for new operations.</summary>
public interface IBankCommandPlugin
{
    /// <summary>Unique command name used in the command endpoint.</summary>
    string Command { get; }

    /// <summary>Permission required to invoke this plugin.</summary>
    string RequiredPermission { get; }

    /// <summary>Executes the plugin for the authenticated principal.</summary>
    Task<VectraResult> ExecuteAsync(VectraExecutionContext context, UserPrincipal principal, CancellationToken cancellationToken);
}
