namespace CoreX.Vectra.Contracts.Requests;

using System.Collections.Generic;

/// <summary>Contains request identity, origin, and caller-supplied context.</summary>
public sealed class RequestMetadata
{
    private IReadOnlyDictionary<string, object?> _properties =
        ContractSnapshot.Dictionary(new Dictionary<string, object?>());

    /// <summary>Gets the identifier used to correlate related operations.</summary>
    public string? CorrelationId { get; init; }

    /// <summary>Gets the identifier of this request.</summary>
    public string? RequestId { get; init; }

    /// <summary>Gets a caller-defined source identifier.</summary>
    public string? Source { get; init; }

    /// <summary>Gets a shallow snapshot of additional context values.</summary>
    public IReadOnlyDictionary<string, object?> Properties
    {
        get => _properties;
        init => _properties = ContractSnapshot.Dictionary(value);
    }
}