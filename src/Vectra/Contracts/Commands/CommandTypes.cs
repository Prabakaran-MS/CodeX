namespace CoreX.Vectra.Contracts.Commands;

/// <summary>Identifies a command's role in the command hierarchy.</summary>
public enum CommandTypes
{
    /// <summary>A root-level command.</summary>
    Root,

    /// <summary>A command that owns subcommands.</summary>
    Group,

    /// <summary>A command that can be executed.</summary>
    Leaf
}