using System.IO;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GoGoTownMods.StyleCheck;

/// <summary>
/// One C# file of a mod or its tests, as text and as a syntax tree.
/// </summary>
internal sealed class SourceFile
{
    /// <summary>
    /// The file's path on disk.
    /// </summary>
    private readonly string _path;

    /// <summary>
    /// Reads a file.
    /// </summary>
    /// <param name="path">The file's path on disk.</param>
    /// <param name="name">The file's path from the repo's root.</param>
    /// <param name="isTest">True for a file of the mod's tests.</param>
    public SourceFile(
        string path,
        string name,
        bool isTest
    ) : this(
        path,
        name,
        isTest,
        File.ReadAllText(path).Replace(
            "\r\n",
            "\n"
        )
    )
    {
    }

    /// <summary>
    /// Creates a file with a text that may differ from the one on disk.
    /// </summary>
    /// <param name="path">The file's path on disk.</param>
    /// <param name="name">The file's path from the repo's root.</param>
    /// <param name="isTest">True for a file of the mod's tests.</param>
    /// <param name="text">The text, with \n at the end of each line.</param>
    private SourceFile(
        string path,
        string name,
        bool isTest,
        string text
    )
    {
        _path = path;
        Name = name;
        IsTest = isTest;
        Text = text;
        Root = Parse(text);
        Lines = SourceText.From(text).Lines;
    }

    /// <summary>
    /// Turns C# code into a syntax tree.
    /// </summary>
    /// <param name="text">The code.</param>
    public static SyntaxNode Parse(string text)
    {
        return CSharpSyntaxTree.ParseText(
            text,
            new CSharpParseOptions(LanguageVersion.Latest)
        ).GetRoot();
    }

    /// <summary>
    /// The file's path from the repo's root.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// True for a file of the mod's tests, which need no summaries.
    /// </summary>
    public bool IsTest { get; }

    /// <summary>
    /// The text, with \n at the end of each line.
    /// </summary>
    public string Text { get; }

    /// <summary>
    /// The root of the syntax tree.
    /// </summary>
    public SyntaxNode Root { get; }

    /// <summary>
    /// The lines of the text, counted from 0.
    /// </summary>
    public TextLineCollection Lines { get; }

    /// <summary>
    /// Returns the same file with another text.
    /// </summary>
    /// <param name="text">The new text.</param>
    public SourceFile With(string text)
    {
        return new SourceFile(
            _path,
            Name,
            IsTest,
            text
        );
    }

    /// <summary>
    /// Returns the line, counted from 0, that a position in the text is on.
    /// </summary>
    /// <param name="position">The position in the text.</param>
    public int LineOf(int position)
    {
        return Lines.GetLineFromPosition(position).LineNumber;
    }

    /// <summary>
    /// True when a line is empty or has only spaces.
    /// </summary>
    /// <param name="line">The line, counted from 0.</param>
    public bool IsEmpty(int line)
    {
        return string.IsNullOrWhiteSpace(Lines[line].ToString());
    }

    /// <summary>
    /// Describes a problem in this file.
    /// </summary>
    /// <param name="line">The line, counted from 0.</param>
    /// <param name="message">What is wrong and how to correct it.</param>
    public Problem ProblemAt(
        int line,
        string message
    )
    {
        return new Problem(
            Name,
            line + 1,
            message
        );
    }

    /// <summary>
    /// Writes a new text to disk with Windows line endings, or returns false when nothing changed.
    /// </summary>
    /// <param name="text">The new text.</param>
    public bool Save(string text)
    {
        if (text == Text)
        {
            return false;
        }

        File.WriteAllText(
            _path,
            text.Replace(
                "\n",
                "\r\n"
            ),
            new UTF8Encoding(false)
        );
        return true;
    }
}
