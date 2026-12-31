namespace CoreX.Vectra.Contracts.Commands;

/// <summary>Identifies where a command parameter obtains its value.</summary>
public enum CommandParameterSource
{
    /// <summary>Use a named option or positional argument.</summary>
    Request,
    /// <summary>Use a value from request metadata.</summary>
    Metadata
}
