using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GoGoTownMods.SaveData.Core.Serialization;

/// <summary>
/// Finds mod data that contains itself, so it is written as null there instead of going around until the save fails.
///
/// The JSON serializer does this on its own, but misses loops that go through a converter that calls it again.
/// </summary>
internal static class CycleGuard
{
    /// <summary>
    /// The values being written right now, from the outside in, each with the converter that writes it.
    /// </summary>
    [ThreadStatic]
    private static List<(JsonConverter Converter, object Value)> _open;

    /// <summary>
    /// Notes that a converter starts to write a value, or returns false when it is writing that value already. Write
    /// null then, and don't call <see cref="Exit"/>.
    /// </summary>
    /// <param name="converter">The converter. Another one may write the same value inside it, which is no loop.</param>
    /// <param name="value">The value to write, never null.</param>
    public static bool TryEnter(
        JsonConverter converter,
        object value
    )
    {
        _open ??= new List<(JsonConverter Converter, object Value)>();
        if (_open.Exists(open => ReferenceEquals(
            open.Value,
            value
        ) && open.Converter == converter))
        {
            return false;
        }

        _open.Add((converter, value));
        return true;
    }

    /// <summary>
    /// Forgets the value noted last. Call it once for every <see cref="TryEnter"/> that returned true.
    /// </summary>
    public static void Exit()
    {
        _open.RemoveAt(_open.Count - 1);
    }
}
