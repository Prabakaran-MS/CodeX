namespace CoreX.Licentara.Issuer;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;
using Microsoft.IdentityModel.Tokens;

public static class SigningKeyManager
{
    public static async Task GenerateKeysAsync(string privatePath, string publicPath, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new ArgumentException("The private-key passphrase must contain at least 12 characters.", nameof(password));
        privatePath = Path.GetFullPath(privatePath);
        publicPath = Path.GetFullPath(publicPath);
        if (string.Equals(privatePath, publicPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new ArgumentException("Private and public key paths must differ.");
        using RSA rsa = RSA.Create(3072);
        string privatePem = rsa.ExportEncryptedPkcs8PrivateKeyPem(password.AsSpan(),
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600000));
        string publicPem = rsa.ExportSubjectPublicKeyInfoPem();
        bool privateCreated = false;
        try
        {
            await LicenseFileWriter.WriteNewAsync(privatePath, privatePem, true, cancellationToken).ConfigureAwait(false);
            privateCreated = true;
            await LicenseFileWriter.WriteNewAsync(publicPath, publicPem, false, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            if (privateCreated) File.Delete(privatePath);
            throw;
        }
    }
}
