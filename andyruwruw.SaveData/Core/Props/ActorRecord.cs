using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Props;

/// <summary>
/// One placed object of a mod, as stored in SaveData's file next to the save. Its parts and items are records too.
/// </summary>
internal sealed class ActorRecord
{
    /// <summary>
    /// The actor's ID in the game, which other mod data can use as a key.
    /// </summary>
    public int Actor { get; set; }

    /// <summary>
    /// The ID its type was registered with, unique within the mod. For a part or an item, the GUID of its type.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// The GUID of the game's construction site it still is, or null once it is built.
    /// </summary>
    public string Site { get; set; }

    /// <summary>
    /// The GUID of the level it stands on.
    /// </summary>
    public string Level { get; set; }

    /// <summary>
    /// The column of the cell it stands on.
    /// </summary>
    public int X { get; set; }

    /// <summary>
    /// The row of the cell it stands on.
    /// </summary>
    public int Y { get; set; }

    /// <summary>
    /// Its rotation in degrees: 0, 90, 180, or 270. For decor docked on an object, relative to that object.
    /// </summary>
    public int Rotation { get; set; }

    /// <summary>
    /// Which of its type's visuals it shows.
    /// </summary>
    public int Variation { get; set; }

    /// <summary>
    /// The game's version number for the format of <see cref="Components"/>.
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// The state of its modules, such as how far a machine is, by component type, in the game's own format as Base64.
    /// </summary>
    public Dictionary<string, string> Components { get; set; } = new();

    /// <summary>
    /// The parts the game makes along with it, in the game's order, and the decor players docked on it.
    /// </summary>
    public List<ActorRecord> Parts { get; set; } = new();

    /// <summary>
    /// The items in its storage or docked on it, which are actors of their own.
    /// </summary>
    public List<ActorRecord> Items { get; set; } = new();

    /// <summary>
    /// The actor IDs of those <see cref="Items"/> that are in its storage, in the storage's order.
    /// </summary>
    public List<int> Stored { get; set; } = new();

    /// <summary>
    /// Returns this record and those of all its parts and items, however deep.
    /// </summary>
    public IEnumerable<ActorRecord> WithContents()
    {
        return Parts.Concat(Items).SelectMany(child => child.WithContents()).Prepend(this);
    }
}
