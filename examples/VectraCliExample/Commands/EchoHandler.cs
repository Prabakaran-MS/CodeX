using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Execution;

namespace VectraCliExample.Commands;

[CommandOwners(CommandOwnerNames.Text)]
[CommandDescriptor("echo", "Echo", "Print the supplied text.", CommandTypes.Leaf)]
public sealed class EchoHandler : CommandRunner<CliCommandContext, CliRunnerResult>, IDeclarativeRunner
{
    public EchoHandler(ICommandRunnerAdapter<CliCommandContext, CliRunnerResult> adapter) : base(adapter)
    {
    }

    protected override Task<CliRunnerResult> RunAsync(CliCommandContext context, CancellationToken cancellationToken) =>
        Task.FromResult(new CliRunnerResult(true, string.Join(' ', context.Arguments)));
}