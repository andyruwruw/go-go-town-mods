namespace GoGoTownMods.SaveData;

/// <summary>
/// The player's settings from the Mod Menu, for every part of this mod to read.
/// </summary>
internal sealed class SaveDataSettings
{
    /// <summary>
    /// The size in kilobytes above which a mod's saved data causes a warning, unless the player changes it.
    /// </summary>
    public const int DefaultWarnAboveKilobytes = 256;

    /// <summary>
    /// The largest size in kilobytes that can be set for the warning.
    /// </summary>
    public const int MaxWarnAboveKilobytes = 64 * 1024;

    /// <summary>
    /// Number of save copies kept for each town unless the player changes it.
    /// </summary>
    public const int DefaultSaveBackups = 10;

    /// <summary>
    /// The most copies of whole saves a player can choose to keep per town.
    /// </summary>
    public const int MaxSaveBackups = 50;

    /// <summary>
    /// Number of copies of whole saves to keep for each town; 0 makes none.
    /// </summary>
    /// <value>
    /// Copies per town. Defaults to <see cref="DefaultSaveBackups"/>.
    /// </value>
    public int SaveBackups { get; set; } = DefaultSaveBackups;

    /// <summary>
    /// True when companion files are written with line breaks and indentation.
    /// </summary>
    /// <value>
    /// Defaults to <c>false</c>.
    /// </value>
    public bool ReadableFiles { get; set; }

    /// <summary>
    /// True when files that nothing needs any more are deleted at game start.
    /// </summary>
    /// <value>
    /// Defaults to <c>true</c>.
    /// </value>
    public bool CleanUpLeftoverFiles { get; set; } = true;

    /// <summary>
    /// True when every save and load is logged with each mod's data size.
    /// </summary>
    /// <value>
    /// Defaults to <c>false</c>.
    /// </value>
    public bool DetailedLogging { get; set; }

    /// <summary>
    /// True when guests with the same mods see and place objects from those mods in online co-op.
    /// </summary>
    /// <value>
    /// Defaults to <c>true</c>.
    /// </value>
    public bool ShareObjects { get; set; } = true;

    /// <summary>
    /// True when guests who may manage the town can save it as their own.
    /// </summary>
    /// <value>
    /// Defaults to <c>true</c>.
    /// </value>
    public bool LetGuestsImportTown { get; set; } = true;

    /// <summary>
    /// The size in bytes above which a mod's saved data causes a warning in the log, 0 for never.
    /// </summary>
    /// <value>
    /// A size in bytes. Defaults to <see cref="DefaultWarnAboveKilobytes"/>.
    /// </value>
    public int WarnAboveBytes { get; set; } = DefaultWarnAboveKilobytes * 1024;
}
