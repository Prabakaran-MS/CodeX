namespace VectraCli.MathLib.Commands.Arithmetic;

using System;
using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("max", "Maximum", "Return the largest of two numbers.", CommandTypes.Leaf)]
public sealed class MaximumRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = Math.Max(left, right);
        error = null;
        return true;
    }
}