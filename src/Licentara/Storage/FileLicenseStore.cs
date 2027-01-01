namespace CoreX.Licentara.Storage;

using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Exceptions;

/// <summary>Loads a raw token or a JSON envelope; envelope metadata is never used for validation.</summary>
public sealed class FileLicenseStore : ILicenseStore
{
    private const int MaximumLength = 262144;
    private readonly string _path;

    public FileLicenseStore(string path) =>
        _path = Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? throw new ArgumentException("A path is required.", nameof(path)) : path);

    public async Task<string?> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = OpenForRead();
        if (stream is null) return null;
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        char[] chars = new char[MaximumLength + 1];
        int count = 0;
        while (count < chars.Length)
        {
            int read = await reader.ReadAsync(chars.AsMemory(count), cancellationToken).ConfigureAwait(false);
            if (read == 0) break;
            count += read;
        }
        if (count > MaximumLength) throw new LicenseException("The license file is too large.");
        string text = new string(chars, 0, count).Trim();
        if (text.Length == 0) throw new LicenseException("The license file is empty.");
        if (text[0] != '{') return text;
        try
        {
            using JsonDocument document = JsonDocument.Parse(text);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("token", out JsonElement token) ||
                token.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(token.GetString()))
                throw new LicenseException("The license envelope has no token.");
            return token.GetString();
        }
        catch (JsonException exception)
        {
            throw new LicenseException("The license envelope is invalid JSON.", exception);
        }
    }

    public async Task SaveAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaximumLength)
            throw new ArgumentException("A valid-sized token is required.", nameof(token));
        string directory = Path.GetDirectoryName(_path)!;
        string temporary = Path.Combine(directory, "." + Path.GetFileName(_path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, token, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            File.Move(temporary, _path, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private FileStream? OpenForRead()
    {
        try { return new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
}
