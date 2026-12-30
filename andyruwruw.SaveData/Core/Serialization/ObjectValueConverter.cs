using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Reads and writes members a mod declared as object.
///
/// They are written as the type they really have, and read back as plain .NET data: null, bool, string, long or double,
/// List&lt;object&gt;, Dictionary&lt;string, object&gt;.
/// </summary>
internal sealed class ObjectValueConverter : JsonConverter<object>
{
    /// <summary>
    /// Reads one value with everything in it, whole numbers as long if they fit and all others as double.
    /// </summary>
    /// <param name="reader">The JSON, moved from the value's start to its end.</param>
    private static object ReadValue(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.True:
                return true;
            case JsonTokenType.False:
                return false;
            case JsonTokenType.String:
                return reader.GetString();
            case JsonTokenType.Number:
                if (reader.TryGetInt64(out long integer))
                {
                    return integer;
                }

                return reader.GetDouble();
            case JsonTokenType.StartArray:
                var list = new List<object>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    list.Add(ReadValue(ref reader));
                }

                return list;
            case JsonTokenType.StartObject:
                var map = new Dictionary<string, object>(StringComparer.Ordinal);
                while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                {
                    string name = reader.GetString();
                    reader.Read();
                    map[name] = ReadValue(ref reader);
                }

                return map;
            default:
                throw new JsonException($"Unexpected JSON token {reader.TokenType}.");
        }
    }

    /// <summary>
    /// True only for members declared as object, not for every class.
    /// </summary>
    /// <param name="typeToConvert">The declared type of the member.</param>
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert == typeof(object);
    }

    /// <summary>
    /// Reads any JSON value as plain .NET data.
    /// </summary>
    /// <param name="reader">The JSON, at the start of the value.</param>
    /// <param name="typeToConvert">Always object.</param>
    /// <param name="options">Not used.</param>
    public override object Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        return ReadValue(ref reader);
    }

    /// <summary>
    /// Writes the value as the type it really has, a bare object as {}.
    /// </summary>
    /// <param name="writer">The JSON writer to write to.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="options">The serializer's options, passed on for the value.</param>
    public override void Write(
        Utf8JsonWriter writer,
        object value,
        JsonSerializerOptions options
    )
    {
        Type type = value.GetType();
        if (type == typeof(object))
        {
            writer.WriteStartObject();
            writer.WriteEndObject();
            return;
        }

        if (!CycleGuard.TryEnter(
            this,
            value
        ))
        {
            writer.WriteNullValue();
            return;
        }

        try
        {
            JsonSerializer.Serialize(
                writer,
                value,
                type,
                options
            );
        }
        finally
        {
            CycleGuard.Exit();
        }
    }
}
