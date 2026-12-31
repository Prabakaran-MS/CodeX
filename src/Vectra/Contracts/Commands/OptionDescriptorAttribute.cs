namespace CoreX.Vectra.Contracts.Commands;

using System;

/// <summary>Declares a named option accepted by a command runner or command method.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class OptionDescriptorAttribute : Attribute
{
    /// <summary>Declares an option using a CLR type name, such as <c>String</c> or <c>System.String</c>.</summary>
    public OptionDescriptorAttribute(
        string name,
        string optionTypeName,
        string description,
        BehaviorFlags behaviorFlags = BehaviorFlags.None)
    {
        Name = name;
        OptionTypeName = optionTypeName;
        Description = description;
        BehaviorFlags = behaviorFlags;
    }

    /// <summary>Declares an option using its CLR type.</summary>
    public OptionDescriptorAttribute(
        string name,
        Type optionType,
        string description,
        BehaviorFlags behaviorFlags = BehaviorFlags.None)
    {
        ArgumentNullException.ThrowIfNull(optionType);
        Name = name;
        OptionTypeName = optionType.FullName ?? optionType.Name;
        Description = description;
        BehaviorFlags = behaviorFlags;
    }

    /// <summary>Gets the option name without its command-line prefix.</summary>
    public string Name { get; }

    /// <summary>Gets the CLR type name used for option values.</summary>
    public string OptionTypeName { get; }

    /// <summary>Gets the human-readable option description.</summary>
    public string Description { get; }

    /// <summary>Gets the option behavior flags.</summary>
    public BehaviorFlags BehaviorFlags { get; }
}
