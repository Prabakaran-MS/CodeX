namespace CoreX.Vectra.Contracts.Commands;

using System;
using System.Collections.Generic;

/// <summary>Describes a command path and the parameters used to distinguish its signature.</summary>
public sealed class CommandSignature
{
    private IReadOnlyList<string> _path = Array.Empty<string>();
    private IReadOnlyList<CommandParameter> _parameters = Array.Empty<CommandParameter>();

    /// <summary>Gets the ordered root-to-leaf command path.</summary>
    public IReadOnlyList<string> Path
    {
        get => _path;
        init => _path = ContractSnapshot.List(value);
    }

    /// <summary>Gets the parameter definitions for this signature.</summary>
    public IReadOnlyList<CommandParameter> Parameters
    {
        get => _parameters;
        init => _parameters = ContractSnapshot.List(value);
    }
}