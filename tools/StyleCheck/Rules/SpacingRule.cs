using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks empty lines: one between members and after a block, never two in a row, and none just inside braces.
/// </summary>
internal sealed class SpacingRule : FileRule
{
    /// <summary>
    /// Finds the lines that need an empty line after them: the last one of a member, and of a block with a statement
    /// after it.
    /// </summary>
    /// <param name="file">The file to check.</param>
    private static IEnumerable<int> Missing(SourceFile file)
    {
        foreach (SyntaxNode node in file.Root.DescendantNodes())
        {
            IReadOnlyList<SyntaxNode> parts = node switch
            {
                BaseNamespaceDeclarationSyntax space => space.Members,
                CompilationUnitSyntax unit => unit.Members,
                TypeDeclarationSyntax type => type.Members,
                BlockSyntax block => block.Statements,
                SwitchSectionSyntax section => section.Statements,
                _ => new List<SyntaxNode>(),
            };
            for (int i = 0; i < parts.Count - 1; i++)
            {
                int line = file.LineOf(parts[i].Span.End);
                if (!file.IsEmpty(line + 1) && NeedsSpace(
                    file,
                    parts[i],
                    parts[i + 1]
                ))
                {
                    yield return line;
                }
            }
        }
    }

    /// <summary>
    /// True when two members or statements need an empty line between them. Short members without a comment, such as
    /// the fields of a test, may stay together.
    /// </summary>
    /// <param name="file">The file they are in.</param>
    /// <param name="first">The first of the two.</param>
    /// <param name="second">The one right after it.</param>
    private static bool NeedsSpace(
        SourceFile file,
        SyntaxNode first,
        SyntaxNode second
    )
    {
        bool isLong = IsLong(
            file,
            first
        );
        if (first is not MemberDeclarationSyntax)
        {
            return isLong && first.GetLastToken().IsKind(SyntaxKind.CloseBraceToken);
        }

        return isLong || IsLong(
            file,
            second
        ) || !second.GetLeadingTrivia().All(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));
    }

    /// <summary>
    /// True when a member or statement is more than one line long.
    /// </summary>
    /// <param name="file">The file it is in.</param>
    /// <param name="node">The member or statement.</param>
    private static bool IsLong(
        SourceFile file,
        SyntaxNode node
    )
    {
        return file.LineOf(node.SpanStart) != file.LineOf(node.Span.End);
    }

    /// <summary>
    /// Finds empty lines after another empty line, after an opening brace, and before a closing one.
    /// </summary>
    /// <param name="file">The file to check.</param>
    private static IEnumerable<int> Extra(SourceFile file)
    {
        for (int line = 1; line < file.Lines.Count - 1; line++)
        {
            if (!file.IsEmpty(line) || IsInsideText(
                file,
                line
            ))
            {
                continue;
            }

            string before = file.Lines[line - 1].ToString().TrimEnd();
            string after = file.Lines[line + 1].ToString().TrimStart();
            if (before.Length == 0 || before.TrimStart() == "{" || after.StartsWith('}'))
            {
                yield return line;
            }
        }
    }

    /// <summary>
    /// True when a line belongs to a string that is written over several lines.
    /// </summary>
    /// <param name="file">The file to check.</param>
    /// <param name="line">The line, counted from 0.</param>
    private static bool IsInsideText(
        SourceFile file,
        int line
    )
    {
        int start = file.Lines[line].Start;
        SyntaxToken token = file.Root.FindToken(start);
        return token.SpanStart < start && token.Span.End > start;
    }

    /// <summary>
    /// Finds empty lines that are missing or too many.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override IEnumerable<Problem> Check(SourceFile file)
    {
        foreach (int line in Missing(file))
        {
            yield return file.ProblemAt(
                line,
                "put an empty line after this one"
            );
        }

        foreach (int line in Extra(file))
        {
            yield return file.ProblemAt(
                line,
                "remove this empty line"
            );
        }
    }

    /// <summary>
    /// Adds the missing empty lines and removes the ones that are too many.
    /// </summary>
    /// <param name="file">The file to correct.</param>
    public override string Fix(SourceFile file)
    {
        HashSet<int> missing = Missing(file).ToHashSet();
        HashSet<int> extra = Extra(file).ToHashSet();
        if (missing.Count == 0 && extra.Count == 0)
        {
            return file.Text;
        }

        var lines = new List<string>();
        for (int line = 0; line < file.Lines.Count; line++)
        {
            if (!extra.Contains(line))
            {
                lines.Add(file.Lines[line].ToString());
            }

            if (missing.Contains(line))
            {
                lines.Add(string.Empty);
            }
        }

        return string.Join(
            '\n',
            lines
        );
    }
}
