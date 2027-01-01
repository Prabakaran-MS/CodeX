namespace CoreX.Licentara.Issuer.Tests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CoreX.Licentara.Models;
using CoreX.Licentara.Options;
using CoreX.Licentara.Security;
using CoreX.Licentara.Services;
using CoreX.Licentara.Storage;
using Xunit;

public sealed class LicentaraExampleTests
{
    [Fact]
    public async Task WritesAndValidatesEachLicenseWithoutOverwriting()
    {
        string directory = Path.Combine(Path.GetTempPath(), "licentara-example-" + Guid.NewGuid().ToString("N"));
        string[] names = { "1-day", "7-day", "30-day", "1-year", "expired", "not-yet-valid" };
        try
        {
            (int exitCode, string output, string error) = await RunExampleAsync("--output", directory);
            Assert.True(exitCode == 0, error);
            string publicKey = await File.ReadAllTextAsync(Path.Combine(directory, "public.pem"));
            Assert.Contains("PUBLIC KEY", publicKey);
            Assert.DoesNotContain("PRIVATE KEY", publicKey);
            var options = new LicentaraOptions
            {
                Issuer = "example-issuer",
                Audience = "licentara-example",
                Organization = "example-org",
                ProductId = "example-product",
                ClockSkew = TimeSpan.Zero
            };
            options.VerificationKeys.Add(new LicenseVerificationKey("example-key", publicKey));
            var validator = new LicenseValidator(new LicenseSignatureVerifier(options, new SystemClock()), options);

            string[] lines = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(7, lines.Length);
            var scenarios = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (string line in lines.Skip(1))
            {
                string[] columns = line.Split('\t');
                Assert.Equal(6, columns.Length);
                Assert.True(scenarios.TryAdd(columns[0], columns));
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            foreach (string name in names)
            {
                Assert.True(scenarios.TryGetValue(name, out string[]? columns));
                DateTimeOffset start = DateTimeOffset.ParseExact(columns![1], "O", CultureInfo.InvariantCulture);
                DateTimeOffset expiry = DateTimeOffset.ParseExact(columns[2], "O", CultureInfo.InvariantCulture);
                bool active = name != "expired" && name != "not-yet-valid";
                string expectedCode = active ? "valid" : name == "expired" ? "expired" : "not_yet_valid";
                Assert.Equal(expectedCode, columns[3]);
                Assert.Equal(active.ToString(), columns[4]);
                Assert.Equal(active.ToString(), columns[5]);
                if (name == "1-day") Assert.Equal(start.AddDays(1), expiry);
                if (name == "7-day") Assert.Equal(start.AddDays(7), expiry);
                if (name == "30-day") Assert.Equal(start.AddDays(30), expiry);
                if (name == "1-year") Assert.Equal(start.AddYears(1), expiry);
                if (name == "expired") Assert.True(expiry < now);
                if (name == "not-yet-valid") Assert.True(start > now);

                string path = Path.Combine(directory, name + ".license.json");
                using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
                Assert.Equal("CoreX.Licentara", document.RootElement.GetProperty("format").GetString());
                Assert.Equal("JWT", document.RootElement.GetProperty("tokenType").GetString());
                string? token = await new FileLicenseStore(path).LoadAsync();
                Assert.False(string.IsNullOrWhiteSpace(token));
                LicenseValidationResult result = validator.Validate(token!);
                Assert.Equal(expectedCode, result.Code);
                if (active)
                {
                    Assert.Equal(name, result.License!.Plan);
                    Assert.Equal(start, result.License.NotBefore);
                    Assert.Equal(expiry, result.License.ExpiresAt);
                }
            }

            string firstLicense = await File.ReadAllTextAsync(Path.Combine(directory, "1-day.license.json"));
            (exitCode, _, error) = await RunExampleAsync("--output", directory);
            Assert.NotEqual(0, exitCode);
            Assert.Contains("Output already exists", error);
            Assert.Equal(publicKey, await File.ReadAllTextAsync(Path.Combine(directory, "public.pem")));
            Assert.Equal(firstLicense, await File.ReadAllTextAsync(Path.Combine(directory, "1-day.license.json")));
        }
        finally
        {
            foreach (string name in names) File.Delete(Path.Combine(directory, name + ".license.json"));
            File.Delete(Path.Combine(directory, "public.pem"));
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }

    [Fact]
    public async Task RequiresAnOutputDirectory()
    {
        (int exitCode, _, string error) = await RunExampleAsync();
        Assert.NotEqual(0, exitCode);
        Assert.Contains("--output", error);
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunExampleAsync(params string[] args)
    {
        var frameworkDirectory = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        DirectoryInfo? root = frameworkDirectory;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "CodeX.slnx"))) root = root.Parent;
        if (root is null) throw new InvalidOperationException("Repository root not found.");
        string dll = Path.Combine(root.FullName, "examples", "LicentaraExample", "bin", frameworkDirectory.Parent!.Name,
            frameworkDirectory.Name, "CoreX.LicentaraExample.dll");
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add(dll);
        foreach (string arg in args) startInfo.ArgumentList.Add(arg);
        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Example did not start.");
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, await outputTask, await errorTask);
    }
}
