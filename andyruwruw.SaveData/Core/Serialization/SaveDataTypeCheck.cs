using System;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Checks whether a mod's data type can be saved when the mod opens it, so the author sees the problem at startup
/// instead of losing data later.
/// </summary>
public static class SaveDataTypeCheck
{
    /// <summary>
    /// Checks a type and everything it contains, and returns the problems.
    /// </summary>
    /// <param name="type">The type a mod wants to store.</param>
    public static TypeCheckResult Check(Type type)
    {
        if (type == null)
        {
            throw new ArgumentNullException(nameof(type));
        }

        var walker = new TypeGraphWalker();
        walker.Visit(
            type,
            TypeNames.Display(type)
        );
        return new TypeCheckResult(
            walker.Errors,
            walker.Warnings
        );
    }
}
