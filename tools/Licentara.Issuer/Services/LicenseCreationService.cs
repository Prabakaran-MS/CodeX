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

internal static class LicenseCreationService
{
    internal static async Task CreateAsync(LicenseCreationOptions request, string encryptedKey, string password, string directory)
    {
        string token = JwtLicenseSigner.CreateToken(request, encryptedKey, password, DateTimeOffset.UtcNow);
        await LicenseFileWriter.WriteLicenseAsync(directory, token, request.Id);
    }
}
