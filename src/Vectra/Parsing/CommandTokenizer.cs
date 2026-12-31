namespace CoreX.Vectra.Parsing;

using System.Collections.Generic;
using System.Text;

internal readonly record struct CommandToken(string Value, bool ProtectedPrefix);

internal sealed class CommandTokenizer
{
    public bool TryTokenize(string text, out List<CommandToken> tokens, out string error)
    {
        tokens = new List<CommandToken>();
        error = string.Empty;
        var current = new StringBuilder();
        char quote = '\0';
        bool started = false;
        bool protectedPrefix = false;
        bool escaped = false;

        foreach (char character in text)
        {
            if (escaped)
            {
                if (current.Length == 0)
                    protectedPrefix = true;
                current.Append(character);
                started = true;
                escaped = false;
                continue;
            }

            if (character == '\\')
            {
                escaped = true;
                started = true;
                continue;
            }

            if (quote != '\0')
            {
                if (character == quote)
                    quote = '\0';
                else
                {
                    if (current.Length == 0)
                        protectedPrefix = true;
                    current.Append(character);
                }
                continue;
            }

            if (character == '"' || character == '\'')
            {
                quote = character;
                started = true;
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                if (started)
                {
                    tokens.Add(new CommandToken(current.ToString(), protectedPrefix));
                    current.Clear();
                    started = false;
                    protectedPrefix = false;
                }
                continue;
            }

            current.Append(character);
            started = true;
        }

        if (escaped || quote != '\0')
        {
            error = escaped ? "The request ends with an escape character." : "The request contains an unterminated quote.";
            return false;
        }

        if (started)
            tokens.Add(new CommandToken(current.ToString(), protectedPrefix));
        return true;
    }
}