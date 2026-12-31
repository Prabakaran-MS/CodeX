using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

namespace VectraCliExample.Execution;

internal sealed class CliCommandExecutor : ICommandExecutor
{
    public Task<VectraResult> ExecuteAsync(
        ICommandHandler handler,
        VectraExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return handler.HandleAsync(context, cancellationToken);
    }
}