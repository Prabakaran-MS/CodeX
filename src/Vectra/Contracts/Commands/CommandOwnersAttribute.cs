namespace CoreX.Vectra.Contracts.Commands;

using System;
using System.Collections.Generic;

/// <summary>Declares the parent command path for a runner.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class CommandOwnersAttribute : Attribute
{
    /// <summary>Creates an owner path from the root command to the immediate parent.</summary>
    public CommandOwnersAttribute(params string[] owners)
    {
        ArgumentNullException.ThrowIfNull(owners);
        Owners = Array.AsReadOnly((string[])owners.Clone());
    }

    /// <summary>Gets the parent command path.</summary>
    public IReadOnlyList<string> Owners { get; }
}