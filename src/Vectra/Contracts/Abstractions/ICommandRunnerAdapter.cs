namespace CoreX.Vectra.Contracts.Abstractions;

using CoreX.Vectra.Contracts.Results;
using ExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

/// <summary>Adapts VECTRA execution inputs and outputs to an application's runner types.</summary>
/// <typeparam name="TContext">The application's command context type.</typeparam>
/// <typeparam name="TResult">The application's runner result type.</typeparam>
public interface ICommandRunnerAdapter<TContext, TResult>
{
    /// <summary>Creates the application's context from the VECTRA execution context.</summary>
    TContext CreateContext(ExecutionContext context);

    /// <summary>Converts the application's result to a VECTRA result.</summary>
    VectraResult ToVectraResult(TResult result);
}