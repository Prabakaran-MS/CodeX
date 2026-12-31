namespace VectraCli.MathLib.Commands.Advanced;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("abs", "Absolute Value", "Return the absolute value of a number.", CommandTypes.Leaf)]
public sealed class AbsoluteValueRunner : UnaryMathRunner
{
    protected override string CommandName => "abs";

    protected override bool TryCalculate(double value, out double result, out string? error)
    {
        result = System.Math.Abs(value);
        error = null;
        return true;
    }
}