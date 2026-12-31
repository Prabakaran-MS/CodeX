namespace CoreX.Vectra.Contracts.Abstractions;

using System.Collections.Generic;
using CoreX.Vectra.Contracts.Commands;

/// <summary>Provides storage operations for registered command descriptors.</summary>
/// <remarks>Implementations must make individual operations thread-safe and return snapshots.</remarks>
public interface ICommandStore
{
    /// <summary>Adds a descriptor if its semantic signature is not present.</summary>
    bool TryAdd(CommandDescriptor descriptor);

    /// <summary>Removes the descriptor for a semantic signature if present.</summary>
    bool TryRemove(CommandSignature signature, out CommandDescriptor? descriptor);

    /// <summary>Gets a descriptor by semantic signature, or null when absent.</summary>
    CommandDescriptor? Get(CommandSignature signature);

    /// <summary>Returns a snapshot of all stored descriptors.</summary>
    IReadOnlyList<CommandDescriptor> List();
}