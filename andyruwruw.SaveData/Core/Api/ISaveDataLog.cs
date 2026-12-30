namespace GoGoTownMods.SaveData;

/// <summary>
/// Writes SaveData's messages to the log.
///
/// In the game that is the BepInEx log, through BepInExSaveDataLog, and in the tests a fake.
/// </summary>
internal interface ISaveDataLog
{
    /// <summary>
    /// Reports normal events, such as a mod opening its saved data.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Info(string message);

    /// <summary>
    /// Reports something unusual that did not stop the work at hand.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Warning(string message);

    /// <summary>
    /// Reports a failure, such as data that could not be read or stored.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Error(string message);

    /// <summary>
    /// Reports extra information for troubleshooting.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Detail(string message);
}
