namespace GoGoTownMods.SaveData;

/// <summary>
/// How the running town was started.
/// </summary>
public enum WorldLoadKind
{
    /// <summary>
    /// A save was loaded, along with the mod data stored with it, if any.
    /// </summary>
    SaveFile,

    /// <summary>
    /// A new town was started, so there is no stored data yet.
    /// </summary>
    NewGame,

    /// <summary>
    /// This machine is a guest in another player's town, so nothing is stored.
    /// </summary>
    MultiplayerJoin,
}
