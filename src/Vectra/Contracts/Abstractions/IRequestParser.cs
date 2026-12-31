namespace CoreX.Vectra.Contracts.Abstractions;

using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;

/// <summary>Normalizes raw or structured requests into parsed requests.</summary>
public interface IRequestParser
{
    /// <summary>Parses a request without executing it, preserving unresolved command tokens.</summary>
    VectraOperationResult<VectraRequest> Parse(VectraRequest request);
}