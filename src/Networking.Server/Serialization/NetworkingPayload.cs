namespace CoreX.Networking.Server.Serialization;

using System.Text;
using System.Text.Json;

internal static class NetworkingPayload
{
    public static byte[] Serialize(object? payload) => payload switch
    {
        null => Array.Empty<byte>(),
        byte[] bytes => bytes,
        string value => Encoding.UTF8.GetBytes(value),
        _ => JsonSerializer.SerializeToUtf8Bytes(payload)
    };
}
