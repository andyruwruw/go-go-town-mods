using System;

namespace GoGoTownMods.SaveData.Core;

/// <summary>
/// Turns exceptions into text for the log. Never throws, even when a mod's exception can't be printed.
/// </summary>
internal static class ExceptionText
{
    /// <summary>
    /// Turns an exception into text for the log, or only its type name when it can't be printed.
    /// </summary>
    /// <param name="ex">The exception to describe; when it can't be printed, only its type name is returned.</param>
    public static string Of(Exception ex)
    {
        try
        {
            return ex.ToString();
        }
        catch (Exception)
        {
            return ex.GetType().FullName;
        }
    }
}
