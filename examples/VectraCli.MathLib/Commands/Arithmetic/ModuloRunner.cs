namespace VectraCli.MathLib.Commands.Arithmetic;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("modulo", "Modulo", "Return the remainder after division.", CommandTypes.Leaf)]
public sealed class ModuloRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = 0;
        error = right == 0 ? "Cannot calculate a remainder with a zero divisor." : null;
        if (error is not null)
            return false;

        result = left % right;
        return true;
    }
}