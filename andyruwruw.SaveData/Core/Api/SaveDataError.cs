using System;

namespace GoGoTownMods.SaveData;

/// <summary>
/// An error while a mod's saved data was loaded or saved, passed to <see cref="SaveDataEntry{T}.LoadFailed"/> or
/// <see cref="SaveDataEntry{T}.SaveFailed"/>. SaveData has already logged it.
/// </summary>
public sealed class SaveDataError
{
    /// <summary>
    /// Describes an error.
    /// </summary>
    /// <param name="problem">The kind of error.</param>
    /// <param name="message">The error in one sentence, without the mod's name.</param>
    /// <param name="exception">The exception behind it, or null.</param>
    internal SaveDataError(
        SaveDataProblem problem,
        string message,
        Exception exception = null
    )
    {
        Problem = problem;
        Message = message;
        Exception = exception;
    }

    /// <summary>
    /// The kind of error, to decide how to react.
    /// </summary>
    public SaveDataProblem Problem { get; }

    /// <summary>
    /// The error in one sentence, in English.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// The exception behind the error, or null when there is none.
    /// </summary>
    public Exception Exception { get; }

    /// <summary>
    /// Returns the message.
    /// </summary>
    public override string ToString()
    {
        return Message;
    }
}
