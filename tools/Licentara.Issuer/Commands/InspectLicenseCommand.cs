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

internal static class InspectLicenseCommand
{
    internal static async Task ExecuteAsync(string command, Dictionary<string, string> options)
    {
        (License license, string token) = await VerifyAsync(options);
        if (command == "license export")
        {
            await LicenseFileWriter.ExportAsync(Required(options, "out"), token, license.Id);
            Console.WriteLine("Verified license exported.");
        }
        else if (command == "license inspect")
        {
            Console.WriteLine(JsonSerializer.Serialize(license, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
        }
        else Console.WriteLine("License is valid.");
    }

    private static async Task<(License License, string Token)> VerifyAsync(Dictionary<string, string> options)
    {
        string token = await new FileLicenseStore(Required(options, "license")).LoadAsync()
            ?? throw new FileNotFoundException("The license file was not found.");
        string publicKey = await File.ReadAllTextAsync(Required(options, "public"));
        var settings = new LicentaraOptions
        {
            Issuer = Required(options, "issuer"),
            Audience = Required(options, "audience"),
            ProductId = Required(options, "product"),
            Organization = Required(options, "organization")
        };
        settings.VerificationKeys.Add(new LicenseVerificationKey(Required(options, "kid"), publicKey));
        var verifier = new LicenseSignatureVerifier(settings, new SystemClock());
        LicenseValidationResult result = new LicenseValidator(verifier, settings).Validate(token);
        return result.IsValid ? (result.License!, token) : throw new InvalidOperationException($"{result.Code}: {result.Message}");
    }
}
