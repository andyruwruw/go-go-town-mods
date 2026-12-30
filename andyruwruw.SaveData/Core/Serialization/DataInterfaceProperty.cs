using System;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// One property of a mod's data interface: its JSON name, type, starting value, and whether it is left out.
/// </summary>
internal sealed class DataInterfaceProperty
{
    /// <summary>
    /// True when the property has a [DefaultValue] attribute, even one that says null.
    /// </summary>
    private readonly bool _hasDefault;

    /// <summary>
    /// The value from [DefaultValue], or null without the attribute.
    /// </summary>
    private readonly object _default;

    /// <summary>
    /// Reads the attributes of one property, or throws if its [DefaultValue] doesn't fit its type.
    /// </summary>
    /// <param name="property">The property as the interface declares it.</param>
    public DataInterfaceProperty(PropertyInfo property)
    {
        Property = property;
        JsonName = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
        Ignored = property.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition == JsonIgnoreCondition.Always;
        DefaultValueAttribute attribute = property.GetCustomAttribute<DefaultValueAttribute>();
        _hasDefault = attribute != null;
        _default = _hasDefault ? ConvertDefault(
            attribute.Value,
            property
        ) : null;
    }

    /// <summary>
    /// Converts the value from [DefaultValue] to the property's type, or throws if it doesn't fit.
    /// </summary>
    /// <param name="value">The value as the attribute holds it.</param>
    /// <param name="property">The property with the attribute, for its type and for the error message.</param>
    private static object ConvertDefault(
        object value,
        PropertyInfo property
    )
    {
        Type target = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        try
        {
            if (value == null || target.IsInstanceOfType(value))
            {
                return value;
            }

            if (target.IsEnum)
            {
                return value is string text ? Enum.Parse(
                    target,
                    text,
                    true
                ) : Enum.ToObject(
                    target,
                    value
                );
            }

            if (target == typeof(Guid) && value is string guid)
            {
                return Guid.Parse(guid);
            }

            if (target == typeof(TimeSpan) && value is string span)
            {
                return TimeSpan.Parse(
                    span,
                    CultureInfo.InvariantCulture
                );
            }

            if (value is IConvertible && typeof(IConvertible).IsAssignableFrom(target))
            {
                return Convert.ChangeType(
                    value,
                    target,
                    CultureInfo.InvariantCulture
                );
            }
        }
        catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is OverflowException || ex is ArgumentException)
        {
            throw new ArgumentException(
                $"[DefaultValue({value})] on {property.DeclaringType?.Name}.{property.Name} doesn't fit {TypeNames.Display(property.PropertyType)}.",
                ex
            );
        }

        throw new ArgumentException($"[DefaultValue({value})] on {property.DeclaringType?.Name}.{property.Name} doesn't fit {TypeNames.Display(property.PropertyType)}.");
    }

    /// <summary>
    /// The name in the mod's code.
    /// </summary>
    public string Name => Property.Name;

    /// <summary>
    /// The property as the interface declares it, used to read it from objects that are not proxies.
    /// </summary>
    public PropertyInfo Property { get; }

    /// <summary>
    /// The name in the stored JSON: the one from [JsonPropertyName], or else <see cref="Name"/>.
    /// </summary>
    public string JsonName { get; }

    /// <summary>
    /// True when [JsonIgnore] always applies to the property, so it is neither written nor read.
    /// </summary>
    public bool Ignored { get; }

    /// <summary>
    /// The declared type, which decides how the value is written and read.
    /// </summary>
    public Type Type => Property.PropertyType;

    /// <summary>
    /// True when the property has a getter.
    /// </summary>
    public bool CanRead => Property.GetMethod != null;

    /// <summary>
    /// True when the interface itself has code for the property, which the generated class would never run.
    /// </summary>
    public bool HasOwnCode => Property.GetMethod?.IsAbstract == false || Property.SetMethod?.IsAbstract == false;

    /// <summary>
    /// Returns the value the property has until it is set.
    /// </summary>
    public object CreateDefault()
    {
        if (!_hasDefault)
        {
            return DefaultValues.ForMember(Type);
        }

        // An array would otherwise be shared by all towns, and changes to it would become the new default.
        return _default is Array array ? array.Clone() : _default;
    }
}
