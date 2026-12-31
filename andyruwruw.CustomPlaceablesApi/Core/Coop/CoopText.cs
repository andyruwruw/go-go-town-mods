using System.Text.Json;

namespace GoGoTownMods.CustomPlaceables.Core.Coop;

/// <summary>
/// Turns messages between host and guests into bytes and back.
/// </summary>
internal static class CoopText
{
    /// <summary>
    /// Turns a message into bytes.
    /// </summary>
    /// <param name="message">Any object that can be written as JSON.</param>
    public static byte[] Write<T>(T message)
    {
        return JsonSerializer.SerializeToUtf8Bytes(message);
    }

    /// <summary>
    /// Reads a message, or returns null when another version of the mod wrote something else.
    /// </summary>
    /// <param name="data">The bytes.</param>
    public static T Read<T>(byte[] data)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(data);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
