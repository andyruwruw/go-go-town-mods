using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GoGoTownMods.StyleCheck;

/// <summary>
/// Sorts the members of a type: variables, constructors, functions, and in each group the simple ones first.
/// </summary>
internal static class MemberOrder
{
    /// <summary>
    /// The group of constants and static variables, which comes first.
    /// </summary>
    private const int StaticVariables = 0;

    /// <summary>
    /// The group of constructors, after all variables.
    /// </summary>
    private const int Constructors = 3;

    /// <summary>
    /// The group of static functions, before all others.
    /// </summary>
    private const int StaticFunctions = 4;

    /// <summary>
    /// The group of nested types, which comes last.
    /// </summary>
    private const int NestedTypes = 7;

    /// <summary>
    /// Names that say what an object is, such as Id, Key, ModId, and _name.
    /// </summary>
    private static readonly Regex Identity = new(
        "^_?(mod)?(id|guid|key|name)$",
        RegexOptions.IgnoreCase
    );

    /// <summary>
    /// Returns the members of a type in the order they should have.
    /// </summary>
    /// <param name="type">The class, struct, or interface.</param>
    public static IReadOnlyList<MemberDeclarationSyntax> Sort(TypeDeclarationSyntax type)
    {
        return KeepInitializers(
            type,
            type.Members
                .OrderBy(GroupOf)
                .ThenBy(member => IsPublic(member) || !IsSplitByAccess(member) ? 0 : 1)
                .ThenBy(member => IsIdentity(member) ? 0 : 1)
                .ThenBy(EffortOf)
                .ThenBy(member => EffortOf(member) < 2 && member.Modifiers.Any(SyntaxKind.OverrideKeyword) ? 0 : 1)
                .ToArray()
        );
    }

    /// <summary>
    /// Returns a member's name for a message.
    /// </summary>
    /// <param name="member">The member.</param>
    public static string NameOf(MemberDeclarationSyntax member)
    {
        return member switch
        {
            BaseFieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier.Text,
            MethodDeclarationSyntax method => method.Identifier.Text,
            PropertyDeclarationSyntax property => property.Identifier.Text,
            EventDeclarationSyntax raised => raised.Identifier.Text,
            BaseTypeDeclarationSyntax nested => nested.Identifier.Text,
            DelegateDeclarationSyntax function => function.Identifier.Text,
            ConstructorDeclarationSyntax => "the constructor",
            IndexerDeclarationSyntax => "the indexer",
            _ => "an operator",
        };
    }

    /// <summary>
    /// True for a getter or setter the compiler fills in.
    /// </summary>
    /// <param name="accessor">The getter or setter.</param>
    private static bool IsEmpty(AccessorDeclarationSyntax accessor)
    {
        return accessor.Body == null && accessor.ExpressionBody == null;
    }

    /// <summary>
    /// Returns the number of the group a member belongs to.
    /// </summary>
    /// <param name="member">The member.</param>
    private static int GroupOf(MemberDeclarationSyntax member)
    {
        bool isStatic = member.Modifiers.Any(SyntaxKind.StaticKeyword) || member.Modifiers.Any(SyntaxKind.ConstKeyword);
        int access = IsPublic(member) ? 1 : 2;
        return member switch
        {
            BaseFieldDeclarationSyntax => isStatic ? StaticVariables : StaticVariables + access,
            ConstructorDeclarationSyntax or DestructorDeclarationSyntax => Constructors,
            BaseTypeDeclarationSyntax or DelegateDeclarationSyntax => NestedTypes,
            _ => isStatic ? StaticFunctions : StaticFunctions + access,
        };
    }

    /// <summary>
    /// True when a member's group has public and other members, so the public ones go first in it.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool IsSplitByAccess(MemberDeclarationSyntax member)
    {
        return GroupOf(member) is StaticVariables or StaticFunctions;
    }

    /// <summary>
    /// True when everyone can use a member, which counts for all members of an interface.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool IsPublic(MemberDeclarationSyntax member)
    {
        if (member.Modifiers.Any(SyntaxKind.PublicKeyword))
        {
            return true;
        }

        bool isHidden = member.Modifiers.Any(modifier => modifier.Kind()
            is SyntaxKind.PrivateKeyword or SyntaxKind.InternalKeyword or SyntaxKind.ProtectedKeyword);
        return !isHidden && (member.Parent is InterfaceDeclarationSyntax || member is MethodDeclarationSyntax
        {
            ExplicitInterfaceSpecifier: not null,
        } or BasePropertyDeclarationSyntax
        {
            ExplicitInterfaceSpecifier: not null,
        });
    }

    /// <summary>
    /// True for a variable or a simple property that says what the object is, such as its ID.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool IsIdentity(MemberDeclarationSyntax member)
    {
        return member is BaseFieldDeclarationSyntax or PropertyDeclarationSyntax
            && EffortOf(member) < 2
            && Identity.IsMatch(NameOf(member));
    }

    /// <summary>
    /// Returns how much there is to read in a member: 0 for nothing, 1 for one expression without calls, 2 for other
    /// properties, and 3 for other functions.
    /// </summary>
    /// <param name="member">The member.</param>
    private static int EffortOf(MemberDeclarationSyntax member)
    {
        switch (member)
        {
            case PropertyDeclarationSyntax property:
                if (property.ExpressionBody == null && property.AccessorList.Accessors.All(IsEmpty))
                {
                    return 0;
                }

                return IsPlain(ExpressionOf(property)) ? 1 : 2;

            case MethodDeclarationSyntax method:
                bool isEmpty = method.ExpressionBody == null && (method.Body == null || method.Body.Statements.Count == 0);
                return isEmpty || IsPlain(ExpressionOf(
                    method.ExpressionBody,
                    method.Body
                )) ? 1 : 3;

            case BasePropertyDeclarationSyntax:
                return 2;

            case BaseMethodDeclarationSyntax and not ConstructorDeclarationSyntax:
                return 3;

            default:
                return 0;
        }
    }

    /// <summary>
    /// Returns the only expression of a property without a setter, or null when it has more.
    /// </summary>
    /// <param name="property">The property.</param>
    private static ExpressionSyntax ExpressionOf(PropertyDeclarationSyntax property)
    {
        if (property.ExpressionBody != null)
        {
            return property.ExpressionBody.Expression;
        }

        SyntaxList<AccessorDeclarationSyntax> accessors = property.AccessorList.Accessors;
        return accessors.Count == 1 ? ExpressionOf(
            accessors[0].ExpressionBody,
            accessors[0].Body
        ) : null;
    }

    /// <summary>
    /// Returns the only expression of a body, or null when it has more.
    /// </summary>
    /// <param name="arrow">The body after an arrow, or null.</param>
    /// <param name="block">The body in braces, or null.</param>
    private static ExpressionSyntax ExpressionOf(
        ArrowExpressionClauseSyntax arrow,
        BlockSyntax block
    )
    {
        if (arrow != null)
        {
            return arrow.Expression;
        }

        return block?.Statements.Count != 1 ? null : block.Statements[0] switch
        {
            ReturnStatementSyntax result => result.Expression,
            ExpressionStatementSyntax statement => statement.Expression,
            _ => null,
        };
    }

    /// <summary>
    /// True for an expression that calls and creates nothing.
    /// </summary>
    /// <param name="expression">The expression, or null.</param>
    private static bool IsPlain(ExpressionSyntax expression)
    {
        return expression != null && !expression.DescendantNodesAndSelf().Any(node => node
            is InvocationExpressionSyntax
            or BaseObjectCreationExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax
            or AnonymousFunctionExpressionSyntax
            or SwitchExpressionSyntax
            or ThrowExpressionSyntax);
    }

    /// <summary>
    /// Moves a static variable back up when the starting value of another one needs it, because C# sets them from top to
    /// bottom.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="sorted">Its members in the order they should have otherwise.</param>
    private static IReadOnlyList<MemberDeclarationSyntax> KeepInitializers(
        TypeDeclarationSyntax type,
        IReadOnlyList<MemberDeclarationSyntax> sorted
    )
    {
        var result = new List<MemberDeclarationSyntax>();
        foreach (MemberDeclarationSyntax member in sorted)
        {
            if (HasStartValue(member))
            {
                HashSet<string> names = NamesBehind(
                    type,
                    member
                );
                result.AddRange(type.Members
                    .TakeWhile(other => other != member)
                    .Where(other => HasStartValue(other) && !result.Contains(other) && NamesOf(other).Any(names.Contains)));
            }

            if (!result.Contains(member))
            {
                result.Add(member);
            }
        }

        return result;
    }

    /// <summary>
    /// True for a static variable or property that gets its value when the type is first used.
    /// </summary>
    /// <param name="member">The member.</param>
    private static bool HasStartValue(MemberDeclarationSyntax member)
    {
        return member.Modifiers.Any(SyntaxKind.StaticKeyword) && member switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables.Any(variable => variable.Initializer != null),
            PropertyDeclarationSyntax property => property.Initializer != null,
            _ => false,
        };
    }

    /// <summary>
    /// Collects every name that may be read while a static variable gets its value, also in the type's own functions.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="start">The static variable.</param>
    private static HashSet<string> NamesBehind(
        TypeDeclarationSyntax type,
        MemberDeclarationSyntax start
    )
    {
        var names = new HashSet<string>();
        var seen = new HashSet<MemberDeclarationSyntax>();
        var open = new Queue<MemberDeclarationSyntax>();
        open.Enqueue(start);
        while (open.Count > 0)
        {
            MemberDeclarationSyntax member = open.Dequeue();
            if (!seen.Add(member))
            {
                continue;
            }

            names.UnionWith(member.DescendantNodes().OfType<SimpleNameSyntax>().Select(name => name.Identifier.Text));
            bool creates = member.DescendantNodes().Any(node => node is BaseObjectCreationExpressionSyntax);
            foreach (MemberDeclarationSyntax other in type.Members)
            {
                bool isCreated = creates
                    && !other.Modifiers.Any(SyntaxKind.StaticKeyword)
                    && other is ConstructorDeclarationSyntax or FieldDeclarationSyntax;
                if (isCreated || NamesOf(other).Any(names.Contains))
                {
                    open.Enqueue(other);
                }
            }
        }

        return names;
    }

    /// <summary>
    /// Returns the names other code uses for a member. A field can declare several.
    /// </summary>
    /// <param name="member">The member.</param>
    private static IEnumerable<string> NamesOf(MemberDeclarationSyntax member)
    {
        return member is BaseFieldDeclarationSyntax field
            ? field.Declaration.Variables.Select(variable => variable.Identifier.Text)
            : new[] { NameOf(member) };
    }
}
