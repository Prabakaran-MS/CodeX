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

internal static class CreateLicenseCommand
{
    internal static async Task ExecuteAsync(Dictionary<string, string> options)
    {
        string idText = Optional(options, "license-id", "");
        Guid id = string.IsNullOrWhiteSpace(idText) ? Guid.NewGuid() : Guid.Parse(idText);
        string issuer = Required(options, "issuer");
        string audience = Required(options, "audience");
        string organization = Required(options, "organization");
        string product = Required(options, "product");
        string plan = Required(options, "plan");
        DateTimeOffset start = ParseDate(Required(options, "start"));
        DateTimeOffset expiry = ParseDate(Required(options, "expiry"));
        string[] entitlements = Optional(options, "entitlements", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        long users = ParseQuota(Required(options, "max-users"));
        long devices = ParseQuota(Required(options, "max-devices"));
        string kid = Required(options, "kid");
        string keyPath = Required(options, "key");
        string directory = Required(options, "out");
        var request = new LicenseCreationOptions(id, issuer, audience, organization, product, plan, start, expiry, entitlements, users, devices, kid);
        string encryptedKey = await File.ReadAllTextAsync(keyPath);
        await LicenseCreationService.CreateAsync(request, encryptedKey, ReadPassword(false), directory);
        Console.WriteLine($"Created license {id:D}.");
    }
}
