using System;
using System.Globalization;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// The chat line a host sends to a player who joins, when this mod has something to offer them.
///
/// Its tag tells a guest with the mod that the host has it too. Players without the mod read what they are missing.
/// </summary>
internal static class ShareGreeting
{
    /// <summary>
    /// The version of the messages between host and guest, raised when older versions could no longer understand them.
    /// </summary>
    public const int Protocol = 1;

    /// <summary>
    /// The start of every greeting, up to the protocol number.
    /// </summary>
    private const string TagStart = "[SaveData ";

    /// <summary>
    /// The character after the protocol number.
    /// </summary>
    private const char TagEnd = ']';

    /// <summary>
    /// The chat lines for a host whose mods add things to build, most helpful first.
    /// </summary>
    private static readonly string[] ObjectNotes =
    {
        "The host has mods with new things to build. To see and build them, use the same mods. You can play without.",
        "The host has mods with new things to build. You can play without.",
    };

    /// <summary>
    /// The chat lines for a guest who may import the town, most helpful first.
    /// </summary>
    private static readonly string[] TownNotes =
    {
        "The host lets you save this town as your own. To do that, get the SaveData mod too. You can play without.",
        "With the SaveData mod you can save this town as your own.",
    };

    /// <summary>
    /// Returns the most helpful line that fits in a chat message.
    /// </summary>
    /// <param name="topic">The reason for the greeting.</param>
    /// <param name="maxLength">The game's limit for a chat message.</param>
    public static string Write(
        GreetingTopic topic,
        int maxLength
    )
    {
        string tag = TagStart + Protocol.ToString(CultureInfo.InvariantCulture) + TagEnd;
        return NotesAbout(topic).Select(note => $"{tag} {note}").FirstOrDefault(line => line.Length <= maxLength) ?? tag;
    }

    /// <summary>
    /// Recognizes a greeting by its tag, or returns false for everything else players write.
    /// </summary>
    /// <param name="line">Any chat line.</param>
    /// <param name="protocol">The host's <see cref="Protocol"/>.</param>
    public static bool TryRead(
        string line,
        out int protocol
    )
    {
        protocol = 0;
        if (line == null || !line.StartsWith(
            TagStart,
            StringComparison.Ordinal
        ))
        {
            return false;
        }

        int end = line.IndexOf(
            TagEnd,
            TagStart.Length
        );
        return end > 0 && int.TryParse(
            line.AsSpan(
                TagStart.Length,
                end - TagStart.Length
            ),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out protocol
        );
    }

    /// <summary>
    /// Returns the texts for one topic, the longest and most helpful first.
    /// </summary>
    /// <param name="topic">The reason for the greeting.</param>
    private static string[] NotesAbout(GreetingTopic topic)
    {
        return topic == GreetingTopic.Objects ? ObjectNotes : TownNotes;
    }
}
