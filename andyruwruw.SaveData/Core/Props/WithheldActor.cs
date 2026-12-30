using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core.Props;

/// <summary>
/// An actor the game wanted to send to a guest who can't know its type yet, with everything needed to send it later.
/// </summary>
internal sealed class WithheldActor
{
    /// <summary>
    /// The actor's ID in the game.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// The key of the mod's type it belongs to, or null once it belongs to none.
    /// </summary>
    public string Type { get; set; }

    /// <summary>
    /// Whether it is something in or on an object of a mod, such as an item, which can be moved somewhere else.
    /// </summary>
    public bool IsPart { get; set; }

    /// <summary>
    /// Whether the game says it is the guest's own player.
    /// </summary>
    public bool IsLocalPlayer { get; set; }

    /// <summary>
    /// Whether the game says its movement is smoothed.
    /// </summary>
    public bool IsInterpolated { get; set; }

    /// <summary>
    /// The numbers of its components.
    /// </summary>
    public SortedSet<int> Components { get; } = new();

    /// <summary>
    /// Its place in the order in which the game wanted to send them.
    /// </summary>
    internal int Order { get; set; }
}
