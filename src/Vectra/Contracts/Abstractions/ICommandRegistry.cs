namespace CoreX.Vectra.Contracts.Abstractions;

using System.Collections.Generic;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;

/// <summary>Manages command registration and searchable command metadata.</summary>
/// <remarks>Implementations must synchronize registry changes and command lookup.</remarks>
public interface ICommandRegistry
{
    /// <summary>Registers a command or reports a registration failure.</summary>
    VectraOperationResult<CommandDescriptor> Register(CommandDescriptor descriptor);

    /// <summary>Unregisters a command identified by its semantic signature.</summary>
    VectraOperationResult<CommandDescriptor> Unregister(CommandSignature signature);

    /// <summary>Gets a descriptor by semantic signature, or null when absent.</summary>
    CommandDescriptor? Get(CommandSignature signature);

    /// <summary>Finds commands for a path, including applicable aliases.</summary>
    IReadOnlyList<CommandDescriptor> Find(IReadOnlyList<string> path);

    /// <summary>Returns a snapshot of registered commands.</summary>
    IReadOnlyList<CommandDescriptor> List();
}