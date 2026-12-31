namespace CoreX.Vectra.Contracts.Commands;

using System;
using System.Collections.Generic;

/// <summary>Describes a registered command and its handler metadata.</summary>
public sealed class CommandDescriptor
{
    private IReadOnlyList<string> _aliases = Array.Empty<string>();
    private IReadOnlyDictionary<string, object?> _metadata =
        ContractSnapshot.Dictionary(new Dictionary<string, object?>());

    /// <summary>Gets the command path and parameter signature.</summary>
    public CommandSignature Signature { get; init; } = new CommandSignature();

    /// <summary>Gets aliases for the final segment of the command path.</summary>
    public IReadOnlyList<string> Aliases
    {
        get => _aliases;
        init => _aliases = ContractSnapshot.List(value);
    }

    /// <summary>Gets the human-readable command description.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the command's display name.</summary>
    public string? DisplayName { get; init; }

    /// <summary>Gets the command's place in the command hierarchy.</summary>
    public CommandTypes Type { get; init; } = CommandTypes.Leaf;

    /// <summary>Gets the handler type to be resolved from dependency injection.</summary>
    public Type? HandlerType { get; init; }

    /// <summary>Gets a shallow snapshot of application-defined execution metadata.</summary>
    public IReadOnlyDictionary<string, object?> Metadata
    {
        get => _metadata;
        init => _metadata = ContractSnapshot.Dictionary(value);
    }
}