namespace CoreX.Vectra.Execution;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Results;

/// <summary>Bridges an application-typed runner to VECTRA's command handler contract.</summary>
/// <typeparam name="TContext">The application's command context type.</typeparam>
/// <typeparam name="TResult">The application's runner result type.</typeparam>
public abstract class CommandRunner<TContext, TResult> : IDeclarativeRunner
{
    private readonly ICommandRunnerAdapter<TContext, TResult> _adapter;

    /// <summary>Creates a runner using the supplied context and result adapter.</summary>
    protected CommandRunner(ICommandRunnerAdapter<TContext, TResult> adapter)
    {
        _adapter = adapter;
    }

    /// <summary>Runs the command with the application's typed context.</summary>
    protected abstract Task<TResult> RunAsync(TContext context, CancellationToken cancellationToken);

    /// <inheritdoc />
    public async Task<VectraResult> HandleAsync(
        ExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var runnerContext = _adapter.CreateContext(context);
        var runnerResult = await RunAsync(runnerContext, cancellationToken).ConfigureAwait(false);
        return _adapter.ToVectraResult(runnerResult);
    }
}