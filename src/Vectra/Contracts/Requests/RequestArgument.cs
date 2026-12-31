namespace CoreX.Vectra.Contracts.Requests;

/// <summary>Represents a positional value supplied in a request.</summary>
public sealed class RequestArgument
{
    /// <summary>Gets the zero-based position of the argument.</summary>
    public int Position { get; init; }

    /// <summary>Gets the supplied value, which may be text or a structured value.</summary>
    public object? Value { get; init; }
}