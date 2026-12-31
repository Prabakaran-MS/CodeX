namespace CoreX.Vectra.Contracts.Commands;

using System;

/// <summary>Declares the public command metadata for a runner class.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class CommandDescriptorAttribute : Attribute
{
    /// <summary>Creates command metadata.</summary>
    public CommandDescriptorAttribute(string name, string displayName, string description, CommandTypes type)
    {
        Name = name;
        DisplayName = displayName;
        Description = description;
        Type = type;
    }

    /// <summary>Gets the command segment.</summary>
    public string Name { get; }

    /// <summary>Gets the human-readable command name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the human-readable command description.</summary>
    public string Description { get; }

    /// <summary>Gets the command's place in the command hierarchy.</summary>
    public CommandTypes Type { get; }
}