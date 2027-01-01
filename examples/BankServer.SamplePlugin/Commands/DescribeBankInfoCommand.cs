namespace CoreX.BankServer.SamplePlugin;

using CoreX.BankServer.Plugins;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

[CommandOwners("bank-info")]
[CommandDescriptor("describe", "Describe bank information", "Demonstrate declarative options.", CommandTypes.Leaf)]
[OptionDescriptor("topic", typeof(string), "Information topic.", BehaviorFlags.Required)]
[OptionDescriptor("limit", typeof(int), "Optional result limit.")]
[OptionDescriptor("tag", typeof(string), "Optional repeated tag.", BehaviorFlags.AllowMultiple)]
public sealed class DescribeBankInfoCommand : IBankDeclarativeCommand
{
    public string RequiredPermission => "bank.read";

    public Task<VectraResult> HandleAsync(VectraExecutionContext context, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new VectraResult
        {
            Success = true,
            Code = "ok",
            Data = new
            {
                command = string.Join(" ", context.Command.Signature.Path),
                topic = context.Parameters["topic"],
                limit = context.Parameters.TryGetValue("limit", out object? limit) ? limit : null,
                tags = context.Parameters.TryGetValue("tag", out object? tags) ? tags : Array.Empty<object>(),
                user = BankCommandContext.GetPrincipal(context).Name
            }
        });
    }
}
