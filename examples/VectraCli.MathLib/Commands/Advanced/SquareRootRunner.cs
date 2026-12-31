namespace VectraCli.MathLib.Commands.Advanced;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("sqrt", "Square Root", "Return the square root of a non-negative number.", CommandTypes.Leaf)]
public sealed class SquareRootRunner : UnaryMathRunner
{
    protected override string CommandName => "sqrt";

    protected override bool TryCalculate(double value, out double result, out string? error)
    {
        result = 0;
        error = value < 0 ? "Square root requires a non-negative number." : null;
        if (error is not null)
            return false;

        result = System.Math.Sqrt(value);
        return true;
    }
}