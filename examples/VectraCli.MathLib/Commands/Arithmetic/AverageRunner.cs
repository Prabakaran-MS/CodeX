namespace VectraCli.MathLib.Commands.Arithmetic;

using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;
using VectraCli.MathLib.Shared;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("average", "Average", "Return the arithmetic mean of two or more numbers.", CommandTypes.Leaf)]
public sealed class AverageRunner : IDeclarativeRunner
{
    public Task<VectraResult> HandleAsync(
        VectraExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!MathCommandUtilities.TryGetNumbers(context, expectedCount: null, minimumCount: 2, out var numbers))
        {
            return Task.FromResult(MathCommandUtilities.Failed("Usage: math average <number> <number> [number ...]"));
        }

        var result = numbers.Average();
        return Task.FromResult(MathCommandUtilities.IsFinite(result)
            ? MathCommandUtilities.Succeeded(result)
            : MathCommandUtilities.Failed("The result is outside the supported numeric range."));
    }
}