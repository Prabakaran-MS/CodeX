namespace VectraCli.MathLib.Commands.Arithmetic;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("divide", "Divide", "Divide the first number by the second.", CommandTypes.Leaf)]
public sealed class DivideRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = 0;
        error = right == 0 ? "Cannot divide by zero." : null;
        if (error is not null)
            return false;

        result = left / right;
        return true;
    }
}