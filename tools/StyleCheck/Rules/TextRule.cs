using System.Collections.Generic;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks plain text: no em dashes, and comments no wider than 120 columns.
/// </summary>
internal sealed class TextRule : FileRule
{
    /// <summary>
    /// The most columns a line with a comment may have. Code may be wider, because long texts are not split.
    /// </summary>
    private const int MaxCommentWidth = 120;

    /// <summary>
    /// The character that is not used in this repo, written as its number so this file doesn't contain one.
    /// </summary>
    private const char EmDash = (char)0x2014;

    /// <summary>
    /// Finds em dashes and comments that are too wide.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override IEnumerable<Problem> Check(SourceFile file)
    {
        for (int line = 0; line < file.Lines.Count; line++)
        {
            string text = file.Lines[line].ToString();
            if (text.Contains(EmDash))
            {
                yield return file.ProblemAt(
                    line,
                    "em dash; use a comma, colon, or a new sentence"
                );
            }

            if (text.Length > MaxCommentWidth && text.TrimStart().StartsWith("//"))
            {
                yield return file.ProblemAt(
                    line,
                    $"comment is {text.Length} columns wide; wrap it at {MaxCommentWidth}"
                );
            }
        }
    }
}
