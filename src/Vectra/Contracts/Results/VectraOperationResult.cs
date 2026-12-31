namespace CoreX.Vectra.Contracts.Results;

using System;
using System.Collections.Generic;

/// <summary>Represents a typed intermediate pipeline result.</summary>
/// <typeparam name="T">The type of a successful value.</typeparam>
public sealed class VectraOperationResult<T>
{
    private VectraOperationResult(bool success, T? value, IReadOnlyList<VectraError> errors)
    {
        Success = success;
        Value = value;
        Errors = errors;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool Success { get; }

    /// <summary>Gets the value when the operation succeeded.</summary>
    public T? Value { get; }

    /// <summary>Gets structured errors when the operation failed.</summary>
    public IReadOnlyList<VectraError> Errors { get; }

    /// <summary>Creates a successful operation result.</summary>
    public static VectraOperationResult<T> Succeeded(T value) =>
        new VectraOperationResult<T>(true, value, Array.Empty<VectraError>());

    /// <summary>Creates a failed operation result with at least one error.</summary>
    public static VectraOperationResult<T> Failed(IEnumerable<VectraError> errors)
    {
        IReadOnlyList<VectraError> snapshot = ContractSnapshot.List(errors);
        if (snapshot.Count == 0)
            throw new ArgumentException("At least one error is required.", nameof(errors));

        return new VectraOperationResult<T>(false, default, snapshot);
    }
}
