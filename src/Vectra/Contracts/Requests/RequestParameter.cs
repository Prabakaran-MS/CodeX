namespace CoreX.Vectra.Contracts.Requests;

/// <summary>Represents a named option or parameter supplied by a caller.</summary>
public sealed class RequestParameter
{
    /// <summary>Gets the supplied name without its option prefix.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the supplied value, which may be text or a structured value.</summary>
    public object? Value { get; init; }
}