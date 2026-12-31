namespace CoreX.Vectra.Contracts.Abstractions;

using System.Collections.Generic;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;

/// <summary>Validates request structure and metadata.</summary>
public interface IRequestValidator
{
    /// <summary>Returns validation errors, or an empty list when the request is valid.</summary>
    IReadOnlyList<VectraError> Validate(VectraRequest request);
}