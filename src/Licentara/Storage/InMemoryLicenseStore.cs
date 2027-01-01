namespace CoreX.Licentara.Storage;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class InMemoryLicenseStore : ILicenseStore
{
    private string? _token;
    public Task<string?> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Volatile.Read(ref _token));
    }
    public Task SaveAsync(string token, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("A token is required.", nameof(token));
        Volatile.Write(ref _token, token);
        return Task.CompletedTask;
    }
}
