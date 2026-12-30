using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks that every type and member of a mod has a summary, laid out the same way everywhere. Tests need none.
/// </summary>
internal sealed class CommentRule : FileRule
{
    /// <summary>
    /// First words that describe around a thing instead of naming it.
    /// </summary>
    private static readonly string[] VagueOpenings =
    {
        "What ",
        "Where ",
        "Whatever ",
        "See ",
        "Null when ",
        "Called every frame",
    };

    /// <summary>
    /// Returns the lines of a member's comment without their slashes, or none when it has no comment.
    /// </summary>
    /// <param name="member">The type or member.</param>
    private static string[] CommentOf(MemberDeclarationSyntax member)
    {
        return member.GetLeadingTrivia()
            .ToFullString()
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("///"))
            .Select(line => line.Substring(3).Trim())
            .ToArray();
    }

    /// <summary>
    /// Returns the first thing wrong with a member's comment, or null when it is fine.
    /// </summary>
    /// <param name="comment">The lines of the comment without their slashes.</param>
    private static string ProblemWith(string[] comment)
    {
        int start = Array.IndexOf(
            comment,
            "<summary>"
        );
        int end = Array.IndexOf(
            comment,
            "</summary>"
        );
        if (start < 0 || end <= start + 1)
        {
            return comment.Any(line => line.Contains("<summary>"))
                ? "put <summary> and </summary> on their own lines"
                : "add a <summary>";
        }

        if (VagueOpenings.Any(opening => comment[start + 1].StartsWith(opening)))
        {
            return $"say what it is or does instead of \"{comment[start + 1].Split(' ')[0]} ...\"";
        }

        if (comment.Any(line => line.StartsWith("<returns>")))
        {
            return "move what <returns> says into the summary";
        }

        for (int i = 1; i < comment.Length; i++)
        {
            if (comment[i - 1].Length == 0 && comment[i].StartsWith('<') && !comment[i].StartsWith("<see") && !comment[i].StartsWith("<paramref"))
            {
                return "remove the empty /// line before a tag";
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the names of the parameters a member's comment has to describe.
    /// </summary>
    /// <param name="member">The type or member.</param>
    private static IEnumerable<string> ParametersOf(MemberDeclarationSyntax member)
    {
        BaseParameterListSyntax list = member switch
        {
            BaseMethodDeclarationSyntax method => method.ParameterList,
            DelegateDeclarationSyntax type => type.ParameterList,
            IndexerDeclarationSyntax indexer => indexer.ParameterList,
            _ => null,
        };
        return list == null ? Array.Empty<string>() : list.Parameters.Select(parameter => parameter.Identifier.ValueText);
    }

    /// <summary>
    /// True for the files of the mod itself.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override bool AppliesTo(SourceFile file)
    {
        return !file.IsTest;
    }

    /// <summary>
    /// Finds missing summaries and parameters, and comments that are laid out differently.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override IEnumerable<Problem> Check(SourceFile file)
    {
        foreach (MemberDeclarationSyntax member in file.Root.DescendantNodes().OfType<MemberDeclarationSyntax>())
        {
            if (member is BaseNamespaceDeclarationSyntax or GlobalStatementSyntax)
            {
                continue;
            }

            int line = file.LineOf(member.SpanStart);
            string[] comment = CommentOf(member);
            string message = ProblemWith(comment);
            if (message != null)
            {
                yield return file.ProblemAt(
                    line,
                    message
                );
            }

            foreach (string name in ParametersOf(member).Where(name => !comment.Any(text => text.StartsWith($"<param name=\"{name}\">"))))
            {
                yield return file.ProblemAt(
                    line,
                    $"add a <param> for {name}"
                );
            }
        }
    }
}
