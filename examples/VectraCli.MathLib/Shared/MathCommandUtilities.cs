namespace VectraCli.MathLib.Shared;

using System;
using System.Globalization;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

internal static class MathCommandUtilities
{
    public static bool TryGetNumbers(
        VectraExecutionContext context,
        int? expectedCount,
        int minimumCount,
        out double[] numbers)
    {
        var args = context.Parameters.TryGetValue("args", out var value) && value is string[] values
            ? values
            : Array.Empty<string>();
        if ((expectedCount.HasValue && args.Length != expectedCount.Value) || args.Length < minimumCount)
        {
            numbers = Array.Empty<double>();
            return false;
        }

        numbers = new double[args.Length];
        for (var index = 0; index < args.Length; index++)
        {
            if (!double.TryParse(args[index], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[index]))
            {
                numbers = Array.Empty<double>();
                return false;
            }
        }

        return true;
    }

    public static VectraResult Succeeded(double value) => new()
    {
        Success = true,
        Message = value.ToString("G", CultureInfo.InvariantCulture)
    };

    public static VectraResult Failed(string message) => new()
    {
        Success = false,
        Code = "invalid_arguments",
        Message = message
    };

    public static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
}