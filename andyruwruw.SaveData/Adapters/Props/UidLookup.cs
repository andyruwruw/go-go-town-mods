using System;
using Core.Utils;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Uses the game's dictionaries whose keys are IDs. The generated classes would store a broken ID, because they pass
/// the address of the box around a struct instead of the struct.
/// </summary>
internal static class UidLookup
{
    /// <summary>
    /// Adds or replaces an object.
    /// </summary>
    /// <param name="dictionary">The game's dictionary.</param>
    /// <param name="key">The ID.</param>
    /// <param name="value">The object.</param>
    public static void Set(
        Il2CppObjectBase dictionary,
        UID key,
        Il2CppObjectBase value
    )
    {
        Call(
            dictionary,
            "set_Item",
            key,
            value.Pointer
        );
    }

    /// <summary>
    /// Adds or replaces a struct.
    /// </summary>
    /// <param name="dictionary">The game's dictionary.</param>
    /// <param name="key">The ID.</param>
    /// <param name="value">The struct in its box.</param>
    public static void SetStruct(
        Il2CppObjectBase dictionary,
        UID key,
        Il2CppObjectBase value
    )
    {
        Call(
            dictionary,
            "set_Item",
            key,
            IL2CPP.il2cpp_object_unbox(value.Pointer)
        );
    }

    /// <summary>
    /// Returns a value, a struct as a copy in a box, or null when there is none.
    /// </summary>
    /// <param name="dictionary">The game's dictionary.</param>
    /// <param name="key">The ID.</param>
    public static unsafe Il2CppSystem.Object Get(
        Il2CppObjectBase dictionary,
        UID key
    )
    {
        IntPtr has = Call(
            dictionary,
            "ContainsKey",
            key
        );
        return *(bool*)IL2CPP.il2cpp_object_unbox(has) ? new Il2CppSystem.Object(Call(
            dictionary,
            "get_Item",
            key
        )) : null;
    }

    /// <summary>
    /// Removes a value.
    /// </summary>
    /// <param name="dictionary">The game's dictionary.</param>
    /// <param name="key">The ID.</param>
    public static void Remove(
        Il2CppObjectBase dictionary,
        UID key
    )
    {
        Call(
            dictionary,
            "Remove",
            key
        );
    }

    /// <summary>
    /// Calls a method of the dictionary with an ID as its first argument.
    /// </summary>
    /// <param name="dictionary">The game's dictionary.</param>
    /// <param name="method">The method's name.</param>
    /// <param name="key">The ID.</param>
    /// <param name="value">The address of the second argument, if there is one.</param>
    private static IntPtr Call(
        Il2CppObjectBase dictionary,
        string method,
        UID key,
        params IntPtr[] value
    )
    {
        var arguments = new IntPtr[value.Length + 1];
        arguments[0] = IL2CPP.il2cpp_object_unbox(key.Pointer);
        value.CopyTo(
            arguments,
            1
        );
        return NativeCall.Invoke(
            IL2CPP.il2cpp_object_get_class(dictionary.Pointer),
            method,
            dictionary.Pointer,
            arguments
        );
    }
}
