using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Lets mods save Unity values such as Vector3, Color, and Rect, as small objects with only the members that define
/// them.
///
/// Types are recognized by name and read by reflection, so this code needs no reference to Unity.
/// </summary>
internal sealed class UnityValueConverterFactory : JsonConverterFactory
{
    /// <summary>
    /// The supported Unity types by full name, each with the members to store.
    /// </summary>
    private static readonly Dictionary<string, string[]> MemberNames = new(StringComparer.Ordinal)
    {
        ["UnityEngine.Vector2"] = new[] { "x", "y" },
        ["UnityEngine.Vector3"] = new[] { "x", "y", "z" },
        ["UnityEngine.Vector4"] = new[] { "x", "y", "z", "w" },
        ["UnityEngine.Quaternion"] = new[] { "x", "y", "z", "w" },
        ["UnityEngine.Color"] = new[] { "r", "g", "b", "a" },
        ["UnityEngine.Color32"] = new[] { "r", "g", "b", "a" },
        ["UnityEngine.Vector2Int"] = new[] { "x", "y" },
        ["UnityEngine.Vector3Int"] = new[] { "x", "y", "z" },
        ["UnityEngine.Rect"] = new[] { "x", "y", "width", "height" },
        ["UnityEngine.RectInt"] = new[] { "x", "y", "width", "height" },
        ["UnityEngine.Bounds"] = new[] { "center", "extents" },
        ["UnityEngine.BoundsInt"] = new[] { "position", "size" },
    };

    /// <summary>
    /// Full names of the Unity types that can be stored.
    /// </summary>
    public static IReadOnlyCollection<string> SupportedTypeNames => MemberNames.Keys;

    /// <summary>
    /// True for the Unity value types that can be stored.
    /// </summary>
    /// <param name="type">The type to test.</param>
    public static bool IsSupported(Type type)
    {
        return type != null && type.IsValueType && type.FullName != null && MemberNames.ContainsKey(type.FullName);
    }

    /// <summary>
    /// True for the Unity value types that can be stored.
    /// </summary>
    /// <param name="typeToConvert">The type the serializer needs a converter for.</param>
    public override bool CanConvert(Type typeToConvert)
    {
        return IsSupported(typeToConvert);
    }

    /// <summary>
    /// Creates the converter for one Unity type.
    /// </summary>
    /// <param name="typeToConvert">A type that <see cref="CanConvert"/> accepted.</param>
    /// <param name="options">Not used here.</param>
    public override JsonConverter CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        Type converter = typeof(UnityValueConverter<>).MakeGenericType(typeToConvert);
        return (JsonConverter)Activator.CreateInstance(
            converter,
            new object[] { MemberNames[typeToConvert.FullName] }
        );
    }

    /// <summary>
    /// Reads and writes one Unity type as a JSON object with only its listed members.
    /// </summary>
    private sealed class UnityValueConverter<T> : JsonConverter<T>
    {
        /// <summary>
        /// The members to store, in the order they are written.
        /// </summary>
        private readonly UnityMember[] _members;

        /// <summary>
        /// Looks up the members, or throws if the type doesn't have one of them.
        /// </summary>
        /// <param name="names">The names of the members to store.</param>
        public UnityValueConverter(string[] names)
        {
            _members = names.Select(name => UnityMember.Find(
                typeof(T),
                name
            )).ToArray();
        }

        /// <summary>
        /// Reads a value from a JSON object, leaving missing members at their default.
        /// </summary>
        /// <param name="reader">The JSON, at the start of the object.</param>
        /// <param name="typeToConvert">The Unity type.</param>
        /// <param name="options">The serializer's options, passed on for the members.</param>
        public override T Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected a JSON object for {typeof(T).FullName}.");
            }

            object boxed = default(T);
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return (T)boxed;
                }

                string name = reader.GetString();
                reader.Read();
                UnityMember member = Array.Find(
                    _members,
                    candidate => string.Equals(
                        candidate.Name,
                        name,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
                if (member == null)
                {
                    reader.Skip();
                    continue;
                }

                member.Set(
                    boxed,
                    JsonSerializer.Deserialize(
                        ref reader,
                        member.Type,
                        options
                    )
                );
            }

            throw new JsonException($"Unexpected end of JSON while reading {typeof(T).FullName}.");
        }

        /// <summary>
        /// Writes the listed members as a JSON object.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The value to write.</param>
        /// <param name="options">The serializer's options, passed on for the members.</param>
        public override void Write(
            Utf8JsonWriter writer,
            T value,
            JsonSerializerOptions options
        )
        {
            object boxed = value;
            writer.WriteStartObject();
            foreach (UnityMember member in _members)
            {
                writer.WritePropertyName(member.Name);
                JsonSerializer.Serialize(
                    writer,
                    member.Get(boxed),
                    member.Type,
                    options
                );
            }

            writer.WriteEndObject();
        }
    }

    /// <summary>
    /// One field or property of a Unity type, such as the x of a Vector3.
    /// </summary>
    private sealed class UnityMember
    {
        /// <summary>
        /// The field, or null when the member is a property.
        /// </summary>
        private readonly FieldInfo _field;

        /// <summary>
        /// The property, or null when the member is a field.
        /// </summary>
        private readonly PropertyInfo _property;

        /// <summary>
        /// Creates a member from either a field or a property.
        /// </summary>
        /// <param name="name">The name to use in JSON.</param>
        /// <param name="field">The field, or null for a property.</param>
        /// <param name="property">The property, or null for a field.</param>
        private UnityMember(
            string name,
            FieldInfo field,
            PropertyInfo property
        )
        {
            Name = name;
            _field = field;
            _property = property;
        }

        /// <summary>
        /// Finds a public field or property by name, or throws if there is neither.
        /// </summary>
        /// <param name="type">The Unity type.</param>
        /// <param name="name">The member's name; case matters.</param>
        public static UnityMember Find(
            Type type,
            string name
        )
        {
            const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;
            FieldInfo field = type.GetField(
                name,
                Flags
            );
            if (field != null && !field.IsInitOnly)
            {
                return new UnityMember(
                    name,
                    field,
                    null
                );
            }

            PropertyInfo property = type.GetProperty(
                name,
                Flags
            );
            if (property != null && property.GetMethod?.IsPublic == true && property.SetMethod?.IsPublic == true)
            {
                return new UnityMember(
                    name,
                    null,
                    property
                );
            }

            throw new InvalidOperationException($"{type.FullName} has no public field or settable property '{name}'.");
        }

        /// <summary>
        /// The member's name, also used in the JSON.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The declared type of the field or property.
        /// </summary>
        public Type Type => _field != null ? _field.FieldType : _property.PropertyType;

        /// <summary>
        /// Reads the member's value.
        /// </summary>
        /// <param name="instance">The boxed Unity value to read from.</param>
        public object Get(object instance)
        {
            return _field != null ? _field.GetValue(instance) : _property.GetValue(instance);
        }

        /// <summary>
        /// Changes the member's value.
        /// </summary>
        /// <param name="instance">The boxed Unity value; it is changed in place.</param>
        /// <param name="value">The new value, of type <see cref="Type"/>.</param>
        public void Set(
            object instance,
            object value
        )
        {
            if (_field != null)
            {
                _field.SetValue(
                    instance,
                    value
                );
            }
            else
            {
                _property.SetValue(
                    instance,
                    value
                );
            }
        }
    }
}
