namespace CoreX.Vectra.Contracts.Requests;

using System;
using System.Collections.Generic;

/// <summary>Describes a raw or structured transport-independent request.</summary>
/// <remarks>Collection properties are snapshotted; payload and values are not deep copied.</remarks>
public sealed class VectraRequest
{
    private IReadOnlyList<string> _subcommands = Array.Empty<string>();
    private IReadOnlyList<RequestArgument> _arguments = Array.Empty<RequestArgument>();
    private IReadOnlyList<RequestArgument> _unresolvedTokens = Array.Empty<RequestArgument>();
    private IReadOnlyList<RequestParameter> _parameters = Array.Empty<RequestParameter>();

    /// <summary>Gets raw command text, when the request requires parsing.</summary>
    public string? RawText { get; init; }

    /// <summary>Gets the root command of a structured or parsed request.</summary>
    public string? Command { get; init; }

    /// <summary>Gets the ordered subcommand path.</summary>
    public IReadOnlyList<string> Subcommands
    {
        get => _subcommands;
        init => _subcommands = ContractSnapshot.List(value);
    }

    /// <summary>Gets the positional arguments.</summary>
    public IReadOnlyList<RequestArgument> Arguments
    {
        get => _arguments;
        init => _arguments = ContractSnapshot.List(value);
    }

    /// <summary>
    /// Gets ordered raw tokens whose classification as subcommands or positional arguments
    /// requires the registered command graph.
    /// </summary>
    public IReadOnlyList<RequestArgument> UnresolvedTokens
    {
        get => _unresolvedTokens;
        init => _unresolvedTokens = ContractSnapshot.List(value);
    }

    /// <summary>Gets the named parameters, preserving duplicate occurrences.</summary>
    public IReadOnlyList<RequestParameter> Parameters
    {
        get => _parameters;
        init => _parameters = ContractSnapshot.List(value);
    }

    /// <summary>Gets the request identity and contextual metadata.</summary>
    public RequestMetadata Metadata { get; init; } = new RequestMetadata();

    /// <summary>Gets an optional application-defined payload.</summary>
    public object? Payload { get; init; }
}