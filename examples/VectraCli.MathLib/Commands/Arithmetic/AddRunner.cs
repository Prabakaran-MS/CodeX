namespace VectraCli.MathLib.Commands.Arithmetic;

using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("add", "Add", "Add two numbers.", CommandTypes.Leaf)]
public sealed class AddRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = left + right;
        error = null;
        return true;
    }
}