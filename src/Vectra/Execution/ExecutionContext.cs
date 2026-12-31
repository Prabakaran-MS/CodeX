namespace CoreX.Vectra.Execution;

using System;
using System.Collections.Generic;
using CoreX.Vectra.Contracts;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;

/// <summary>Contains the request and bound values needed to execute a command.</summary>
public sealed class ExecutionContext
{
    /// <summary>Creates an execution context with a shallow snapshot of bound parameters.</summary>
    public ExecutionContext(
        VectraRequest request,
        CommandDescriptor command,
        IReadOnlyDictionary<string, object?> parameters)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(parameters);
        Request = request;
        Command = command;
        Parameters = ContractSnapshot.Dictionary(parameters);
    }

    /// <summary>Gets the parsed request.</summary>
    public VectraRequest Request { get; }

    /// <summary>Gets the resolved command descriptor.</summary>
    public CommandDescriptor Command { get; }

    /// <summary>Gets the bound parameter values by canonical name.</summary>
    public IReadOnlyDictionary<string, object?> Parameters { get; }
}