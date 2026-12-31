using System;
using System.Collections.Generic;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Results;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

namespace VectraCliExample.Commands;

public sealed record CliCommandContext(
    string[] Arguments,
    IReadOnlyDictionary<string, object?> Options);

public sealed record CliRunnerResult(bool Success, string? Message, string? Code = null);

internal sealed class CliCommandAdapter : ICommandRunnerAdapter<CliCommandContext, CliRunnerResult>
{
    public CliCommandContext CreateContext(VectraExecutionContext context)
    {
        var arguments = context.Parameters.TryGetValue("args", out var value) && value is string[] args
            ? args
            : Array.Empty<string>();
        var options = context.Parameters.TryGetValue("options", out var optionValue) &&
                      optionValue is IReadOnlyDictionary<string, object?> suppliedOptions
            ? suppliedOptions
            : new Dictionary<string, object?>();
        return new CliCommandContext(arguments, options);
    }

    public VectraResult ToVectraResult(CliRunnerResult result) => new()
    {
        Success = result.Success,
        Message = result.Message,
        Code = result.Code
    };
}