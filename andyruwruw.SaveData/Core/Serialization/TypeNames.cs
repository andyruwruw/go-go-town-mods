using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Writes type names the way C# code does, for messages in the log: List&lt;int&gt;, Plot?, string[].
/// </summary>
internal static class TypeNames
{
    /// <summary>
    /// The C# keywords of the built-in types, such as int for Int32.
    /// </summary>
    private static readonly Dictionary<Type, string> Keywords = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(sbyte)] = "sbyte",
        [typeof(short)] = "short",
        [typeof(ushort)] = "ushort",
        [typeof(int)] = "int",
        [typeof(uint)] = "uint",
        [typeof(long)] = "long",
        [typeof(ulong)] = "ulong",
        [typeof(float)] = "float",
        [typeof(double)] = "double",
        [typeof(decimal)] = "decimal",
        [typeof(char)] = "char",
        [typeof(string)] = "string",
        [typeof(object)] = "object",
    };

    /// <summary>
    /// Returns the type's name as it looks in C# code, without namespaces.
    /// </summary>
    /// <param name="type">The type to name.</param>
    public static string Display(Type type)
    {
        if (type == null)
        {
            return "null";
        }

        if (Keywords.TryGetValue(
            type,
            out string keyword
        ))
        {
            return keyword;
        }

        Type underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            return Display(underlying) + "?";
        }

        if (type.IsArray)
        {
            return Display(type.GetElementType()) + "[" + new string(
                ',',
                type.GetArrayRank() - 1
            ) + "]";
        }

        if (!type.IsGenericType)
        {
            return type.Name;
        }

        string name = type.Name;
        int tick = name.IndexOf('`');
        if (tick >= 0)
        {
            name = name.Substring(
                0,
                tick
            );
        }

        return name + "<" + string.Join(
            ", ",
            type.GetGenericArguments().Select(Display)
        ) + ">";
    }
}
