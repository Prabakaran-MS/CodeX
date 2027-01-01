namespace CoreX.LicentaraExample;

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CoreX.Licentara.Issuer;

internal sealed class ExampleLicenseIssuer
{
    private readonly string _password;
    private readonly string _privateKey;
    private readonly string _publicKey;

    internal ExampleLicenseIssuer()
    {
        using RSA rsa = RSA.Create(3072);
        _password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        _privateKey = rsa.ExportEncryptedPkcs8PrivateKeyPem(_password.AsSpan(),
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 100000));
        _publicKey = rsa.ExportSubjectPublicKeyInfoPem();
    }

    internal async Task WritePublicKeyAsync(string path)
    {
        bool created = false;
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            created = true;
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteAsync(_publicKey);
        }
        catch
        {
            if (created) File.Delete(path);
            throw;
        }
    }

    internal Task IssueAsync(LicenseScenario scenario, string path)
    {
        var request = new LicenseCreationOptions(Guid.NewGuid(), ExampleLicenseSettings.Issuer,
            ExampleLicenseSettings.Audience, ExampleLicenseSettings.Organization, ExampleLicenseSettings.Product,
            scenario.Name, scenario.Start, scenario.Expiry, new[] { "reports" }, 1, 1, ExampleLicenseSettings.KeyId);
        string token = JwtLicenseSigner.CreateToken(request, _privateKey, _password, scenario.IssuedAt);
        return LicenseFileWriter.ExportAsync(path, token, request.Id);
    }
}
