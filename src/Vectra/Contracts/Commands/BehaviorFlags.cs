namespace CoreX.Vectra.Contracts.Commands;

using System;

/// <summary>Defines behavior that applies to a declared command option.</summary>
[Flags]
public enum BehaviorFlags
{
    /// <summary>No special behavior.</summary>
    None = 0,
    /// <summary>The option must be supplied.</summary>
    Required = 1,
    /// <summary>The option may be supplied more than once.</summary>
    AllowMultiple = 2,
    /// <summary>An empty string is a valid supplied value.</summary>
    AllowEmpty = 4
}
