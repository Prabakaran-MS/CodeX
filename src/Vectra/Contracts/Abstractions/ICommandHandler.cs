namespace CoreX.Vectra.Contracts.Abstractions;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Results;
using ExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

/// <summary>Handles a resolved command with its bound parameters.</summary>
public interface ICommandHandler
{
    /// <summary>Executes the command asynchronously.</summary>
    Task<VectraResult> HandleAsync(ExecutionContext context, CancellationToken cancellationToken = default);
}