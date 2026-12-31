using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using VectraCliExample.Execution;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

namespace VectraCliExample.Routing;

internal sealed class CommandDispatcher : ICommandDispatcher
{
    private readonly IReadOnlyDictionary<string, CliCommandRoute> _routes;
    private readonly ICommandExecutor _executor;

    public CommandDispatcher(
        IEnumerable<CommandDescriptor> descriptors,
        IEnumerable<ICommandHandler> handlers,
        ICommandExecutor executor)
    {
        var handlersByType = handlers.ToDictionary(handler => handler.GetType());
        var routes = descriptors.Select(descriptor =>
        {
            if (descriptor.HandlerType is null || !handlersByType.TryGetValue(descriptor.HandlerType, out var handler))
                throw new InvalidOperationException($"No handler instance was provided for '{descriptor.HandlerType}'.");

            return new CliCommandRoute(descriptor, handler);
        });
        _routes = routes.ToDictionary(route => route.Name, StringComparer.OrdinalIgnoreCase);
        _executor = executor;
    }

    public IReadOnlyCollection<CliCommandRoute> Commands => _routes.Values.ToArray();

    public Task<VectraResult> DispatchAsync(string input, CancellationToken cancellationToken = default)
    {
        var tokens = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var route = _routes.Values
            .OrderByDescending(candidate => candidate.Descriptor.Signature.Path.Count)
            .FirstOrDefault(candidate => MatchesPath(tokens, candidate.Descriptor.Signature.Path));
        if (tokens.Length == 0 || route is null)
        {
            var commandName = tokens.Length == 0 ? string.Empty : tokens[0];
            return Task.FromResult(new VectraResult
            {
                Success = false,
                Code = VectraErrorCodes.CommandNotFound,
                Message = $"Unknown command '{commandName}'. Type 'help' for available commands."
            });
        }

        var path = route.Descriptor.Signature.Path;
        var parsed = ParseArguments(tokens.Skip(path.Count).ToArray(), route);
        if (parsed.Error is not null)
        {
            return Task.FromResult(new VectraResult
            {
                Success = false,
                Code = parsed.ErrorCode,
                Message = parsed.Error
            });
        }

        var request = new VectraRequest
        {
            Command = path[0],
            Subcommands = path.Skip(1).ToArray(),
            Parameters = parsed.Options
                .Select(option => new RequestParameter { Name = option.Key, Value = option.Value })
                .ToArray(),
            RawText = input,
            Metadata = new RequestMetadata
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Source = "VectraCliExample"
            }
        };
        var context = new VectraExecutionContext(
            request,
            route.Descriptor,
            new Dictionary<string, object?>
            {
                ["args"] = parsed.Arguments,
                ["options"] = parsed.Options
            });

        return _executor.ExecuteAsync(route.Handler, context, cancellationToken);
    }

    private static ParsedArguments ParseArguments(string[] tokens, CliCommandRoute route)
    {
        var arguments = new List<string>();
        var options = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < tokens.Length; index++)
        {
            var token = tokens[index];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                arguments.Add(token);
                continue;
            }

            var optionName = token[2..];
            var descriptor = route.Options.FirstOrDefault(option =>
                string.Equals(option.Name, optionName, StringComparison.OrdinalIgnoreCase));
            if (descriptor is null)
                return ParsedArguments.Failed("invalid_parameter", $"Unknown option '{token}'.");

            if (index + 1 >= tokens.Length || tokens[index + 1].StartsWith("--", StringComparison.Ordinal))
                return ParsedArguments.Failed("invalid_parameter", $"Option '--{descriptor.Name}' requires a value.");

            var value = tokens[++index];
            if (value.Length == 0 && !descriptor.BehaviorFlags.HasFlag(BehaviorFlags.AllowEmpty))
                return ParsedArguments.Failed("invalid_parameter", $"Option '--{descriptor.Name}' cannot be empty.");

            if (options.TryGetValue(descriptor.Name, out var existingValue))
            {
                if (!descriptor.BehaviorFlags.HasFlag(BehaviorFlags.AllowMultiple))
                    return ParsedArguments.Failed("invalid_parameter", $"Option '--{descriptor.Name}' was supplied more than once.");

                if (existingValue is List<string> values)
                    values.Add(value);
                else
                    options[descriptor.Name] = new List<string> { existingValue?.ToString() ?? string.Empty, value };
            }
            else
                options.Add(descriptor.Name, value);
        }

        foreach (var descriptor in route.Options)
        {
            if (descriptor.BehaviorFlags.HasFlag(BehaviorFlags.Required) && !options.ContainsKey(descriptor.Name))
                return ParsedArguments.Failed("missing_parameter", $"Required option '--{descriptor.Name}' was not supplied.");
        }

        return new ParsedArguments(arguments.ToArray(), options, null, null);
    }

    private static bool MatchesPath(IReadOnlyList<string> tokens, IReadOnlyList<string> path)
    {
        if (tokens.Count < path.Count)
            return false;

        for (var index = 0; index < path.Count; index++)
        {
            if (!string.Equals(tokens[index], path[index], StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }

    private sealed record ParsedArguments(
        string[] Arguments,
        IReadOnlyDictionary<string, object?> Options,
        string? ErrorCode,
        string? Error)
    {
        public static ParsedArguments Failed(string code, string message) =>
            new(Array.Empty<string>(), new Dictionary<string, object?>(), code, message);
    }
}