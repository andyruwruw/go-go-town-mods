using System;
using Core.Actors.Types;
using GoGoTownMods.SaveData;

namespace GoGoTownMods.CustomPlaceables.Props;

/// <summary>
/// A prop a mod registered, and whether players can build it now.
/// </summary>
internal sealed class RegisteredProp
{
    /// <summary>
    /// The mod's own condition, or null.
    /// </summary>
    private readonly Func<bool> _isUnlocked;

    /// <summary>
    /// Whether asking the mod failed, which is only logged once.
    /// </summary>
    private bool _hasFailed;

    /// <summary>
    /// Starts with what the mod passed.
    /// </summary>
    /// <param name="key">The mod's GUID, a slash, and the prop's ID.</param>
    /// <param name="isUnlocked">The mod's own condition, or null.</param>
    public RegisteredProp(
        string key,
        Func<bool> isUnlocked
    )
    {
        Key = key;
        _isUnlocked = isUnlocked;
    }

    /// <summary>
    /// The mod and the prop's ID in one text.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The prop as SaveData sees it.
    /// </summary>
    public ModdedProp Registration { get; set; }

    /// <summary>
    /// Whether players can choose it in the running town, as of the last frame.
    /// </summary>
    public bool IsOffered { get; private set; }

    /// <summary>
    /// The game's type for it, or null while the game doesn't have it.
    /// </summary>
    public PropActorType Type => Registration.Type;

    /// <summary>
    /// Finds out whether players can choose it now.
    /// </summary>
    /// <param name="isBought">Whether the town has bought a package with it, or it is in none.</param>
    public void Refresh(bool isBought)
    {
        try
        {
            IsOffered = Registration.CanBePlaced && isBought && _isUnlocked?.Invoke() != false;
        }
        catch (Exception ex)
        {
            IsOffered = false;
            if (!_hasFailed)
            {
                _hasFailed = true;
                Plugin.Logger.LogError($"{Key}: the mod's isUnlocked failed, so it is locked. {ex}");
            }
        }
    }
}
