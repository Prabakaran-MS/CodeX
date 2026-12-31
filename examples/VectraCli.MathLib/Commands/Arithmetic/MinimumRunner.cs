namespace VectraCli.MathLib.Commands.Arithmetic;

using System;
using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("min", "Minimum", "Return the smallest of two numbers.", CommandTypes.Leaf)]
public sealed class MinimumRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = Math.Min(left, right);
        error = null;
        return true;
    }
}