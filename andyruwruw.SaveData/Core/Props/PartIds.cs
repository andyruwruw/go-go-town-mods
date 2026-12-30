using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Props;

/// <summary>
/// Gives the parts the game makes along with a stored object the IDs they had before.
///
/// Mods and the game's own components refer to parts by ID, for example to the storage of a building.
/// </summary>
internal sealed class PartIds
{
    /// <summary>
    /// Stands for "the game picks one", as in the game's own methods.
    /// </summary>
    public const int Any = -1;

    /// <summary>
    /// The stored parts that have not been made yet, in the order the game makes them.
    /// </summary>
    private readonly List<ActorRecord> _parts;

    /// <summary>
    /// Starts with all parts of an object, and the parts of those.
    /// </summary>
    /// <param name="record">The stored object.</param>
    public PartIds(ActorRecord record)
    {
        _parts = PartsOf(record).ToList();
    }

    /// <summary>
    /// Lists the parts of an object, each followed by its own parts.
    /// </summary>
    /// <param name="record">The stored object.</param>
    private static IEnumerable<ActorRecord> PartsOf(ActorRecord record)
    {
        return record.Parts.SelectMany(part => PartsOf(part).Prepend(part));
    }

    /// <summary>
    /// Returns the old ID of the next part of a type, or <see cref="Any"/> when there is none or something else has it.
    /// </summary>
    /// <param name="type">The GUID of the part's type.</param>
    /// <param name="isTaken">Tells whether an ID is in use.</param>
    public int Take(
        string type,
        Func<int, bool> isTaken
    )
    {
        ActorRecord part = _parts.Find(part => part.Type == type);
        if (part == null)
        {
            return Any;
        }

        _parts.Remove(part);
        return isTaken(part.Actor) ? Any : part.Actor;
    }
}
