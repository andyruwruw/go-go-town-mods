using System;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Open mod saved data as <see cref="Core.SaveLifecycle"/> uses it, whatever its data type.
///
/// Only <see cref="SaveDataEntry{T}"/> implements it, without showing these members to mods.
/// </summary>
internal interface IOpenEntry
{
    /// <summary>
    /// The ID the data is stored under: the mod ID, or "modId/key".
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// The data type it was opened with.
    /// </summary>
    public Type ValueType { get; }

    /// <summary>
    /// Takes the mod's changes out of the game for one save.
    /// </summary>
    public SaveHoldOut HoldOut { get; }

    /// <summary>
    /// True when a Saving handler threw during the last save, so some of the mod's changes may still be in the game.
    /// </summary>
    public bool SavingFailed { get; }

    /// <summary>
    /// Raises the Saving event, and returns the text to store or null for none.
    /// </summary>
    public string BeginSave();

    /// <summary>
    /// Raises SaveFailed for everything that went wrong, then the Saved event. Called once the mod's changes are back.
    /// </summary>
    public void EndSave();

    /// <summary>
    /// Tells the mod that its data did not reach the disk, which is only known after <see cref="EndSave"/>.
    /// </summary>
    /// <param name="error">The error.</param>
    public void ReportNotWritten(SaveDataError error);

    /// <summary>
    /// Forgets the town that is about to go away.
    /// </summary>
    public void LeaveWorld();

    /// <summary>
    /// Takes in the data of the town that started, without telling the mod yet.
    /// </summary>
    /// <param name="data">The text stored with the loaded save, or null when there is none.</param>
    /// <param name="kind">Whether the town was loaded from a save, is new, or belongs to another player.</param>
    /// <param name="error">The reason the town's mod data could not be read, or null when it was.</param>
    public void TakeIn(
        string data,
        WorldLoadKind kind,
        SaveDataError error
    );

    /// <summary>
    /// Raises LoadFailed if the data could not be read, then the Loaded event. Called once all mods have their data.
    /// </summary>
    public void RaiseLoaded();
}
