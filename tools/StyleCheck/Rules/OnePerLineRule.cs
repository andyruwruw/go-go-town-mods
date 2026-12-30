using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace GoGoTownMods.StyleCheck.Rules;

/// <summary>
/// Checks that two or more parameters, arguments, or members of an initializer go one per line, with the closing
/// bracket on its own line.
/// </summary>
internal sealed class OnePerLineRule : FileRule
{
    /// <summary>
    /// The indentation of an item from the line its list starts on.
    /// </summary>
    private const string Step = "    ";

    /// <summary>
    /// True when a node is a list that has to be split over several lines.
    /// </summary>
    /// <param name="node">Any node of a file.</param>
    private static bool IsSplit(SyntaxNode node)
    {
        return node switch
        {
            ParameterListSyntax list => list.Parameters.Count > 1 && list.Parent is not AnonymousFunctionExpressionSyntax,
            ArgumentListSyntax list => list.Arguments.Count > 1 && !IsInsideText(list),
            InitializerExpressionSyntax list => !IsInsideText(list) && IsSplitInitializer(list),
            _ => false,
        };
    }

    /// <summary>
    /// True when an initializer sets two or more members, or when something else about it is split anyway. Lists of
    /// plain values stay as they are.
    /// </summary>
    /// <param name="list">The part between the braces.</param>
    private static bool IsSplitInitializer(InitializerExpressionSyntax list)
    {
        if (list.Expressions.Count == 0 || list.IsKind(SyntaxKind.ComplexElementInitializerExpression))
        {
            return false;
        }

        return (list.IsKind(SyntaxKind.ObjectInitializerExpression) && list.Expressions.Count > 1)
            || list.Parent is ObjectCreationExpressionSyntax { ArgumentList.Arguments.Count: > 1 }
            || list.DescendantNodes().Any(IsSplit);
    }

    /// <summary>
    /// True when a node is inside the braces of an interpolated string, which stays on one line.
    /// </summary>
    /// <param name="node">Any node of a file.</param>
    private static bool IsInsideText(SyntaxNode node)
    {
        return node.Ancestors().Any(ancestor => ancestor is InterpolationSyntax);
    }

    /// <summary>
    /// Returns the parts of a list that go on their own lines.
    /// </summary>
    /// <param name="list">A list for which <see cref="IsSplit"/> is true.</param>
    private static IReadOnlyList<SyntaxNode> ItemsOf(SyntaxNode list)
    {
        return list switch
        {
            ParameterListSyntax parameters => parameters.Parameters,
            ArgumentListSyntax arguments => arguments.Arguments,
            InitializerExpressionSyntax initializer => initializer.Expressions,
            _ => new List<SyntaxNode>(),
        };
    }

    /// <summary>
    /// True when every item, and the closing bracket, is the first thing on its line. For braces, so is the opening
    /// one.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="list">The list to look at.</param>
    private static bool IsLaidOut(
        string text,
        SyntaxNode list
    )
    {
        return IsFirstOnLine(
            text,
            list.GetLastToken().SpanStart
        ) && ItemsOf(list).All(item => IsFirstOnLine(
            text,
            item.SpanStart
        )) && (list is not InitializerExpressionSyntax || IsFirstOnLine(
            text,
            list.SpanStart
        ));
    }

    /// <summary>
    /// True when only spaces come before a position on its line.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="position">The position in the text.</param>
    private static bool IsFirstOnLine(
        string text,
        int position
    )
    {
        return string.IsNullOrWhiteSpace(text[LineStart(
            text,
            position
        )..position]);
    }

    /// <summary>
    /// True when a list has a comment between its items or in front of it.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="list">The list to look at.</param>
    private static bool HasComment(
        string text,
        SyntaxNode list
    )
    {
        IReadOnlyList<SyntaxNode> items = ItemsOf(list);
        var between = new StringBuilder();
        int position = list.GetFirstToken().Span.End;
        foreach (SyntaxNode item in items)
        {
            between.Append(text[position..item.SpanStart]);
            position = item.Span.End;
        }

        between.Append(text[position..list.GetLastToken().SpanStart]);
        between.Append(text[list.GetFirstToken().GetPreviousToken().Span.End..list.SpanStart]);
        return between.ToString().Any(letter => letter != ',' && !char.IsWhiteSpace(letter));
    }

    /// <summary>
    /// Returns the text with one list split over several lines.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="root">The root of the text's syntax tree.</param>
    /// <param name="list">The list to split.</param>
    private static string Split(
        string text,
        SyntaxNode root,
        SyntaxNode list
    )
    {
        bool hasBraces = list is InitializerExpressionSyntax;
        int before = hasBraces ? list.GetFirstToken().GetPreviousToken().Span.End : list.SpanStart;
        string indent = IndentAt(
            text,
            hasBraces ? before - 1 : before
        );
        var result = new StringBuilder(text[..before]);
        result.Append(hasBraces ? $"\n{indent}{{\n" : "(\n");
        IReadOnlyList<SyntaxNode> items = ItemsOf(list);
        for (int i = 0; i < items.Count; i++)
        {
            int shift = indent.Length + Step.Length - IndentAt(
                text,
                items[i].SpanStart
            ).Length;
            result.Append(indent).Append(Step).Append(Shift(
                text,
                root,
                items[i].Span,
                shift
            ));
            result.Append(hasBraces || i < items.Count - 1 ? ",\n" : "\n");
        }

        result.Append(indent).Append(hasBraces ? '}' : ')').Append(text[list.Span.End..]);
        return result.ToString();
    }

    /// <summary>
    /// Returns a part of the text with every line after the first moved sideways. Strings over several lines stay as
    /// they are.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="root">The root of the text's syntax tree.</param>
    /// <param name="span">The part to return.</param>
    /// <param name="shift">The number of columns to move by, negative for left.</param>
    private static string Shift(
        string text,
        SyntaxNode root,
        TextSpan span,
        int shift
    )
    {
        string[] lines = text[span.Start..span.End].Split('\n');
        int position = span.Start + lines[0].Length + 1;
        for (int i = 1; i < lines.Length; i++)
        {
            int length = lines[i].Length;
            SyntaxToken token = root.FindToken(position);
            bool isInsideString = token.SpanStart < position && token.Span.End > position;
            string code = lines[i].TrimStart(' ');
            if (!isInsideString && code.Length > 0)
            {
                lines[i] = new string(
                    ' ',
                    Math.Max(
                        0,
                        length - code.Length + shift
                    )
                ) + code;
            }

            position += length + 1;
        }

        return string.Join(
            '\n',
            lines
        );
    }

    /// <summary>
    /// Finds : base(...) and : this(...) that start on their own line.
    /// </summary>
    /// <param name="root">The root of a file's syntax tree.</param>
    private static IEnumerable<ConstructorInitializerSyntax> LooseInitializers(SyntaxNode root)
    {
        return root.DescendantNodes()
            .OfType<ConstructorInitializerSyntax>()
            .Where(call => call.GetFirstToken().GetPreviousToken().TrailingTrivia.Any(SyntaxKind.EndOfLineTrivia)
                && call.GetLeadingTrivia().All(trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)));
    }

    /// <summary>
    /// Returns the text with every : base(...) and : this(...) moved to the line of the closing parenthesis.
    /// </summary>
    /// <param name="file">The file to correct.</param>
    private static string JoinInitializers(SourceFile file)
    {
        string text = file.Text;
        foreach (ConstructorInitializerSyntax call in LooseInitializers(file.Root).Reverse())
        {
            text = text[..call.GetFirstToken().GetPreviousToken().Span.End] + " " + text[call.SpanStart..];
        }

        return text;
    }

    /// <summary>
    /// Returns the code of a text without its layout, to make sure that a fix changed nothing else. Commas before a
    /// closing brace are left out, because fixing adds them.
    /// </summary>
    /// <param name="text">The text to read.</param>
    private static IEnumerable<string> CodeOf(string text)
    {
        return SourceFile.Parse(text)
            .DescendantTokens()
            .Where(token => !token.IsKind(SyntaxKind.CommaToken) || !token.GetNextToken().IsKind(SyntaxKind.CloseBraceToken))
            .Select(token => token.Text);
    }

    /// <summary>
    /// Returns the spaces at the start of the line a position is on.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="position">The position in the text.</param>
    private static string IndentAt(
        string text,
        int position
    )
    {
        int start = LineStart(
            text,
            position
        );
        int end = start;
        while (end < text.Length && text[end] == ' ')
        {
            end++;
        }

        return text[start..end];
    }

    /// <summary>
    /// Returns the position where the line of another position starts.
    /// </summary>
    /// <param name="text">The file's text.</param>
    /// <param name="position">The position in the text.</param>
    private static int LineStart(
        string text,
        int position
    )
    {
        return position == 0 ? 0 : text.LastIndexOf(
            '\n',
            position - 1
        ) + 1;
    }

    /// <summary>
    /// Finds lists that have to be split, and : base(...) on a line of its own.
    /// </summary>
    /// <param name="file">The file to check.</param>
    public override IEnumerable<Problem> Check(SourceFile file)
    {
        foreach (SyntaxNode list in file.Root.DescendantNodes().Where(IsSplit))
        {
            if (!IsLaidOut(
                file.Text,
                list
            ))
            {
                yield return file.ProblemAt(
                    file.LineOf(list.SpanStart),
                    "put each of these on its own line, and the closing bracket too"
                );
            }
        }

        foreach (ConstructorInitializerSyntax call in LooseInitializers(file.Root))
        {
            yield return file.ProblemAt(
                file.LineOf(call.SpanStart),
                "start this on the line of the closing parenthesis"
            );
        }
    }

    /// <summary>
    /// Splits every list that needs it, outer ones first. Lists with a comment inside are left alone.
    /// </summary>
    /// <param name="file">The file to correct.</param>
    public override string Fix(SourceFile file)
    {
        string text = JoinInitializers(file);
        int done = -1;
        while (true)
        {
            SyntaxNode root = SourceFile.Parse(text);
            SyntaxNode list = root.DescendantNodes()
                .Where(node => node.SpanStart > done && IsSplit(node))
                .OrderBy(node => node.SpanStart)
                .FirstOrDefault();
            if (list == null)
            {
                break;
            }

            done = list.SpanStart;
            if (!IsLaidOut(
                text,
                list
            ) && !HasComment(
                text,
                list
            ))
            {
                text = Split(
                    text,
                    root,
                    list
                );
            }
        }

        return CodeOf(file.Text).SequenceEqual(CodeOf(text)) ? text : file.Text;
    }
}
