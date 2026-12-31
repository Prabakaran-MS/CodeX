namespace CoreX.Vectra.Contracts.Abstractions;

using System.Collections.Generic;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;

/// <summary>Binds request values to the parameters of a resolved command.</summary>
public interface IParameterBinder
{
    /// <summary>Returns bound values by canonical name or structured binding errors.</summary>
    VectraOperationResult<IReadOnlyDictionary<string, object?>> Bind(
        VectraRequest request,
        CommandDescriptor command);
}