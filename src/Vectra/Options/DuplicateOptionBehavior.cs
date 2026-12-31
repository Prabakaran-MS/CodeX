namespace CoreX.Vectra.Options;

/// <summary>Specifies how repeated named parameters are handled.</summary>
public enum DuplicateOptionBehavior
{
    /// <summary>Return an error for repeated parameters.</summary>
    Reject,
    /// <summary>Use the first supplied value.</summary>
    FirstWins,
    /// <summary>Use the last supplied value.</summary>
    LastWins
}
