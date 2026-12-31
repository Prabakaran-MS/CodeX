namespace CoreX.Vectra.Contracts.Abstractions;

using System.Collections.Generic;
using System.Reflection;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;

/// <summary>Creates command descriptors from an explicitly supplied assembly.</summary>
public interface ICommandDescriptorProvider
{
    /// <summary>Discovers descriptors or reports invalid metadata.</summary>
    VectraOperationResult<IReadOnlyList<CommandDescriptor>> GetDescriptors(Assembly assembly);
}