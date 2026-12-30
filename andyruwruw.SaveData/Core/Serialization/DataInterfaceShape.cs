using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Describes a mod's data interface: its properties, and which getter and setter belongs to each.
///
/// A data interface declares only properties and is not a collection.
/// </summary>
internal sealed class DataInterfaceShape
{
    /// <summary>
    /// Selects public and non-public instance members, so that everything an interface declares is inspected.
    /// </summary>
    private const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>
    /// The interfaces inspected so far, and whether each is a data interface.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, bool> Inspected = new();

    /// <summary>
    /// The shapes built so far, one per data interface.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, DataInterfaceShape> Shapes = new();

    /// <summary>
    /// The property each getter belongs to, by <see cref="Key"/>.
    /// </summary>
    private readonly Dictionary<(Type, int), DataInterfaceProperty> _getters = new();

    /// <summary>
    /// The property each setter belongs to, by <see cref="Key"/>.
    /// </summary>
    private readonly Dictionary<(Type, int), DataInterfaceProperty> _setters = new();

    /// <summary>
    /// The properties that are stored, by their name in JSON, ignoring case.
    /// </summary>
    private readonly Dictionary<string, DataInterfaceProperty> _byJsonName = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The list behind <see cref="Properties"/>.
    /// </summary>
    private readonly List<DataInterfaceProperty> _properties = new();

    /// <summary>
    /// Collects the properties an interface declares and inherits.
    /// </summary>
    /// <param name="type">A type that <see cref="IsDataInterface"/> accepted.</param>
    private DataInterfaceShape(Type type)
    {
        Type = type;
        var byName = new Dictionary<string, DataInterfaceProperty>(StringComparer.Ordinal);
        foreach (Type declaring in Hierarchy(type))
        {
            foreach (PropertyInfo property in declaring.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!byName.TryGetValue(
                    property.Name,
                    out DataInterfaceProperty entry
                ))
                {
                    entry = new DataInterfaceProperty(property);
                    byName[property.Name] = entry;
                    _properties.Add(entry);
                    if (!entry.Ignored)
                    {
                        _byJsonName.TryAdd(
                            entry.JsonName,
                            entry
                        );
                    }
                }

                if (property.GetMethod != null)
                {
                    _getters[Key(property.GetMethod)] = entry;
                }

                if (property.SetMethod != null)
                {
                    _setters[Key(property.SetMethod)] = entry;
                }
            }
        }
    }

    /// <summary>
    /// True when the type is an interface with only properties and is not a collection.
    /// </summary>
    /// <param name="type">The type to test.</param>
    public static bool IsDataInterface(Type type)
    {
        return type != null && type.IsInterface && Inspected.GetOrAdd(
            type,
            Inspect
        );
    }

    /// <summary>
    /// Returns the shape of a data interface, or throws for any other type.
    /// </summary>
    /// <param name="type">The data interface.</param>
    public static DataInterfaceShape For(Type type)
    {
        if (!IsDataInterface(type))
        {
            throw new NotSupportedException($"{TypeNames.Display(type)} is not a properties-only interface.");
        }

        return Shapes.GetOrAdd(
            type,
            Build
        );
    }

    /// <summary>
    /// Identifies a getter or setter by the interface that declares it and its metadata token.
    /// </summary>
    /// <param name="method">The getter or setter.</param>
    private static (Type, int) Key(MethodInfo method)
    {
        return (method.DeclaringType, method.MetadataToken);
    }

    /// <summary>
    /// Creates a shape for <see cref="For"/> to keep.
    /// </summary>
    /// <param name="type">The data interface.</param>
    private static DataInterfaceShape Build(Type type)
    {
        return new DataInterfaceShape(type);
    }

    /// <summary>
    /// Checks an interface and those it inherits, for <see cref="IsDataInterface"/>.
    /// </summary>
    /// <param name="type">The interface to inspect.</param>
    private static bool Inspect(Type type)
    {
        if (type.ContainsGenericParameters || typeof(IEnumerable).IsAssignableFrom(type))
        {
            return false;
        }

        foreach (Type declaring in Hierarchy(type))
        {
            if (declaring.GetEvents(InstanceMembers).Length > 0)
            {
                return false;
            }

            foreach (PropertyInfo property in declaring.GetProperties(InstanceMembers))
            {
                if (property.GetIndexParameters().Length > 0)
                {
                    return false;
                }
            }

            foreach (MethodInfo method in declaring.GetMethods(InstanceMembers))
            {
                if (!method.IsSpecialName)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Lists the interface itself, then every interface it inherits.
    /// </summary>
    /// <param name="type">The interface to start from.</param>
    private static IEnumerable<Type> Hierarchy(Type type)
    {
        yield return type;
        foreach (Type inherited in type.GetInterfaces())
        {
            yield return inherited;
        }
    }

    /// <summary>
    /// The data interface this describes.
    /// </summary>
    public Type Type { get; }

    /// <summary>
    /// The properties of the interface, its own before the inherited ones.
    /// </summary>
    public IReadOnlyList<DataInterfaceProperty> Properties => _properties;

    /// <summary>
    /// Finds the property that a method is the getter of, or returns false when it is none.
    /// </summary>
    /// <param name="method">The method that was called.</param>
    /// <param name="property">The property, or null when this returns false.</param>
    public bool TryGetGetter(
        MethodInfo method,
        out DataInterfaceProperty property
    )
    {
        return _getters.TryGetValue(
            Key(method),
            out property
        );
    }

    /// <summary>
    /// Finds the property that a method is the setter of, or returns false when it is none.
    /// </summary>
    /// <param name="method">The method that was called.</param>
    /// <param name="property">The property, or null when this returns false.</param>
    public bool TryGetSetter(
        MethodInfo method,
        out DataInterfaceProperty property
    )
    {
        return _setters.TryGetValue(
            Key(method),
            out property
        );
    }

    /// <summary>
    /// Finds the property for a member of a JSON object, or returns false when none is stored under that name.
    /// </summary>
    /// <param name="name">The name in the JSON, in any case.</param>
    /// <param name="property">The property, or null when this returns false.</param>
    public bool TryGetByJsonName(
        string name,
        out DataInterfaceProperty property
    )
    {
        property = null;
        return name != null && _byJsonName.TryGetValue(
            name,
            out property
        );
    }
}
