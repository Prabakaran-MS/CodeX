namespace CoreX.Vectra.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Results;
using ExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

/// <summary>Executes a routed command handler.</summary>
public interface ICommandExecutor
{
    /// <summary>Executes the handler with its prepared context and cancellation token.</summary>
    Task<VectraResult> ExecuteAsync(
        ICommandHandler handler,
        ExecutionContext context,
        CancellationToken cancellationToken = default);
}