namespace CoreX.Vectra.Validation;

using System;
using System.Collections.Generic;
using System.Linq;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;

/// <summary>Validates declarative option metadata before it is registered.</summary>
public sealed class OptionValidator
{
    private const BehaviorFlags SupportedFlags =
        BehaviorFlags.Required | BehaviorFlags.AllowMultiple | BehaviorFlags.AllowEmpty;

    /// <summary>Returns metadata errors, or an empty list when all options are valid.</summary>
    public IReadOnlyList<VectraError> Validate(IEnumerable<OptionDescriptorAttribute> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<VectraError>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (OptionDescriptorAttribute? option in options)
        {
            if (option is null)
            {
                errors.Add(Error("An option descriptor cannot be null."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(option.Name) || option.Name.Any(char.IsWhiteSpace))
                errors.Add(Error("Option names must be non-empty and cannot contain whitespace.", option.Name));
            else if (!names.Add(option.Name))
                errors.Add(Error("Option names must be unique, ignoring case.", option.Name));

            if (!TryResolveType(option.OptionTypeName, out _))
                errors.Add(Error($"Option type '{option.OptionTypeName}' is not a resolvable CLR type.", option.Name));

            if ((option.BehaviorFlags & ~SupportedFlags) != 0)
                errors.Add(Error("The option contains unsupported behavior flags.", option.Name));
        }

        return errors.AsReadOnly();
    }

    private static bool TryResolveType(string? typeName, out Type? type)
    {
        type = null;
        if (string.IsNullOrWhiteSpace(typeName))
            return false;

        type = typeName.Trim().ToLowerInvariant() switch
        {
            "string" or "system.string" => typeof(string),
            "bool" or "boolean" or "system.boolean" => typeof(bool),
            "byte" or "system.byte" => typeof(byte),
            "short" or "int16" or "system.int16" => typeof(short),
            "int" or "int32" or "system.int32" => typeof(int),
            "long" or "int64" or "system.int64" => typeof(long),
            "float" or "single" or "system.single" => typeof(float),
            "double" or "system.double" => typeof(double),
            "decimal" or "system.decimal" => typeof(decimal),
            _ => Type.GetType(typeName, throwOnError: false, ignoreCase: true)
        };
        return type is not null;
    }

    private static VectraError Error(string message, string? target = null) => new()
    {
        Code = VectraErrorCodes.InvalidSignature,
        Message = message,
        Target = target
    };
}
