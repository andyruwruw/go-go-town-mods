using System.Collections.Generic;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Base class for the style rules that look at one C# file at a time.
/// </summary>
internal abstract class FileRule
{
    /// <summary>
    /// The csproj setting that makes a mod follow the rule.
    /// </summary>
    public virtual string Setting => ModSource.StyleSetting;

    /// <summary>
    /// Finds every place in a file that breaks the rule.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public abstract IEnumerable<Problem> Check(SourceFile file);

    /// <summary>
    /// True when the rule counts for a file.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public virtual bool AppliesTo(SourceFile file)
    {
        return true;
    }

    /// <summary>
    /// Returns the file's text with the problems corrected, or unchanged when the rule can't do that.
    /// </summary>
    /// <param name="file">The file to correct.</param>
    public virtual string Fix(SourceFile file)
    {
        return file.Text;
    }
}
