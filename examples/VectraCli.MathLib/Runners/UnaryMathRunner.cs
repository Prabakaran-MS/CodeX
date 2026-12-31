namespace VectraCli.MathLib.Runners;

using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Results;
using VectraCli.MathLib.Shared;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

public abstract class UnaryMathRunner : IDeclarativeRunner
{
    protected abstract string CommandName { get; }

    protected abstract bool TryCalculate(double value, out double result, out string? error);

    public Task<VectraResult> HandleAsync(
        VectraExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!MathCommandUtilities.TryGetNumbers(context, expectedCount: 1, minimumCount: 1, out var numbers))
            return Task.FromResult(MathCommandUtilities.Failed($"Usage: math {CommandName} <number>"));

        if (!TryCalculate(numbers[0], out var result, out var error))
            return Task.FromResult(MathCommandUtilities.Failed(error ?? "The operation could not be completed."));
        if (!MathCommandUtilities.IsFinite(result))
            return Task.FromResult(MathCommandUtilities.Failed("The result is outside the supported numeric range."));

        return Task.FromResult(MathCommandUtilities.Succeeded(result));
    }
}