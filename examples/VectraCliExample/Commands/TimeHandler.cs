using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Execution;

namespace VectraCliExample.Commands;

[CommandOwners(CommandOwnerNames.System)]
[CommandDescriptor("time", "Time", "Show the current local time; optionally specify --format <format>.", CommandTypes.Leaf)]
[OptionDescriptor("format", nameof(String), "Date/time format string.", BehaviorFlags.None)]
public sealed class TimeHandler : CommandRunner<CliCommandContext, CliRunnerResult>, IDeclarativeRunner
{
    public TimeHandler(ICommandRunnerAdapter<CliCommandContext, CliRunnerResult> adapter) : base(adapter)
    {
    }

    protected override Task<CliRunnerResult> RunAsync(CliCommandContext context, CancellationToken cancellationToken)
    {
        var format = context.Options.TryGetValue("format", out var optionValue)
            ? optionValue?.ToString()
            : "F";

        try
        {
            return Task.FromResult(new CliRunnerResult(
                true,
                DateTimeOffset.Now.ToString(format, CultureInfo.CurrentCulture)));
        }
        catch (FormatException)
        {
            return Task.FromResult(new CliRunnerResult(
                false,
                "Invalid time format. Example: system time --format yyyy-MM-dd",
                "InvalidOption"));
        }
    }
}