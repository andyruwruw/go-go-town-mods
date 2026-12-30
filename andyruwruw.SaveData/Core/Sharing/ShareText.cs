using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// Cuts messages between host and guest into short pieces of text and puts them back together, because they travel
/// inside a game command meant for names.
///
/// The first character of a piece says whether more follow. A message starts with its length, so one that lost a piece
/// is skipped and sent again.
/// </summary>
internal sealed class ShareText
{
    /// <summary>
    /// The most characters in one piece.
    /// </summary>
    public const int PieceLength = 200;

    /// <summary>
    /// The first character of a piece that is not the last one.
    /// </summary>
    private const char More = '+';

    /// <summary>
    /// The first character of the piece that completes a message.
    /// </summary>
    private const char Last = '.';

    /// <summary>
    /// The most characters kept of one message, so that a broken sender can't fill the memory.
    /// </summary>
    private const int MaxLength = 64 * 1024;

    /// <summary>
    /// The part of the current message that has arrived.
    /// </summary>
    private readonly StringBuilder _text = new();

    /// <summary>
    /// Turns a message into pieces, to be sent in this order.
    /// </summary>
    /// <param name="message">The message: any object that can be written as JSON.</param>
    public static List<string> Write<T>(T message)
    {
        string json = JsonSerializer.Serialize(message);
        string text = json.Length.ToString(CultureInfo.InvariantCulture) + " " + json;
        var pieces = new List<string>();
        for (int start = 0; start < text.Length; start += PieceLength - 1)
        {
            int length = Math.Min(
                PieceLength - 1,
                text.Length - start
            );
            pieces.Add((start + length == text.Length ? Last : More) + text.Substring(
                start,
                length
            ));
        }

        return pieces;
    }

    /// <summary>
    /// Reads a whole message, or returns null when it is damaged.
    /// </summary>
    /// <param name="text">The length, a space, and the JSON.</param>
    private static T Parse<T>(string text)
        where T : class
    {
        int space = text.IndexOf(' ');
        if (space < 1
            || !int.TryParse(
                text.AsSpan(
                    0,
                    space
                ),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int length
            )
            || length != text.Length - space - 1)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(text.AsSpan(space + 1));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Takes in one piece, and returns the message it completes or null.
    /// </summary>
    /// <param name="piece">A piece as it arrived.</param>
    public T Read<T>(string piece)
        where T : class
    {
        if (string.IsNullOrEmpty(piece) || (piece[0] != More && piece[0] != Last))
        {
            return null;
        }

        if (_text.Length <= MaxLength)
        {
            _text.Append(
                piece,
                1,
                piece.Length - 1
            );
        }

        if (piece[0] == More)
        {
            return null;
        }

        string text = _text.ToString();
        _text.Clear();
        return Parse<T>(text);
    }
}
