using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Execution;

namespace VectraCliExample.Commands;

[CommandOwners(CommandOwnerNames.People)]
[CommandDescriptor("greet", "Greet", "Greet a person (optional name).", CommandTypes.Leaf)]
public sealed class GreetHandler : CommandRunner<CliCommandContext, CliRunnerResult>, IDeclarativeRunner
{
    public GreetHandler(ICommandRunnerAdapter<CliCommandContext, CliRunnerResult> adapter) : base(adapter)
    {
    }

    protected override Task<CliRunnerResult> RunAsync(CliCommandContext context, CancellationToken cancellationToken)
    {
        var name = context.Arguments.Length == 0 ? "there" : string.Join(' ', context.Arguments);
        return Task.FromResult(new CliRunnerResult(true, $"Hello, {name}!"));
    }
}