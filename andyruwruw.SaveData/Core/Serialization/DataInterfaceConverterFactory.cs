using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Lets mods describe their saved data as an interface with only properties, without writing a class.
///
/// Reading creates a <see cref="DataInterfaceProxy"/>. Writing also works for a mod's own class that implements the
/// interface.
/// </summary>
internal sealed class DataInterfaceConverterFactory : JsonConverterFactory
{
    /// <summary>
    /// Writes a data interface value as a JSON object. A proxy writes only the properties that were set.
    /// </summary>
    /// <param name="converter">The converter that was asked to write the value.</param>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">A proxy, or an object of a mod's own class that implements the interface.</param>
    /// <param name="shape">The properties to write.</param>
    /// <param name="options">The serializer's options, passed on for the property values.</param>
    internal static void WriteObject(
        JsonConverter converter,
        Utf8JsonWriter writer,
        object value,
        DataInterfaceShape shape,
        JsonSerializerOptions options
    )
    {
        if (!CycleGuard.TryEnter(
            converter,
            value
        ))
        {
            writer.WriteNullValue();
            return;
        }

        try
        {
            var proxy = value as DataInterfaceProxy;
            writer.WriteStartObject();
            foreach (DataInterfaceProperty property in shape.Properties)
            {
                if (property.Ignored || !property.CanRead || (proxy != null && !proxy.IsSet(property)))
                {
                    continue;
                }

                object member = proxy != null ? proxy.Get(property) : property.Property.GetValue(value);
                writer.WritePropertyName(property.JsonName);
                JsonSerializer.Serialize(
                    writer,
                    member,
                    property.Type,
                    options
                );
            }

            writer.WriteEndObject();
        }
        finally
        {
            CycleGuard.Exit();
        }
    }

    /// <summary>
    /// True for data interfaces and for the classes generated to implement them.
    /// </summary>
    /// <param name="typeToConvert">The type the serializer needs a converter for.</param>
    public override bool CanConvert(Type typeToConvert)
    {
        return DataInterfaceShape.IsDataInterface(typeToConvert) || typeof(DataInterfaceProxy).IsAssignableFrom(typeToConvert);
    }

    /// <summary>
    /// Creates the converter for one type.
    /// </summary>
    /// <param name="typeToConvert">A type that <see cref="CanConvert"/> accepted.</param>
    /// <param name="options">Not used here.</param>
    public override JsonConverter CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        Type converter = typeof(DataInterfaceProxy).IsAssignableFrom(typeToConvert)
            ? typeof(ProxyInstanceConverter<>)
            : typeof(DataInterfaceConverter<>);
        return (JsonConverter)Activator.CreateInstance(converter.MakeGenericType(typeToConvert));
    }

    /// <summary>
    /// Reads and writes data a mod declared as a data interface, an interface with only properties.
    /// </summary>
    private sealed class DataInterfaceConverter<T> : JsonConverter<T>
    {
        /// <summary>
        /// Fills a new proxy from a JSON object, skipping members the interface ignores or doesn't have.
        /// </summary>
        /// <param name="reader">The JSON, at the start of the object.</param>
        /// <param name="typeToConvert">The data interface.</param>
        /// <param name="options">The serializer's options, passed on for the property values.</param>
        public override T Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException($"Expected a JSON object for {TypeNames.Display(typeof(T))}.");
            }

            DataInterfaceShape shape = DataInterfaceShape.For(typeof(T));
            var proxy = (DataInterfaceProxy)DataInterfaceProxy.Create(typeof(T));
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject)
                {
                    return (T)(object)proxy;
                }

                string name = reader.GetString();
                reader.Read();
                if (shape.TryGetByJsonName(
                    name,
                    out DataInterfaceProperty property
                ))
                {
                    proxy.Set(
                        property,
                        JsonSerializer.Deserialize(
                            ref reader,
                            property.Type,
                            options
                        )
                    );
                }
                else
                {
                    reader.Skip();
                }
            }

            throw new JsonException($"Unexpected end of JSON while reading {TypeNames.Display(typeof(T))}.");
        }

        /// <summary>
        /// Writes the properties of the interface, whichever class implements it.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The value to write.</param>
        /// <param name="options">The serializer's options, passed on for the property values.</param>
        public override void Write(
            Utf8JsonWriter writer,
            T value,
            JsonSerializerOptions options
        )
        {
            WriteObject(
                this,
                writer,
                value,
                DataInterfaceShape.For(typeof(T)),
                options
            );
        }
    }

    /// <summary>
    /// Writes a <see cref="DataInterfaceProxy"/> when the serializer doesn't know its interface.
    /// </summary>
    private sealed class ProxyInstanceConverter<T> : JsonConverter<T>
    {
        /// <summary>
        /// Always throws, because data interfaces are read through their interface type.
        /// </summary>
        /// <param name="reader">Not used.</param>
        /// <param name="typeToConvert">Not used.</param>
        /// <param name="options">Not used.</param>
        public override T Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            throw new NotSupportedException("Read data interfaces through their interface type.");
        }

        /// <summary>
        /// Writes the proxy as the interface it implements.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The proxy to write.</param>
        /// <param name="options">The serializer's options, passed on for the property values.</param>
        public override void Write(
            Utf8JsonWriter writer,
            T value,
            JsonSerializerOptions options
        )
        {
            var proxy = (DataInterfaceProxy)(object)value;
            WriteObject(
                this,
                writer,
                proxy,
                proxy.Shape,
                options
            );
        }
    }
}
