namespace CoreX.Vectra.Parsing;

using System;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Options;

/// <summary>Parses raw requests while preserving command tokens for later resolution.</summary>
public sealed class RequestParser : IRequestParser
{
    private readonly CommandTokenizer _tokenizer = new CommandTokenizer();
    private readonly SyntaxAnalyzer _syntaxAnalyzer = new SyntaxAnalyzer();
    private readonly ArgumentParser _argumentParser;

    /// <summary>Creates a parser using the supplied parsing options.</summary>
    public RequestParser(VectraOptions? options = null)
    {
        _argumentParser = new ArgumentParser(options ?? new VectraOptions());
    }

    /// <inheritdoc />
    public VectraOperationResult<VectraRequest> Parse(VectraRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.RawText is null)
        {
            return string.IsNullOrWhiteSpace(request.Command)
                ? Fail(VectraErrorCodes.InvalidRequest, "A root command is required.")
                : VectraOperationResult<VectraRequest>.Succeeded(request);
        }

        if (request.Command is not null || request.Subcommands.Count != 0 ||
            request.Arguments.Count != 0 || request.Parameters.Count != 0 ||
            request.UnresolvedTokens.Count != 0)
        {
            return Fail(VectraErrorCodes.InvalidRequest, "Raw and structured command fields cannot be combined.");
        }

        if (!_tokenizer.TryTokenize(request.RawText, out var tokens, out string error))
            return Fail(VectraErrorCodes.ParseError, error);
        if (!_syntaxAnalyzer.TryGetCommand(tokens, out string command, out error))
            return Fail(VectraErrorCodes.ParseError, error);

        if (!_argumentParser.TryParse(tokens, out var unresolved, out var arguments, out var parameters, out error))
            return Fail(VectraErrorCodes.ParseError, error);

        return VectraOperationResult<VectraRequest>.Succeeded(new VectraRequest
        {
            RawText = request.RawText,
            Command = command,
            UnresolvedTokens = unresolved,
            Arguments = arguments,
            Parameters = parameters,
            Metadata = request.Metadata,
            Payload = request.Payload
        });
    }

    private static VectraOperationResult<VectraRequest> Fail(string code, string message) =>
        VectraOperationResult<VectraRequest>.Failed(new[] { new VectraError { Code = code, Message = message } });
}