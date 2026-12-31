namespace CoreX.Vectra.Contracts.Results;

/// <summary>Describes a failure without exposing internal exception details.</summary>
public sealed class VectraError
{
    /// <summary>Gets the stable error code.</summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>Gets a caller-safe description of the failure.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Gets the associated field or parameter name, when applicable.</summary>
    public string? Target { get; init; }
}
