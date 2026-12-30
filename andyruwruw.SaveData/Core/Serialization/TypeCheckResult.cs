using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// The result of checking a mod's data type. Errors mean it can't be saved, and warnings name members that would lose
/// their data.
/// </summary>
public sealed class TypeCheckResult
{
    /// <summary>
    /// Creates the result of one check.
    /// </summary>
    /// <param name="errors">The reasons the type can't be saved; empty if it can.</param>
    /// <param name="warnings">The members that would lose their data; empty if none.</param>
    internal TypeCheckResult(
        IReadOnlyList<string> errors,
        IReadOnlyList<string> warnings
    )
    {
        Errors = errors;
        Warnings = warnings;
    }

    /// <summary>
    /// The reasons the type can't be saved, each starting with the path to the member.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// Members that are written but would not be read back.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>
    /// True when there are no errors, whatever the warnings.
    /// </summary>
    public bool IsValid => Errors.Count == 0;
}
