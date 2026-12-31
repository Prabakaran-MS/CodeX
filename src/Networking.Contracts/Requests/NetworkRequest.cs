namespace CoreX.Networking.Contracts.Requests;

using System.Collections.Generic;

/// <summary>
/// Represents a protocol-independent network request.
/// </summary>
public sealed class NetworkRequest
{
    public string Method { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, string> Headers { get; init; }
        = new Dictionary<string, string>();

    public object? Payload { get; init; }
}