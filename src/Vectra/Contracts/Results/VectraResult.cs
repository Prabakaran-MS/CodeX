namespace CoreX.Vectra.Contracts.Results;

using System;
using System.Collections.Generic;

/// <summary>Represents the final outcome of processing a request.</summary>
public sealed class VectraResult
{
    private IReadOnlyList<VectraError> _errors = Array.Empty<VectraError>();

    /// <summary>Gets whether the request succeeded.</summary>
    public bool Success { get; init; }

    /// <summary>Gets a stable result code.</summary>
    public string? Code { get; init; }

    /// <summary>Gets a caller-safe description of the result.</summary>
    public string? Message { get; init; }

    /// <summary>Gets application-defined result data.</summary>
    public object? Data { get; init; }

    /// <summary>Gets the request correlation identifier, when present.</summary>
    public string? CorrelationId { get; init; }

    /// <summary>Gets structured errors associated with the result.</summary>
    public IReadOnlyList<VectraError> Errors
    {
        get => _errors;
        init => _errors = ContractSnapshot.List(value);
    }
}