namespace CoreX.Vectra.Contracts.Abstractions;

using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;

/// <summary>Matches a parsed request to a registered command signature.</summary>
public interface ICommandResolver
{
    /// <summary>Resolves the best command and classifies unresolved tokens, or returns matching errors.</summary>
    VectraOperationResult<CommandResolution> Resolve(VectraRequest request);
}