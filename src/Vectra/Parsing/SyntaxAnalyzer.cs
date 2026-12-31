namespace CoreX.Vectra.Parsing;

using System.Collections.Generic;

internal sealed class SyntaxAnalyzer
{
    public bool TryGetCommand(IReadOnlyList<CommandToken> tokens, out string command, out string error)
    {
        command = string.Empty;
        error = string.Empty;
        if (tokens.Count == 0 || string.IsNullOrWhiteSpace(tokens[0].Value) ||
            ArgumentParser.LooksLikeOption(tokens[0]) || tokens[0].Value == "--")
        {
            error = "A root command is required.";
            return false;
        }

        command = tokens[0].Value;
        return true;
    }
}