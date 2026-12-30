using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData.Core.Serialization;

namespace GoGoTownMods.SaveData;

/// <summary>
/// All the typed saved data mods have opened, one per ID. Checks each data type once when it is first opened, so a type
/// that can't be saved fails while the mod loads instead of at the first save.
/// </summary>
internal sealed class EntryRegistry
{
    /// <summary>
    /// Handles the save lifecycle, serializer, and logging. In the game this is <see cref="Core.SaveLifecycle"/>.
    /// </summary>
    private readonly IEntryHost _host;

    /// <summary>
    /// The open mod saved data by ID, as <see cref="IdFor"/> builds it.
    /// </summary>
    private readonly Dictionary<string, IOpenEntry> _entries = new(StringComparer.Ordinal);

    /// <summary>
    /// Creates an empty registry.
    /// </summary>
    /// <param name="host">Handles the save lifecycle, serializer, and logging.</param>
    public EntryRegistry(IEntryHost host)
    {
        _host = host;
    }

    /// <summary>
    /// Builds the ID saved data is stored under: the mod ID alone, or "modId/key" when there is a key.
    /// </summary>
    /// <param name="modId">The plugin GUID of the mod that owns the data.</param>
    /// <param name="key">The data's key, null or empty for the mod's main data.</param>
    public static string IdFor(
        string modId,
        string key
    )
    {
        return string.IsNullOrEmpty(key) ? modId : modId + "/" + key;
    }

    /// <summary>
    /// Returns the mod ID from an ID made by <see cref="IdFor"/>.
    /// </summary>
    /// <param name="id">The ID of the mod saved data.</param>
    public static string OwnerOf(string id)
    {
        int slash = id.IndexOf('/');
        return slash < 0 ? id : id.Substring(
            0,
            slash
        );
    }

    /// <summary>
    /// Returns the key from an ID made by <see cref="IdFor"/>, or an empty text when it has none.
    /// </summary>
    /// <param name="id">The ID of the mod saved data.</param>
    public static string KeyOf(string id)
    {
        int slash = id.IndexOf('/');
        return slash < 0 ? string.Empty : id.Substring(slash + 1);
    }

    /// <summary>
    /// Number of open pieces of saved data, over all mods.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Returns a mod's typed saved data, opening it if needed. Throws if the type can't be stored, or if the data is
    /// already open with another type.
    /// </summary>
    /// <param name="modId">The plugin GUID of the mod that owns the data.</param>
    /// <param name="key">Names the data when a mod stores more than one, null or empty for the main one.</param>
    /// <param name="options">
    /// The mod's options, or null for the defaults. Ignored when the data is already open.
    /// </param>
    public SaveDataEntry<T> Open<T>(
        string modId,
        string key,
        SaveDataOptions<T> options
    )
    {
        if (string.IsNullOrWhiteSpace(modId))
        {
            throw new ArgumentException(
                "A stable mod id is required; use your plugin GUID.",
                nameof(modId)
            );
        }

        string id = IdFor(
            modId,
            key
        );

        if (_entries.TryGetValue(
            id,
            out IOpenEntry existing
        ))
        {
            if (existing is SaveDataEntry<T> same)
            {
                if (options != null)
                {
                    _host.Log.Warning($"{id} is already open; the options passed now are ignored. Open it with options before fetching or writing it.");
                }

                return same;
            }

            throw new InvalidOperationException($"'{id}' is already open as {existing.ValueType.Name}; open it with the same type, or use another key.");
        }

        if (options != null && options.Version < 1)
        {
            throw new ArgumentException(
                "SaveDataOptions.Version starts at 1.",
                nameof(options)
            );
        }

        TypeCheckResult check = SaveDataTypeCheck.Check(typeof(T));
        if (!check.IsValid)
        {
            throw new ArgumentException($"{typeof(T).Name} can't be stored by SaveData:{Environment.NewLine}" + string.Join(
                Environment.NewLine,
                check.Errors.Select(error => " - " + error)
            ));
        }

        foreach (string warning in check.Warnings)
        {
            _host.Log.Warning($"{id}: {warning}");
        }

        var entry = new SaveDataEntry<T>(
            modId,
            key,
            options,
            _host
        );
        _entries[id] = entry;
        _host.Register(entry);
        return entry;
    }

    /// <summary>
    /// Closes a mod's saved data, so the next save drops it. Returns false if it was not open.
    /// </summary>
    /// <param name="modId">The plugin GUID the data was opened with.</param>
    /// <param name="key">The key the data was opened with, null or empty for the mod's main data.</param>
    public bool Close(
        string modId,
        string key
    )
    {
        string id = IdFor(
            modId,
            key
        );
        if (!_entries.TryGetValue(
            id,
            out IOpenEntry entry
        ))
        {
            return false;
        }

        _entries.Remove(id);
        _host.Unregister(entry);
        return true;
    }
}
