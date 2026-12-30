namespace GoGoTownMods.StyleCheck;

/// <summary>
/// One place that breaks a style rule.
/// </summary>
internal sealed class Problem
{
    /// <summary>
    /// The file or folder, from the repo's root.
    /// </summary>
    private readonly string _path;

    /// <summary>
    /// The line, counted from 1, or 0 for a whole file or folder.
    /// </summary>
    private readonly int _line;

    /// <summary>
    /// The problem in words, with how to correct it.
    /// </summary>
    private readonly string _message;

    /// <summary>
    /// Describes one place that breaks a rule.
    /// </summary>
    /// <param name="path">The file or folder, from the repo's root.</param>
    /// <param name="line">The line, counted from 1, or 0 for a whole file or folder.</param>
    /// <param name="message">What is wrong and how to correct it.</param>
    public Problem(
        string path,
        int line,
        string message
    )
    {
        _path = path;
        _line = line;
        _message = message;
    }

    /// <summary>
    /// Returns the problem in the form editors can turn into a link.
    /// </summary>
    public override string ToString()
    {
        return _line == 0 ? $"{_path}: {_message}" : $"{_path}:{_line}: {_message}";
    }
}
