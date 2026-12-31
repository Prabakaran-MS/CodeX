namespace VectraCli.MathLib.Commands.Arithmetic;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("subtract", "Subtract", "Subtract the second number from the first.", CommandTypes.Leaf)]
public sealed class SubtractRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = left - right;
        error = null;
        return true;
    }
}