namespace CoreX.LicentaraExample;

using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using CoreX.Licentara.Exceptions;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || args[0] != "--output" || string.IsNullOrWhiteSpace(args[1]))
        {
            Console.Error.WriteLine("Usage: LicentaraExample --output <directory>");
            return 1;
        }

        try
        {
            string directory = Path.GetFullPath(args[1]);
            LicenseScenario[] scenarios = LicenseScenario.CreateAll(DateTimeOffset.UtcNow);
            Directory.CreateDirectory(directory);
            string publicKeyPath = Path.Combine(directory, "public.pem");
            EnsureAvailable(publicKeyPath);
            foreach (LicenseScenario scenario in scenarios)
                EnsureAvailable(Path.Combine(directory, scenario.Name + ".license.json"));

            var issuer = new ExampleLicenseIssuer();
            await issuer.WritePublicKeyAsync(publicKeyPath);
            var validator = await ExampleLicenseValidator.CreateAsync(publicKeyPath);

            Console.WriteLine("Scenario\tStart (UTC)\tExpiry (UTC)\tResult\tReports\tUsers quota");
            bool success = true;
            foreach (LicenseScenario scenario in scenarios)
            {
                string path = Path.Combine(directory, scenario.Name + ".license.json");
                await issuer.IssueAsync(scenario, path);
                ScenarioResult result = await validator.ValidateAsync(path);
                bool expectedAccess = scenario.ExpectedCode == "valid";
                if (result.Validation.Code != scenario.ExpectedCode || result.Validation.IsValid != expectedAccess ||
                    result.Reports != expectedAccess || result.QuotaAllowed != expectedAccess)
                    success = false;
                Console.WriteLine($"{scenario.Name}\t{scenario.Start:O}\t{scenario.Expiry:O}\t{result.Validation.Code}\t{result.Reports}\t{result.QuotaAllowed}");
            }

            if (!success) Console.Error.WriteLine("One or more license scenarios did not produce the expected result.");
            return success ? 0 : 1;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException
            or CryptographicException or LicenseException)
        {
            Console.Error.WriteLine("Error: " + exception.Message);
            return 1;
        }
    }

    private static void EnsureAvailable(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
            throw new IOException($"Output already exists: {path}");
    }
}
