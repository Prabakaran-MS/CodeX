namespace CoreX.Licentara.Issuer;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using CoreX.Licentara.Storage;

using static CoreX.Licentara.Issuer.CommandLineOptions;

internal static class CommandLineOptions
{
    internal static Dictionary<string, string> Parse(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || args[i].Length == 2 || i + 1 >= args.Length ||
                args[i + 1].StartsWith("--", StringComparison.Ordinal) || !result.TryAdd(args[i][2..], args[++i]))
                throw new ArgumentException("Options must be unique --name value pairs.");
        }
        return result;
    }

    internal static void CheckOptions(Dictionary<string, string> options, params string[] allowed)
    {
        foreach (string key in options.Keys)
            if (!allowed.Contains(key, StringComparer.Ordinal)) throw new ArgumentException($"Unknown option '--{key}'.");
    }

    internal static string Required(Dictionary<string, string> options, string name)
    {
        string value = Optional(options, name, "");
        return !string.IsNullOrWhiteSpace(value) ? value : throw new ArgumentException($"Option --{name} is required.");
    }

    internal static string Optional(Dictionary<string, string> options, string name, string defaultValue)
    {
        if (options.TryGetValue(name, out string? value)) return value;
        if (options.Count != 0 || Console.IsInputRedirected) return defaultValue;
        Console.Write($"{name} [{defaultValue}]: ");
        string? input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? defaultValue : input.Trim();
    }

    internal static DateTimeOffset ParseDate(string value) =>
        DateTimeOffset.TryParseExact(value, new[] { "yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK" },
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var result)
            ? result : throw new ArgumentException("Dates must be valid ISO-8601 dates or timestamps.");

    internal static long ParseQuota(string value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long result) && result >= 0
            ? result : throw new ArgumentException("Quotas must be non-negative integers.");

    internal static string ReadPassword(bool confirm)
    {
        string? environment = Environment.GetEnvironmentVariable("LICENTARA_KEY_PASSWORD");
        if (!string.IsNullOrEmpty(environment)) return environment;
        if (Console.IsInputRedirected) throw new InvalidOperationException("Set LICENTARA_KEY_PASSWORD for non-interactive use.");
        string password = ReadSecret("Private-key passphrase: ");
        if (confirm && !string.Equals(password, ReadSecret("Confirm passphrase: "), StringComparison.Ordinal))
            throw new ArgumentException("Passphrases do not match.");
        return password;
    }

    internal static string ReadSecret(string prompt)
    {
        Console.Write(prompt);
        var value = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
            if (key.Key == ConsoleKey.Backspace && value.Length > 0) value.Length--;
            else if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
    }
}
