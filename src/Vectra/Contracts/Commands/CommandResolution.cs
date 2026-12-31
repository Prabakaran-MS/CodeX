namespace CoreX.Vectra.Contracts.Commands;

using System;
using CoreX.Vectra.Contracts.Requests;

/// <summary>Pairs a resolved command with its normalized request.</summary>
public sealed class CommandResolution
{
    /// <summary>Creates a command resolution.</summary>
    public CommandResolution(CommandDescriptor command, VectraRequest request)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(request);
        Command = command;
        Request = request;
    }

    /// <summary>Gets the matched descriptor.</summary>
    public CommandDescriptor Command { get; }

    /// <summary>Gets the request after command and positional tokens have been classified.</summary>
    public VectraRequest Request { get; }
}
