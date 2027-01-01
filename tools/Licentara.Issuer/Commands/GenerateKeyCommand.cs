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

internal static class GenerateKeyCommand
{
    internal static async Task ExecuteAsync(Dictionary<string, string> options)
    {
        await SigningKeyManager.GenerateKeysAsync(Required(options, "private"), Required(options, "public"), ReadPassword(true));
        Console.WriteLine("Encrypted private key and public key created.");
    }
}
