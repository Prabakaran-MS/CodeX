namespace CoreX.Vectra.Contracts.Abstractions;

using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;

/// <summary>Routes a resolved command to its dependency-injected handler.</summary>
public interface ICommandRouter
{
    /// <summary>Resolves a handler or returns a routing error.</summary>
    VectraOperationResult<ICommandHandler> Route(CommandDescriptor command);
}