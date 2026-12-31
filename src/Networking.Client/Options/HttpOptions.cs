namespace CoreX.Networking.Options;

using System;

/// <summary>
/// Defines HTTP-specific configuration.
/// </summary>
public sealed class HttpOptions
{
    public Uri? BaseAddress { get; set; }

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(60);

    public int MaxConnectionsPerServer { get; set; } = 100;

    public bool AllowAutoRedirect { get; set; } = true;
}