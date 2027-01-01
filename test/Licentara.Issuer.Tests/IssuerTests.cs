namespace CoreX.Licentara.Issuer.Tests;

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using CoreX.Licentara.Options;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using CoreX.Licentara.Storage;
using Xunit;

public sealed class IssuerTests
{
    [Fact]
    public async Task GeneratesEncryptedKeysAndVerifiableLicenseWithoutOverwriting()
    {
        string directory = NewDirectory();
        string privatePath = Path.Combine(directory, "private.pem");
        string publicPath = Path.Combine(directory, "public.pem");
        string jwtPath = Path.Combine(directory, "license.jwt");
        string jsonPath = Path.Combine(directory, "license.json");
        string password = Guid.NewGuid().ToString("N");
        try
        {
            await SigningKeyManager.GenerateKeysAsync(privatePath, publicPath, password);
            string encrypted = await File.ReadAllTextAsync(privatePath);
            Assert.Contains("ENCRYPTED PRIVATE KEY", encrypted);
            using RSA rsa = RSA.Create();
            rsa.ImportFromEncryptedPem(encrypted, password);
            Assert.Equal(3072, rsa.KeySize);
            await Assert.ThrowsAsync<IOException>(() => SigningKeyManager.GenerateKeysAsync(privatePath, publicPath, password));
            Assert.Equal(encrypted, await File.ReadAllTextAsync(privatePath));
            var request = Request();
            string token = JwtLicenseSigner.CreateToken(request, encrypted, password, DateTimeOffset.UtcNow);
            await LicenseFileWriter.WriteLicenseAsync(directory, token, request.Id);
            using var wrapper = JsonDocument.Parse(await File.ReadAllTextAsync(jsonPath));
            Assert.Equal("CoreX.Licentara", wrapper.RootElement.GetProperty("format").GetString());
            Assert.Equal(token, wrapper.RootElement.GetProperty("token").GetString());
            Assert.DoesNotContain("PRIVATE KEY", wrapper.RootElement.ToString());
            Assert.Equal(token, await new FileLicenseStore(jsonPath).LoadAsync());
            var options = new LicentaraOptions { Issuer = request.Issuer, Audience = request.Audience, ProductId = request.ProductId, Organization = request.Organization };
            options.VerificationKeys.Add(new LicenseVerificationKey(request.KeyId, await File.ReadAllTextAsync(publicPath)));
            Assert.True(new LicenseValidator(new LicenseSignatureVerifier(options, new SystemClock()), options).Validate(token).IsValid);
            await Assert.ThrowsAsync<IOException>(() => LicenseFileWriter.WriteLicenseAsync(directory, token, request.Id));
            Assert.Equal(token, await File.ReadAllTextAsync(jwtPath));
        }
        finally
        {
            File.Delete(privatePath); File.Delete(publicPath); File.Delete(jwtPath); File.Delete(jsonPath);
            Directory.Delete(directory);
        }
    }

    [Fact]
    public void RejectsInvalidInputBeforeSigning()
    {
        var request = Request();
        Assert.Throws<ArgumentException>(() => JwtLicenseSigner.CreateToken(request with { MaxUsers = -1 }, "unused", "unused", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => JwtLicenseSigner.CreateToken(request with { ExpiresAt = request.NotBefore }, "unused", "unused", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => JwtLicenseSigner.CreateToken(request with { Entitlements = new[] { "a", "a" } }, "unused", "unused", DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task ConsoleGeneratesInspectsVerifiesAndExports()
    {
        string directory = NewDirectory();
        string privatePath = Path.Combine(directory, "private.pem");
        string publicPath = Path.Combine(directory, "public.pem");
        string jwt = Path.Combine(directory, "license.jwt");
        string json = Path.Combine(directory, "license.json");
        string exported = Path.Combine(directory, "exported.json");
        string password = Guid.NewGuid().ToString("N");
        string start = DateTimeOffset.UtcNow.AddMinutes(-1).ToString("O", CultureInfo.InvariantCulture);
        string end = DateTimeOffset.UtcNow.AddDays(1).ToString("O", CultureInfo.InvariantCulture);
        try
        {
            await RunAsync(password, "key", "generate", "--private", privatePath, "--public", publicPath);
            await RunAsync(password, "license", "create", "--issuer", "issuer", "--audience", "audience",
                "--organization", "org", "--product", "product", "--plan", "pro", "--start", start, "--expiry", end,
                "--entitlements", "reports,export", "--max-users", "5", "--max-devices", "2", "--kid", "key-1",
                "--key", privatePath, "--out", directory);
            string[] validation = { "--license", jwt, "--public", publicPath, "--kid", "key-1", "--issuer", "issuer",
                "--audience", "audience", "--product", "product", "--organization", "org" };
            await RunAsync(password, new[] { "license", "verify" }.Concat(validation).ToArray());
            string inspection = await RunAsync(password, new[] { "license", "inspect" }.Concat(validation).ToArray());
            Assert.Contains("\"plan\": \"pro\"", inspection);
            Assert.DoesNotContain(await File.ReadAllTextAsync(jwt), inspection);
            await RunAsync(password, new[] { "license", "export" }.Concat(validation).Concat(new[] { "--out", exported }).ToArray());
            Assert.Equal(await File.ReadAllTextAsync(jwt), await new FileLicenseStore(exported).LoadAsync());
        }
        finally
        {
            File.Delete(privatePath); File.Delete(publicPath); File.Delete(jwt); File.Delete(json); File.Delete(exported);
            Directory.Delete(directory);
        }
    }

    private static LicenseCreationOptions Request() => new(Guid.NewGuid(), "issuer", "audience", "org", "product", "pro",
        DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1), new[] { "reports" }, 5, 2, "key-1");

    private static string NewDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "licentara-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static async Task<string> RunAsync(string password, params string[] arguments)
    {
        var frameworkDirectory = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        DirectoryInfo? root = frameworkDirectory;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "CodeX.slnx"))) root = root.Parent;
        if (root is null) throw new InvalidOperationException("Repository root not found.");
        string dll = Path.Combine(root.FullName, "tools", "Licentara.Issuer", "bin", frameworkDirectory.Parent!.Name,
            frameworkDirectory.Name, "CoreX.Licentara.Issuer.dll");
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["LICENTARA_KEY_PASSWORD"] = password;
        start.ArgumentList.Add(dll);
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        using Process process = Process.Start(start) ?? throw new InvalidOperationException("Issuer did not start.");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        string message = await error;
        Assert.True(process.ExitCode == 0, message);
        return await output;
    }
}
