namespace CoreX.Vectra.Contracts.Commands;

using System;
using System.Collections.Generic;

/// <summary>Describes a named or positional parameter accepted by a command.</summary>
public sealed class CommandParameter
{
    private IReadOnlyList<string> _aliases = Array.Empty<string>();
    private IReadOnlyList<object?> _allowedValues = Array.Empty<object?>();

    /// <summary>Gets the canonical parameter name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the target CLR type used for conversion.</summary>
    public Type ParameterType { get; init; } = typeof(string);

    /// <summary>Gets whether the caller must supply a value.</summary>
    public bool IsRequired { get; init; }

    /// <summary>Gets whether a default is defined, including an explicit null default.</summary>
    public bool HasDefaultValue { get; init; }

    /// <summary>Gets the default value when one is defined.</summary>
    public object? DefaultValue { get; init; }

    /// <summary>Gets the zero-based positional index, or null for a named-only parameter.</summary>
    public int? Position { get; init; }

    /// <summary>Gets the source of the parameter value.</summary>
    public CommandParameterSource Source { get; init; }

    /// <summary>Gets the metadata key, or null to use the parameter name.</summary>
    public string? MetadataKey { get; init; }

    /// <summary>Gets alternative parameter names.</summary>
    public IReadOnlyList<string> Aliases
    {
        get => _aliases;
        init => _aliases = ContractSnapshot.List(value);
    }

    /// <summary>Gets permitted values; an empty list means no explicit restriction.</summary>
    public IReadOnlyList<object?> AllowedValues
    {
        get => _allowedValues;
        init => _allowedValues = ContractSnapshot.List(value);
    }

    /// <summary>Gets the human-readable parameter description.</summary>
    public string? Description { get; init; }
}