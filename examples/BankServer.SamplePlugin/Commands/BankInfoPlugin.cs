namespace CoreX.BankServer.SamplePlugin;

using CoreX.BankServer.Plugins;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

[CommandOwners("bank-info")]
[CommandDescriptor("show", "Bank information", "Show the loaded bank plugin.", CommandTypes.Leaf)]
public sealed class BankInfoPlugin : IBankDeclarativeCommand
{
    public string RequiredPermission => "bank.read";

    public Task<VectraResult> HandleAsync(VectraExecutionContext context, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var principal = BankCommandContext.GetPrincipal(context);
        return Task.FromResult(new VectraResult
        {
            Success = true,
            Code = "ok",
            Data = new { message = "BankServer plugin loaded.", user = principal.Name }
        });
    }
}
