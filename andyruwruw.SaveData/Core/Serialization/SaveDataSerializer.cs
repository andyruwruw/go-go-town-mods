using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Turns mod saved data into JSON for the companion file, and back.
///
/// It takes plain .NET data: primitives, enums (stored by name), strings, dates, Guids, arrays, lists, sets, queues,
/// stacks, dictionaries, classes and structs (public properties and fields), tuples, object values, Unity value types,
/// and properties-only interfaces. JSON members the type doesn't have are ignored, so data from an older or newer
/// version of a mod still loads.
/// </summary>
public sealed class SaveDataSerializer
{
    /// <summary>
    /// The deepest mod saved data may be nested. Deeper data is refused.
    /// </summary>
    internal const int MaxDepth = 128;

    /// <summary>
    /// The JSON settings for <see cref="ToNode"/>, as deep as values can be written.
    /// </summary>
    private static readonly JsonDocumentOptions NodeOptions = new() { MaxDepth = MaxDepth };

    /// <summary>
    /// Creates a serializer with the settings and converters for mod data.
    /// </summary>
    /// <param name="indented">True to spread the JSON over several lines so it is easier to read.</param>
    public SaveDataSerializer(bool indented = false)
    {
        Options = CreateOptions(indented);
    }

    /// <summary>
    /// Returns the type, or throws ArgumentNullException if it is null.
    /// </summary>
    /// <param name="type">The type a caller passed in.</param>
    private static Type RequireType(Type type)
    {
        return type ?? throw new ArgumentNullException(nameof(type));
    }

    /// <summary>
    /// Builds the options: public fields are stored too, names match in any case, enums are stored by name, and a
    /// reference back to a containing object is written as null.
    /// </summary>
    /// <param name="indented">True to spread the JSON over several lines.</param>
    private static JsonSerializerOptions CreateOptions(bool indented)
    {
        var options = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals,
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            WriteIndented = indented,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            MaxDepth = MaxDepth,
        };
        options.Converters.Add(new ObjectValueConverter());
        options.Converters.Add(new StackConverterFactory());
        options.Converters.Add(new UnityValueConverterFactory());
        options.Converters.Add(new DataInterfaceConverterFactory());
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    /// <summary>
    /// The System.Text.Json options behind every method here, including the converters for the special types.
    /// </summary>
    public JsonSerializerOptions Options { get; }

    /// <summary>
    /// Turns a value into JSON text.
    /// </summary>
    /// <param name="type">The type to write it as, such as the data interface it implements.</param>
    /// <param name="value">The value to write as JSON.</param>
    public string Serialize(
        Type type,
        object value
    )
    {
        return JsonSerializer.Serialize(
            value,
            RequireType(type),
            Options
        );
    }

    /// <summary>
    /// Turns a value into a JSON node, ready for <see cref="EntryEnvelope.Wrap"/>.
    /// </summary>
    /// <param name="type">The type to write it as, such as the data interface it implements.</param>
    /// <param name="value">The value to turn into JSON.</param>
    public JsonNode ToNode(
        Type type,
        object value
    )
    {
        // On the game's .NET 6, SerializeToNode refuses anything nested more than 64 levels deep.
        return JsonNode.Parse(
            JsonSerializer.SerializeToUtf8Bytes(
                value,
                RequireType(type),
                Options
            ),
            null,
            NodeOptions
        );
    }

    /// <summary>
    /// Reads JSON as the given type, or throws JsonException or NotSupportedException on bad data.
    /// </summary>
    /// <param name="type">The type to read.</param>
    /// <param name="json">The JSON text.</param>
    public object Deserialize(
        Type type,
        string json
    )
    {
        return JsonSerializer.Deserialize(
            json ?? "null",
            RequireType(type),
            Options
        );
    }

    /// <summary>
    /// Reads a JSON node as the given type, or throws JsonException or NotSupportedException on bad data.
    /// </summary>
    /// <param name="type">The type to read.</param>
    /// <param name="node">The JSON to read.</param>
    public object FromNode(
        Type type,
        JsonNode node
    )
    {
        return node == null
            ? JsonSerializer.Deserialize(
                "null",
                RequireType(type),
                Options
            )
            : JsonSerializer.Deserialize(
                node,
                RequireType(type),
                Options
            );
    }

    /// <summary>
    /// Creates a fresh value for a mod's saved data, never null. Throws NotSupportedException if there is no way to
    /// create one.
    /// </summary>
    /// <param name="type">The type the saved data was opened with.</param>
    public object CreateDefault(Type type)
    {
        object value = DefaultValues.TryForRoot(RequireType(type));
        if (value != null)
        {
            return value;
        }

        if (type.IsClass && !type.IsAbstract && type.GetConstructors().Length > 0)
        {
            try
            {
                value = Deserialize(
                    type,
                    "{}"
                );
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException || ex is InvalidOperationException)
            {
                value = null;
            }

            if (value != null)
            {
                return value;
            }
        }

        throw new NotSupportedException($"Can't create a starting {TypeNames.Display(type)}: give it a public parameterless constructor.");
    }
}
