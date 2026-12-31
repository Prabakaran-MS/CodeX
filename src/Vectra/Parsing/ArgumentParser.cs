namespace CoreX.Vectra.Parsing;

using System;
using System.Collections.Generic;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Options;

internal sealed class ArgumentParser
{
    private readonly Dictionary<string, string> _shortOptions;
    private readonly StringComparer _comparer;
    private readonly DuplicateOptionBehavior _duplicates;

    public ArgumentParser(VectraOptions options)
    {
        _comparer = options.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        if (!Enum.IsDefined(typeof(DuplicateOptionBehavior), options.DuplicateOptions))
            throw new ArgumentOutOfRangeException(nameof(options), "Invalid duplicate option behavior.");
        _duplicates = options.DuplicateOptions;
        _shortOptions = new Dictionary<string, string>(_comparer);
        foreach (var mapping in options.ShortOptions)
        {
            if (mapping.Key.Length != 1 || !char.IsLetter(mapping.Key[0]) ||
                !IsValidName(mapping.Value) || !_shortOptions.TryAdd(mapping.Key, mapping.Value))
            {
                throw new ArgumentException("Short options must have unique single-letter names and valid target names.", nameof(options));
            }
        }
    }

    public bool TryParse(
        IReadOnlyList<CommandToken> tokens,
        out List<RequestArgument> unresolved,
        out List<RequestArgument> arguments,
        out List<RequestParameter> parameters,
        out string error)
    {
        unresolved = new List<RequestArgument>();
        arguments = new List<RequestArgument>();
        parameters = new List<RequestParameter>();
        error = string.Empty;
        var indices = new Dictionary<string, int>(_comparer);
        bool positionalOnly = false;
        int position = 0;

        for (int i = 1; i < tokens.Count; i++)
        {
            CommandToken token = tokens[i];
            if (!positionalOnly && !token.ProtectedPrefix && token.Value == "--")
            {
                positionalOnly = true;
                continue;
            }

            if (positionalOnly || !LooksLikeOption(token))
            {
                var argument = new RequestArgument { Position = position++, Value = token.Value };
                (positionalOnly ? arguments : unresolved).Add(argument);
                continue;
            }

            int prefixLength = token.Value.StartsWith("--", StringComparison.Ordinal) ? 2 : 1;
            string option = token.Value.Substring(prefixLength);
            int equals = option.IndexOf('=');
            string name = equals < 0 ? option : option.Substring(0, equals);
            if (prefixLength == 1)
            {
                if (!_shortOptions.TryGetValue(name, out string? mappedName))
                {
                    error = $"Unknown short option '-{name}'.";
                    return false;
                }
                name = mappedName;
            }
            else if (!IsValidName(name))
            {
                error = $"Invalid option name '{name}'.";
                return false;
            }

            string value;
            if (equals >= 0)
                value = option.Substring(equals + 1);
            else if (i + 1 < tokens.Count &&
                     (tokens[i + 1].ProtectedPrefix || tokens[i + 1].Value != "--") &&
                     !LooksLikeOption(tokens[i + 1]))
                value = tokens[++i].Value;
            else
            {
                error = $"Option '{name}' requires a value.";
                return false;
            }

            var parameter = new RequestParameter { Name = name, Value = value };
            if (indices.TryGetValue(name, out int index))
            {
                if (_duplicates == DuplicateOptionBehavior.Reject)
                {
                    error = $"Option '{name}' was supplied more than once.";
                    return false;
                }
                if (_duplicates == DuplicateOptionBehavior.LastWins)
                    parameters[index] = parameter;
            }
            else
            {
                indices.Add(name, parameters.Count);
                parameters.Add(parameter);
            }
        }

        return true;
    }

    internal static bool LooksLikeOption(CommandToken token) =>
        !token.ProtectedPrefix && token.Value.Length > 1 && token.Value[0] == '-' &&
        (token.Value[1] == '-' || char.IsLetter(token.Value[1]));

    private static bool IsValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;
        foreach (char character in name)
        {
            if (!char.IsLetterOrDigit(character) && character != '-' && character != '_' && character != '.')
                return false;
        }
        return true;
    }
}