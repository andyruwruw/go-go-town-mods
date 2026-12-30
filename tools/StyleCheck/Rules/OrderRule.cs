using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks the order of the members in every type.
/// </summary>
internal sealed class OrderRule : FileRule
{
    /// <summary>
    /// True when a member shares no line with other code.
    /// </summary>
    /// <param name="file">The file it is in.</param>
    /// <param name="member">The member.</param>
    private static bool IsOnOwnLines(
        SourceFile file,
        MemberDeclarationSyntax member
    )
    {
        return file.Text[member.FullSpan.Start - 1] == '\n' && file.Text[member.FullSpan.End - 1] == '\n';
    }

    /// <summary>
    /// Finds the types whose members are out of order. Types with preprocessor lines or with a fixed memory layout stay
    /// as they are.
    /// </summary>
    /// <param name="file">The file to check.</param>
    private static IEnumerable<TypeDeclarationSyntax> Unsorted(SourceFile file)
    {
        return file.Root.DescendantNodes().OfType<TypeDeclarationSyntax>().Where(type =>
            type.Members.Count > 1
            && !type.Members.Any(member => member.ContainsDirectives)
            && !type.AttributeLists.ToString().Contains("StructLayout")
            && type.Members.All(member => IsOnOwnLines(
                file,
                member
            ))
            && !MemberOrder.Sort(type).SequenceEqual(type.Members)
        );
    }

    /// <summary>
    /// Returns the file's text with the members of one type sorted. Comments move with their member.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="type">The type.</param>
    private static string Sort(
        SourceFile file,
        TypeDeclarationSyntax type
    )
    {
        var text = new StringBuilder(file.Text[..type.Members[0].FullSpan.Start]);
        MemberDeclarationSyntax last = null;
        foreach (MemberDeclarationSyntax member in MemberOrder.Sort(type))
        {
            if (last != null && !(IsShort(last) && IsShort(member) && !StartsWithEmptyLine(member)))
            {
                text.Append('\n');
            }

            text.Append(WithoutEmptyStart(member.ToFullString()));
            last = member;
        }

        return text.Append(file.Text[type.Members.Last().FullSpan.End..]).ToString();
    }

    /// <summary>
    /// True for a variable on one line without a comment, such as a field of a test.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool IsShort(MemberDeclarationSyntax member)
    {
        return member is BaseFieldDeclarationSyntax
            && !member.ToString().Contains('\n')
            && member.GetLeadingTrivia().All(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia));
    }

    /// <summary>
    /// True when there is an empty line above a member.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool StartsWithEmptyLine(MemberDeclarationSyntax member)
    {
        string text = member.ToFullString();
        return WithoutEmptyStart(text).Length != text.Length;
    }

    /// <summary>
    /// Removes the empty lines at the start of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    private static string WithoutEmptyStart(string text)
    {
        int newLine = text.IndexOf('\n');
        return newLine >= 0 && string.IsNullOrWhiteSpace(text[..newLine]) ? WithoutEmptyStart(text[(newLine + 1)..]) : text;
    }

    /// <summary>
    /// True when two files have exactly the same lines of code and comments, in any order.
    /// </summary>
    /// <param name="before">The one file.</param>
    /// <param name="after">The other one.</param>
    private static bool HasSameCode(
        SourceFile before,
        SourceFile after
    )
    {
        return Lines(before).SequenceEqual(Lines(after));
    }

    /// <summary>
    /// Returns the lines of a file that aren't empty, in alphabetical order.
    /// </summary>
    /// <param name="file">The file.</param>
    private static IEnumerable<string> Lines(SourceFile file)
    {
        return file.Text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line)).OrderBy(
            line => line,
            System.StringComparer.Ordinal
        );
    }

    /// <summary>
    /// The csproj setting that makes a mod follow this rule.
    /// </summary>
    public override string Setting => "StrictOrder";

    /// <summary>
    /// Finds the first member in each type that is out of order.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override IEnumerable<Problem> Check(SourceFile file)
    {
        foreach (TypeDeclarationSyntax type in Unsorted(file))
        {
            IReadOnlyList<MemberDeclarationSyntax> order = MemberOrder.Sort(type);
            int first = Enumerable.Range(
                0,
                order.Count
            ).First(i => order[i] != type.Members[i]);
            yield return file.ProblemAt(
                file.LineOf(type.Members[first].SpanStart),
                $"{type.Identifier.Text}: {MemberOrder.NameOf(order[first])} comes before {MemberOrder.NameOf(type.Members[first])}"
            );
        }
    }

    /// <summary>
    /// Sorts the members of every type.
    /// </summary>
    /// <param name="file">The file to correct.</param>
    public override string Fix(SourceFile file)
    {
        SourceFile sorted = file;
        // Sorting a type moves the ones after it, so each round reads the file again.
        for (int round = Unsorted(file).Count(); round > 0; round--)
        {
            sorted = sorted.With(Sort(
                sorted,
                Unsorted(sorted).First()
            ));
        }

        return HasSameCode(
            file,
            sorted
        ) ? sorted.Text : file.Text;
    }
}
