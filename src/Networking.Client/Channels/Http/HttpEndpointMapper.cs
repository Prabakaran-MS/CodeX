namespace CoreX.Networking.Channels.Http;

using System;
using CoreX.Networking.Options;

public sealed class HttpEndpointMapper
{
    private readonly HttpOptions _options;

    public HttpEndpointMapper(HttpOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    public Uri Map(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (Uri.TryCreate(path, UriKind.Absolute, out Uri? absoluteUri))
            return absoluteUri;

        if (_options.BaseAddress is null)
            throw new InvalidOperationException(
                "HTTP BaseAddress is not configured.");

        return new Uri(_options.BaseAddress, path);
    }
}