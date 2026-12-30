namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// The reasons a host greets a guest, which decide the chat line players without the mod read.
/// </summary>
internal enum GreetingTopic
{
    /// <summary>
    /// The host's mods add things to build, which the guest can't see or build without the same mods.
    /// </summary>
    Objects,

    /// <summary>
    /// The guest may import the town.
    /// </summary>
    Town,
}
