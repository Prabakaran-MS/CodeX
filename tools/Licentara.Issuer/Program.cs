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

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
            {
                Help();
                return 0;
            }
            if (args.Length < 2) throw new ArgumentException("Provide a command and subcommand. Use --help for usage.");
            var options = Parse(args.Skip(2).ToArray());
            string command = args[0] + " " + args[1];
            switch (command)
            {
                case "key generate":
                    CheckOptions(options, "private", "public");
                    await GenerateKeyCommand.ExecuteAsync(options);
                    return 0;
                case "license create":
                    CheckOptions(options, "license-id", "issuer", "audience", "organization", "product", "plan", "start", "expiry",
                        "entitlements", "max-users", "max-devices", "kid", "key", "out");
                    await CreateLicenseCommand.ExecuteAsync(options);
                    return 0;
                case "license verify":
                case "license inspect":
                case "license export":
                    CheckOptions(options, "license", "public", "kid", "issuer", "audience", "product", "organization", "out");
                    await InspectLicenseCommand.ExecuteAsync(command, options);
                    return 0;
                default:
                    throw new ArgumentException("Unknown command. Use --help for usage.");
            }
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or
            CryptographicException or CoreX.Licentara.Exceptions.LicenseException or FormatException or InvalidOperationException)
        {
            Console.Error.WriteLine("Error: " + exception.Message);
            return 1;
        }
    }

    private static void Help()
    {
        Console.WriteLine(@"CoreX.Licentara.Issuer
  key generate --private <path> --public <path>
  license create --issuer <iss> --audience <aud> --organization <sub> --product <id>
    --plan <plan> --start <ISO date> --expiry <ISO date> --entitlements <comma-separated>
    --max-users <n> --max-devices <n> --kid <id> --key <encrypted PEM> --out <directory>
    [--license-id <guid>]
  license verify|inspect --license <file> --public <PEM> --kid <id>
    --issuer <iss> --audience <aud> --product <id> --organization <sub>
  license export <verification options above> --out <file>

Omit options to enter them interactively. For automation, set LICENTARA_KEY_PASSWORD.
Private keys and license output files are never overwritten.");
    }
}
