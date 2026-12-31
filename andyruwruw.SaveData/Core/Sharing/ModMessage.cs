namespace GoGoTownMods.SaveData.Core.Sharing;

/// <summary>
/// A message of another mod, sent through its <see cref="CoopChannel"/>.
/// </summary>
internal sealed class ModMessage
{
    /// <summary>
    /// The plugin GUID of the mod.
    /// </summary>
    public string Mod { get; set; }

    /// <summary>
    /// The message, which only that mod can read.
    /// </summary>
    public byte[] Data { get; set; }
}
