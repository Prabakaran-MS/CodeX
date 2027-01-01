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

public static class LicenseFileWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static async Task WriteLicenseAsync(string directory, string token, Guid id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || id == Guid.Empty) throw new ArgumentException("A token and license ID are required.");
        string jwtPath = Path.Combine(Path.GetFullPath(directory), "license.jwt");
        string jsonPath = Path.Combine(Path.GetFullPath(directory), "license.json");
        bool jwtCreated = false;
        try
        {
            await WriteNewAsync(jwtPath, token, false, cancellationToken).ConfigureAwait(false);
            jwtCreated = true;
            await ExportAsync(jsonPath, token, id, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            if (jwtCreated) File.Delete(jwtPath);
            throw;
        }
    }

    public static Task ExportAsync(string path, string token, Guid id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || id == Guid.Empty) throw new ArgumentException("A token and license ID are required.");
        var envelope = new LicenseEnvelope("CoreX.Licentara", 1, "JWT", id.ToString("D"), token);
        return WriteNewAsync(path, JsonSerializer.Serialize(envelope, JsonOptions), false, cancellationToken);
    }

    internal static async Task WriteNewAsync(string path, string content, bool secret, CancellationToken cancellationToken)
    {
        var options = new FileStreamOptions { Access = FileAccess.Write, Mode = FileMode.CreateNew, Share = FileShare.None, Options = FileOptions.Asynchronous };
        if (secret && !OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        bool created = false;
        try
        {
            await using var stream = new FileStream(path, options);
            created = true;
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
            await writer.WriteAsync(content.AsMemory(), cancellationToken).ConfigureAwait(false);
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            if (created) File.Delete(path);
            throw;
        }
    }
}
