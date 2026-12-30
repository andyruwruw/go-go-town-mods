using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// The object a mod gets when it declares its saved data as an interface, with the property values in a dictionary.
///
/// Public and not sealed only because DispatchProxy needs that.
/// </summary>
public class DataInterfaceProxy : DispatchProxy
{
    /// <summary>
    /// DispatchProxy's generic Create method, which generates the class for an interface.
    /// </summary>
    private static readonly MethodInfo GenericCreate = typeof(DispatchProxy)
        .GetMethods(BindingFlags.Public | BindingFlags.Static)
        .First(IsGenericCreate);

    /// <summary>
    /// The Create method made ready for each data interface used so far.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, MethodInfo> Creators = new();

    /// <summary>
    /// The property values by property name.
    /// </summary>
    private readonly Dictionary<string, object> _values = new(StringComparer.Ordinal);

    /// <summary>
    /// The properties of the interface this proxy implements.
    /// </summary>
    private DataInterfaceShape _shape;

    /// <summary>
    /// Makes an object that implements a data interface, or throws if the type is not one.
    /// </summary>
    /// <param name="interfaceType">The data interface to implement.</param>
    internal static object Create(Type interfaceType)
    {
        DataInterfaceShape shape = DataInterfaceShape.For(interfaceType);
        object instance = Creators.GetOrAdd(
            interfaceType,
            MakeCreator
        ).Invoke(
            null,
            null
        );
        ((DataInterfaceProxy)instance)._shape = shape;
        return instance;
    }

    /// <summary>
    /// True for the generic Create method, which tells it apart from any other overload.
    /// </summary>
    /// <param name="method">A public static method of DispatchProxy.</param>
    private static bool IsGenericCreate(MethodInfo method)
    {
        return method.Name == nameof(Create) && method.IsGenericMethodDefinition;
    }

    /// <summary>
    /// Prepares <see cref="GenericCreate"/> for one interface, with this class as the base of the generated one.
    /// </summary>
    /// <param name="interfaceType">The data interface to implement.</param>
    private static MethodInfo MakeCreator(Type interfaceType)
    {
        return GenericCreate.MakeGenericMethod(
            interfaceType,
            typeof(DataInterfaceProxy)
        );
    }

    /// <summary>
    /// The properties of the interface this proxy implements.
    /// </summary>
    internal DataInterfaceShape Shape => _shape;

    /// <summary>
    /// Stores a value for the property, without checking its type.
    /// </summary>
    /// <param name="property">A property from <see cref="Shape"/>.</param>
    /// <param name="value">The new value; null is kept as a value too.</param>
    internal void Set(
        DataInterfaceProperty property,
        object value
    )
    {
        _values[property.Name] = value;
    }

    /// <summary>
    /// True when the proxy holds a value for the property.
    /// </summary>
    /// <param name="property">A property from <see cref="Shape"/>.</param>
    internal bool IsSet(DataInterfaceProperty property)
    {
        return _values.ContainsKey(property.Name);
    }

    /// <summary>
    /// Returns the property's value, creating and keeping its starting value if there is none yet.
    /// </summary>
    /// <param name="property">A property from <see cref="Shape"/>.</param>
    internal object Get(DataInterfaceProperty property)
    {
        if (!_values.TryGetValue(
            property.Name,
            out object value
        ))
        {
            value = property.CreateDefault();
            _values[property.Name] = value;
        }

        return value;
    }

    /// <summary>
    /// Reads or stores a value when a mod uses a property of the interface.
    /// </summary>
    /// <param name="targetMethod">The getter or setter that was called.</param>
    /// <param name="args">The arguments of the call; for a setter, the new value.</param>
    protected override object Invoke(
        MethodInfo targetMethod,
        object[] args
    )
    {
        if (_shape.TryGetGetter(
            targetMethod,
            out DataInterfaceProperty getter
        ))
        {
            return Get(getter);
        }

        if (_shape.TryGetSetter(
            targetMethod,
            out DataInterfaceProperty setter
        ))
        {
            Set(
                setter,
                args[0]
            );
            return null;
        }

        throw new NotSupportedException($"{targetMethod?.Name} is not a property of {TypeNames.Display(_shape.Type)}.");
    }
}
