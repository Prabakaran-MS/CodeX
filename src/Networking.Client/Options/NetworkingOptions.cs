namespace CoreX.Networking.Options;

/// <summary>
/// Defines common networking configuration.
/// </summary>
public sealed class NetworkingOptions
{
    /// <summary>
    /// Gets or sets the default connection timeout.
    /// </summary>
    public TimeSpan ConnectionTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets or sets the default request timeout.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Gets or sets the maximum number of retry attempts.
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Gets or sets whether automatic retries are enabled.
    /// </summary>
    public bool EnableRetry { get; set; } = false;
}