namespace CoreX.Networking.Options;

/// <summary>
/// Defines gRPC-specific configuration.
/// </summary>
public sealed class GrpcOptions
{
    /// <summary>
    /// Gets or sets the gRPC server address.
    /// </summary>
    public Uri? Address { get; set; }

    /// <summary>
    /// Gets or sets the maximum receive message size in bytes.
    /// </summary>
    public int? MaxReceiveMessageSize { get; set; }

    /// <summary>
    /// Gets or sets the maximum send message size in bytes.
    /// </summary>
    public int? MaxSendMessageSize { get; set; }

    /// <summary>
    /// Gets or sets whether the gRPC channel supports multiple HTTP/2 connections.
    /// </summary>
    public bool EnableMultipleHttp2Connections { get; set; } = false;
}