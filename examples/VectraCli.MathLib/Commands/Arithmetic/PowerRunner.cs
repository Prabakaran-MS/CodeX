namespace VectraCli.MathLib.Commands.Arithmetic;

using System;
using CoreX.Vectra.Contracts.Commands;
using VectraCli.MathLib.Runners;
using VectraCli.MathLib.Shared;

[CommandOwners(CommandOwnerNames.Math)]
[CommandDescriptor("power", "Power", "Raise the first number to the second number's power.", CommandTypes.Leaf)]
public sealed class PowerRunner : BinaryMathRunner
{
    protected override bool TryCalculate(double left, double right, out double result, out string? error)
    {
        result = Math.Pow(left, right);
        error = double.IsNaN(result) ? "The power operation is undefined for these values." : null;
        return error is null;
    }
}