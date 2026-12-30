using System;
using System.Collections.Generic;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Creates starting values for data that is not in the save.
/// </summary>
internal static class DefaultValues
{
    /// <summary>
    /// Creates a starting value for a mod's saved data, or returns null when the type has no way to make one.
    /// </summary>
    /// <param name="type">The type the data was opened with.</param>
    public static object TryForRoot(Type type)
    {
        Type underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            return Activator.CreateInstance(underlying);
        }

        if (type == typeof(string))
        {
            return string.Empty;
        }

        if (type == typeof(object))
        {
            return new Dictionary<string, object>(StringComparer.Ordinal);
        }

        return ForMember(type);
    }

    /// <summary>
    /// Creates the value a data interface's property has before it is set, such as 0, null, or an empty list.
    /// </summary>
    /// <param name="type">The declared type of the property.</param>
    public static object ForMember(Type type)
    {
        if (type.IsValueType)
        {
            return Nullable.GetUnderlyingType(type) != null ? null : Activator.CreateInstance(type);
        }

        if (type == typeof(string) || type == typeof(object))
        {
            return null;
        }

        if (type.IsArray)
        {
            return Array.CreateInstance(
                type.GetElementType(),
                new int[type.GetArrayRank()]
            );
        }

        if (type.IsInterface)
        {
            if (DataInterfaceShape.IsDataInterface(type))
            {
                return DataInterfaceProxy.Create(type);
            }

            Type concrete = CollectionTypes.ConcreteFor(type);
            return concrete == null ? null : Activator.CreateInstance(concrete);
        }

        if (type.IsAbstract || type.ContainsGenericParameters || type.GetConstructor(Type.EmptyTypes) == null)
        {
            return null;
        }

        return Activator.CreateInstance(type);
    }
}
