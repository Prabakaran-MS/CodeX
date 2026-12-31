namespace VectraCli.MathLib.Runners;

using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;
using VectraCli.MathLib.Shared;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

public abstract class BinaryMathRunner : IDeclarativeRunner
{
    protected abstract bool TryCalculate(double left, double right, out double result, out string? error);

    public Task<VectraResult> HandleAsync(
        VectraExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!MathCommandUtilities.TryGetNumbers(context, expectedCount: 2, minimumCount: 2, out var numbers))
            return Task.FromResult(MathCommandUtilities.Failed($"Usage: math {GetCommandName()} <number> <number>"));

        if (!TryCalculate(numbers[0], numbers[1], out var result, out var error))
            return Task.FromResult(MathCommandUtilities.Failed(error ?? "The operation could not be completed."));
        if (!MathCommandUtilities.IsFinite(result))
            return Task.FromResult(MathCommandUtilities.Failed("The result is outside the supported numeric range."));

        return Task.FromResult(MathCommandUtilities.Succeeded(result));
    }

    private string GetCommandName() =>
        GetType().GetCustomAttributes<CommandDescriptorAttribute>(inherit: false)
            .FirstOrDefault()?.Name ?? "<command>";
}