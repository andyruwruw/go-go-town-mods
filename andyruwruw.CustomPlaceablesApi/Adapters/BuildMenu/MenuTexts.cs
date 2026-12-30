using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Core.Localization;
using Core.Utils;

namespace GoGoTownMods.CustomPlaceables.BuildMenu;

/// <summary>
/// The texts this mod shows in the game's menus.
///
/// The game only shows texts it can look up by ID, so each of ours gets an ID of its own, and
/// <see cref="Patches.MenuTextPatches"/> answers when the game looks one up.
/// </summary>
internal sealed class MenuTexts
{
    /// <summary>
    /// Comes before every key in <see cref="Id"/>, so the IDs differ from those of other mods.
    /// </summary>
    private const string KeyPrefix = PluginInfo.Guid + ".";

    /// <summary>
    /// The texts by the ID the game asks for.
    /// </summary>
    private readonly Dictionary<string, string> _texts = new(StringComparer.Ordinal);

    /// <summary>
    /// Makes a game ID from a key, always the same for the same key.
    /// </summary>
    /// <param name="key">A name that is unique within this mod.</param>
    public static UID Id(string key)
    {
        return UID.Create(Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(KeyPrefix + key))).ToLowerInvariant());
    }

    /// <summary>
    /// Returns a text the game can hold like its own. The same text has the same ID on every computer. Only call it
    /// once the game has started.
    /// </summary>
    /// <param name="text">The text to show.</param>
    public LocalizedString Get(string text)
    {
        UID id = Id($"text/{text}");
        _texts[id.ToString()] = text ?? string.Empty;
        return new LocalizedString(id);
    }

    /// <summary>
    /// Returns a text, or another one when it is empty.
    /// </summary>
    /// <param name="shown">The text.</param>
    /// <param name="other">The text to show instead of an empty one.</param>
    public LocalizedString OrElse(
        LocalizedString shown,
        string other
    )
    {
        return shown.IsEmpty ? Get(other) : shown;
    }

    /// <summary>
    /// Looks up one of our own texts, or returns false for every other text of the game.
    /// </summary>
    /// <param name="shown">The text the game is about to show.</param>
    /// <param name="text">The text to show instead.</param>
    public bool TryGet(
        LocalizedString shown,
        out string text
    )
    {
        text = null;

        // Not "!= null", which calls the game's own operator, and that throws for null.
        return shown is not null && _texts.Count > 0 && _texts.TryGetValue(
            shown.GUID.ToString(),
            out text
        );
    }
}
