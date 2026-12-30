using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Saves Stack&lt;T&gt; in the right order, which .NET's own JSON support turns upside down each time.
/// </summary>
internal sealed class StackConverterFactory : JsonConverterFactory
{
    /// <summary>
    /// True for Stack&lt;T&gt; itself, not for classes that extend it.
    /// </summary>
    /// <param name="typeToConvert">The type the serializer needs a converter for.</param>
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(Stack<>);
    }

    /// <summary>
    /// Creates the converter for a stack with one type of items.
    /// </summary>
    /// <param name="typeToConvert">A type that <see cref="CanConvert"/> accepted.</param>
    /// <param name="options">Not used here.</param>
    public override JsonConverter CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        return (JsonConverter)Activator.CreateInstance(typeof(StackConverter<>).MakeGenericType(typeToConvert.GetGenericArguments()));
    }

    /// <summary>
    /// Reads and writes one type of stack, as an array with the top item first.
    /// </summary>
    private sealed class StackConverter<T> : JsonConverter<Stack<T>>
    {
        /// <summary>
        /// Reads the array and pushes its items from last to first, so the first one ends up on top again.
        /// </summary>
        /// <param name="reader">The JSON, at the start of the array.</param>
        /// <param name="typeToConvert">The stack type.</param>
        /// <param name="options">The serializer's options, passed on for the items.</param>
        public override Stack<T> Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options
        )
        {
            List<T> items = JsonSerializer.Deserialize<List<T>>(
                ref reader,
                options
            );
            var stack = new Stack<T>(items?.Count ?? 0);
            for (int i = (items?.Count ?? 0) - 1; i >= 0; i--)
            {
                stack.Push(items[i]);
            }

            return stack;
        }

        /// <summary>
        /// Writes the items from top to bottom.
        /// </summary>
        /// <param name="writer">The JSON writer to write to.</param>
        /// <param name="value">The stack to write; it is not changed.</param>
        /// <param name="options">The serializer's options, passed on for the items.</param>
        public override void Write(
            Utf8JsonWriter writer,
            Stack<T> value,
            JsonSerializerOptions options
        )
        {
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
                writer.WriteStartArray();
                foreach (T item in value)
                {
                    JsonSerializer.Serialize(
                        writer,
                        item,
                        options
                    );
                }

                writer.WriteEndArray();
            }
            finally
            {
                CycleGuard.Exit();
            }
        }
    }
}
