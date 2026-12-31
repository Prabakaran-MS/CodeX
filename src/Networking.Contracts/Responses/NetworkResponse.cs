namespace CoreX.Networking.Contracts.Responses;

using System.Collections.Generic;

/// <summary>
/// Represents a protocol-independent network response.
/// </summary>
public sealed class NetworkResponse
{
    public int StatusCode { get; init; }

    public string? Message { get; init; }

    public IReadOnlyDictionary<string, string> Headers { get; init; }
        = new Dictionary<string, string>();

    public object? Payload { get; init; }
}