using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Answers questions about collection types for the JSON code, such as what a list holds.
/// </summary>
internal static class CollectionTypes
{
    /// <summary>
    /// The namespace of the immutable collections, which the serializer has its own way to fill.
    /// </summary>
    private const string ImmutableNamespace = "System.Collections.Immutable";

    /// <summary>
    /// Returns the reason a collection would not come back at load, or null when it does.
    ///
    /// Follows System.Text.Json in the game's .NET 6, which writes every collection but can only read some of them.
    /// </summary>
    /// <param name="type">A collection type, but no array.</param>
    public static string ProblemWith(Type type)
    {
        if (IsReversed(type))
        {
            return "comes back in reverse order; use Stack<T>.";
        }

        if (type.Namespace == ImmutableNamespace)
        {
            return type.IsValueType ? "can't be saved until it is set; use ImmutableList<T>." : null;
        }

        if (type.IsInterface || type.IsAbstract)
        {
            return ConcreteFor(type) == null
                ? "can't be created when loading; use List<T>, HashSet<T>, or Dictionary<K,V>."
                : null;
        }

        if (!type.IsValueType && type.GetConstructor(Type.EmptyTypes) == null)
        {
            return "needs a public parameterless constructor.";
        }

        return IsFillable(type) ? null : "can't be filled when loading; use List<T>, HashSet<T>, or Dictionary<K,V>.";
    }

    /// <summary>
    /// Returns the class to create for a collection interface, such as List&lt;int&gt; for IList&lt;int&gt;, or null
    /// for anything else.
    /// </summary>
    /// <param name="type">The declared type, such as IList&lt;int&gt;.</param>
    public static Type ConcreteFor(Type type)
    {
        if (type == null || !type.IsInterface)
        {
            return null;
        }

        if (!type.IsGenericType)
        {
            if (type == typeof(IEnumerable) || type == typeof(ICollection) || type == typeof(IList))
            {
                return typeof(List<object>);
            }

            return type == typeof(IDictionary) ? typeof(Dictionary<string, object>) : null;
        }

        Type definition = type.GetGenericTypeDefinition();
        Type[] arguments = type.GetGenericArguments();
        if (definition == typeof(IEnumerable<>)
            || definition == typeof(ICollection<>)
            || definition == typeof(IList<>)
            || definition == typeof(IReadOnlyCollection<>)
            || definition == typeof(IReadOnlyList<>))
        {
            return typeof(List<>).MakeGenericType(arguments);
        }

        if (definition == typeof(ISet<>))
        {
            return typeof(HashSet<>).MakeGenericType(arguments);
        }

        if (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
        {
            return typeof(Dictionary<,>).MakeGenericType(arguments);
        }

        return null;
    }

    /// <summary>
    /// Finds the key and value type of a generic dictionary, or returns false for anything else.
    /// </summary>
    /// <param name="type">The type to look at.</param>
    /// <param name="key">The type of the keys, or null when this returns false.</param>
    /// <param name="value">The type of the values, or null when this returns false.</param>
    public static bool TryGetDictionaryTypes(
        Type type,
        out Type key,
        out Type value
    )
    {
        foreach (Type candidate in SelfAndInterfaces(type))
        {
            if (!candidate.IsGenericType)
            {
                continue;
            }

            Type definition = candidate.GetGenericTypeDefinition();
            if (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>))
            {
                Type[] arguments = candidate.GetGenericArguments();
                key = arguments[0];
                value = arguments[1];
                return true;
            }
        }

        key = null;
        value = null;
        return false;
    }

    /// <summary>
    /// Finds what an array or collection holds, or returns false for strings and anything that is not a collection.
    /// </summary>
    /// <param name="type">The type to look at.</param>
    /// <param name="element">The type of the items, object for a collection that isn't generic.</param>
    public static bool TryGetElementType(
        Type type,
        out Type element
    )
    {
        element = null;
        if (type == null || type == typeof(string))
        {
            return false;
        }

        if (type.IsArray)
        {
            element = type.GetElementType();
            return true;
        }

        foreach (Type candidate in SelfAndInterfaces(type))
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                element = candidate.GetGenericArguments()[0];
                return true;
            }
        }

        if (typeof(IEnumerable).IsAssignableFrom(type))
        {
            element = typeof(object);
            return true;
        }

        return false;
    }

    /// <summary>
    /// True for the stacks that are written from top to bottom but filled in the same order, which turns them upside
    /// down. <see cref="StackConverterFactory"/> only takes care of Stack&lt;T&gt; itself.
    /// </summary>
    /// <param name="type">The type to test.</param>
    private static bool IsReversed(Type type)
    {
        if (typeof(Stack).IsAssignableFrom(type))
        {
            return true;
        }

        for (Type current = type; current != null; current = current.BaseType)
        {
            Type definition = current.IsGenericType ? current.GetGenericTypeDefinition() : null;
            if (definition == typeof(ConcurrentStack<>)
                || definition == typeof(ImmutableStack<>)
                || definition == typeof(IImmutableStack<>)
                || (definition == typeof(Stack<>) && current != type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when the serializer knows a way to add items to a collection.
    /// </summary>
    /// <param name="type">A class or struct with a public parameterless constructor.</param>
    private static bool IsFillable(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ArraySegment<>))
        {
            return false;
        }

        if (typeof(IList).IsAssignableFrom(type) || typeof(IDictionary).IsAssignableFrom(type) || typeof(Queue).IsAssignableFrom(type))
        {
            return true;
        }

        foreach (Type implemented in type.GetInterfaces())
        {
            if (implemented.IsGenericType && implemented.GetGenericTypeDefinition() == typeof(ICollection<>))
            {
                return true;
            }
        }

        for (Type current = type; current != null; current = current.BaseType)
        {
            Type definition = current.IsGenericType ? current.GetGenericTypeDefinition() : null;
            if (definition == typeof(Queue<>) || definition == typeof(ConcurrentQueue<>) || definition == typeof(Stack<>))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Lists the type itself, then every interface it implements.
    /// </summary>
    /// <param name="type">The type to start from.</param>
    private static IEnumerable<Type> SelfAndInterfaces(Type type)
    {
        yield return type;
        foreach (Type implemented in type.GetInterfaces())
        {
            yield return implemented;
        }
    }
}
