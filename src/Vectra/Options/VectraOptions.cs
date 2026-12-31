namespace CoreX.Vectra.Options;

using System;
using System.Collections.Generic;

/// <summary>Configures request parsing and parameter name matching.</summary>
public sealed class VectraOptions
{
    /// <summary>Gets or sets whether parameter names are matched case-sensitively.</summary>
    public bool CaseSensitive { get; set; }

    /// <summary>Gets or sets how repeated named options are handled.</summary>
    public DuplicateOptionBehavior DuplicateOptions { get; set; } = DuplicateOptionBehavior.Reject;

    /// <summary>Gets mappings from single-character short names to canonical option names.</summary>
    public IDictionary<string, string> ShortOptions { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal);
}