using System;
using Core.Actors.Types;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Lets mods store saved data with each town, add props that players can place in it, and talk to the same mod on other
/// computers in online co-op.
///
/// <see cref="Open{T}"/> gives your mod its typed saved data. Change the value whenever you like: it is stored with
/// every save, and is back when that save loads.
///
/// <see cref="RegisterProp"/> adds a prop to the game, as a <c>PropActorType</c> like the game's own. Placed ones are
/// ordinary <c>Actor</c>s, but SaveData stores them instead of the game.
///
/// <see cref="OpenChannel"/> sends your mod's own messages between host and guests.
///
/// To use it, reference andyruwruw.SaveData.dll without shipping it, and add [BepInDependency(SaveDataApi.Guid,
/// "&gt;=1.0.0")] to your plugin. Call it from the main thread only.
/// </summary>
public static class SaveDataApi
{
    /// <summary>
    /// SaveData's own plugin GUID, for your [BepInDependency]. Everywhere else here, use your own plugin's GUID.
    /// </summary>
    public const string Guid = PluginInfo.Guid;

    /// <summary>
    /// True once SaveData has loaded (always true for a mod that declares the dependency).
    /// </summary>
    public static bool IsAvailable => Plugin.Service != null;

    /// <summary>
    /// True when mods can take their changes out of saves with <see cref="SaveHoldOut"/>.
    ///
    /// When false, everything your mod adds to a town ends up in the save, so don't add anything vanilla can't handle.
    /// </summary>
    public static bool CanHoldOut => Plugin.Service?.Lifecycle.CanHoldOut == true;

    /// <summary>
    /// Opens your mod's typed saved data. Call it once, from Load or OnLoaded, and keep the result.
    ///
    /// If it is already open, you get the same one again and <paramref name="options"/> are ignored. Throws if
    /// <typeparamref name="T"/> can't be stored, for example because it holds game objects.
    /// </summary>
    /// <param name="modId">Your plugin GUID. The data is stored under it, so never change it.</param>
    /// <param name="key">
    /// Names the data when your mod stores more than one. Leave it out for the main one, and never change it.
    /// </param>
    /// <param name="options">Data version, upgrade of older data, and starting value. Null for the defaults.</param>
    public static SaveDataEntry<T> Open<T>(
        string modId,
        string key = null,
        SaveDataOptions<T> options = null
    )
    {
        return Registry.Open(
            modId,
            key,
            options
        );
    }

    /// <summary>
    /// Returns your mod's saved data for the town being played, opening it if needed.
    /// </summary>
    /// <param name="modId">Your plugin GUID.</param>
    /// <param name="key">The key the data was opened with, or null for your mod's main data.</param>
    public static T Fetch<T>(
        string modId,
        string key = null
    )
    {
        return Open<T>(
            modId,
            key
        ).Value;
    }

    /// <summary>
    /// Returns your mod's saved data like <see cref="Fetch{T}"/>, and whether it came from the loaded save.
    ///
    /// False means the value started as the default: a new game, no stored data, or data that could not be read.
    /// </summary>
    /// <param name="modId">Your plugin GUID.</param>
    /// <param name="value">The data for the town being played, never null.</param>
    /// <param name="key">The key the data was opened with, or null for your mod's main data.</param>
    public static bool TryFetch<T>(
        string modId,
        out T value,
        string key = null
    )
    {
        SaveDataEntry<T> entry = Open<T>(
            modId,
            key
        );
        value = entry.Value;
        return entry.HasSavedData;
    }

    /// <summary>
    /// Replaces your mod's saved data for the town being played, from the next save on.
    /// </summary>
    /// <param name="modId">Your plugin GUID.</param>
    /// <param name="value">The new value, or null to go back to the default.</param>
    /// <param name="key">The key the data was opened with, or null for your mod's main data.</param>
    public static void Write<T>(
        string modId,
        T value,
        string key = null
    )
    {
        Open<T>(
            modId,
            key
        ).Value = value;
    }

    /// <summary>
    /// Closes your mod's saved data, so the next save drops it. Returns false if it was not open.
    /// </summary>
    /// <param name="modId">The plugin GUID the data was opened with.</param>
    /// <param name="key">The key the data was opened with, or null for your mod's main data.</param>
    public static bool Close(
        string modId,
        string key = null
    )
    {
        return Registry.Close(
            modId,
            key
        );
    }

    /// <summary>
    /// Adds a prop to the game, in the same lists as its own. Players can then place it, move it, and delete it like
    /// everything else in the game.
    ///
    /// SaveData stores what players placed next to the save instead of in it, so the town still loads without your
    /// mod. Guests in online co-op see your props when they have your mod too.
    /// </summary>
    /// <param name="modId">Your plugin's GUID.</param>
    /// <param name="id">An ID that no other prop of your mod has, and that never changes.</param>
    /// <param name="create">
    /// Makes the prop's type, once, when the game has loaded its assets. Usually a changed copy of one of the game's.
    /// </param>
    /// <exception cref="ArgumentException">An ID is missing or already used.</exception>
    /// <exception cref="InvalidOperationException">The game has already loaded its assets.</exception>
    public static ModdedProp RegisterProp(
        string modId,
        string id,
        Func<PropActorType> create
    )
    {
        if (string.IsNullOrWhiteSpace(modId) || string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException($"{modId}/{id}: a prop needs your plugin's GUID and an ID that never changes.");
        }

        if (create == null)
        {
            throw new ArgumentNullException(nameof(create));
        }

        if (!IsAvailable)
        {
            throw new InvalidOperationException("SaveData is not loaded. Add [BepInDependency(SaveDataApi.Guid)] to your plugin.");
        }

        if (Plugin.Props == null)
        {
            Plugin.Logger.LogWarning($"{modId}/{id} can't be placed with this version of the game. Objects that are already in a town stay in its mod data.");
            return new ModdedProp(
                modId,
                id,
                create
            );
        }

        return Plugin.Props.Register(
            modId,
            id,
            create
        );
    }

    /// <summary>
    /// Opens your mod's channel between host and guests in online co-op. Call it once, from Load or OnLoaded, and keep
    /// the result. If it is already open, you get the same one again.
    ///
    /// It connects players who both have your mod, and SHARE OBJECTS ONLINE turned on. Needs SaveData 1.2.0, and a prop
    /// from <see cref="RegisterProp"/>, because SaveData only looks for guests when there are props to share.
    /// </summary>
    /// <param name="modId">Your plugin's GUID, the same on every computer.</param>
    public static CoopChannel OpenChannel(string modId)
    {
        return (Plugin.Channels ?? throw new InvalidOperationException("SaveData is not loaded. Add [BepInDependency(SaveDataApi.Guid)] to your plugin.")).Open(modId);
    }

    /// <summary>
    /// The registry of mod typed saved data.
    /// </summary>
    private static EntryRegistry Registry => Plugin.Entries ?? throw new InvalidOperationException("SaveData is not loaded. Add [BepInDependency(SaveDataApi.Guid)] to your plugin.");
}
