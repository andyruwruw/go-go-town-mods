using System;
using BepInEx.Logging;

namespace GoGoTownMods.SaveData;

/// <summary>
/// Writes SaveData's messages to the BepInEx log. Never throws, because that would interrupt a save.
/// </summary>
internal sealed class BepInExSaveDataLog : ISaveDataLog
{
    /// <summary>
    /// The BepInEx log of this plugin.
    /// </summary>
    private readonly ManualLogSource _log;

    /// <summary>
    /// The player's settings, for detailed logging.
    /// </summary>
    private readonly SaveDataSettings _settings;

    /// <summary>
    /// Creates the log on top of the plugin's own BepInEx log.
    /// </summary>
    /// <param name="log">The BepInEx log of this plugin.</param>
    /// <param name="settings">The player's settings, for detailed logging.</param>
    public BepInExSaveDataLog(
        ManualLogSource log,
        SaveDataSettings settings
    )
    {
        _log = log;
        _settings = settings;
    }

    /// <summary>
    /// Logs something that is worth knowing but needs no action.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Info(string message)
    {
        Write(
            LogLevel.Info,
            message
        );
    }

    /// <summary>
    /// Logs something the player or a mod author should look at.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Warning(string message)
    {
        Write(
            LogLevel.Warning,
            message
        );
    }

    /// <summary>
    /// Logs something that failed.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Error(string message)
    {
        Write(
            LogLevel.Error,
            message
        );
    }

    /// <summary>
    /// Logs a detail for troubleshooting, only while detailed logging is on.
    /// </summary>
    /// <param name="message">The text to log.</param>
    public void Detail(string message)
    {
        if (_settings.DetailedLogging)
        {
            Write(
                LogLevel.Info,
                message
            );
        }
    }

    /// <summary>
    /// Passes a message on to BepInEx and ignores any exception from that.
    /// </summary>
    /// <param name="level">The BepInEx level of the message, such as Warning.</param>
    /// <param name="message">The text to log.</param>
    private void Write(
        LogLevel level,
        string message
    )
    {
        try
        {
            _log.Log(
                level,
                message
            );
        }
        catch (Exception)
        {
        }
    }
}
