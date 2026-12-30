using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Calls methods of the game by name, for generic types with structs, where the interop methods pass wrong addresses.
/// </summary>
internal static class NativeCall
{
    /// <summary>
    /// The methods found so far.
    /// </summary>
    private static readonly Dictionary<(IntPtr Class, string Name, int Count), IntPtr> Methods = new();

    /// <summary>
    /// Calls a method and returns its result, a boxed one for structs, or zero for none.
    /// </summary>
    /// <param name="type">The native class that has the method.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="target">
    /// The object to call it on, the unboxed data for a struct, or zero for a static method.
    /// </param>
    /// <param name="arguments">For each argument the object itself, or the address of the value for a struct.</param>
    public static unsafe IntPtr Invoke(
        IntPtr type,
        string name,
        IntPtr target,
        params IntPtr[] arguments
    )
    {
        IntPtr method = Find(
            type,
            name,
            arguments.Length
        );
        void** passed = stackalloc void*[Math.Max(
            arguments.Length,
            1
        )];
        for (int i = 0; i < arguments.Length; i++)
        {
            passed[i] = (void*)arguments[i];
        }

        IntPtr exception = IntPtr.Zero;
        IntPtr result = IL2CPP.il2cpp_runtime_invoke(
            method,
            target,
            passed,
            ref exception
        );
        Il2CppException.RaiseExceptionIfNecessary(exception);
        return result;
    }

    /// <summary>
    /// Whether a class has a method of its own by a name.
    /// </summary>
    /// <param name="type">The native class.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="count">The number of its parameters.</param>
    public static bool Has(
        IntPtr type,
        string name,
        int count
    )
    {
        return IL2CPP.il2cpp_class_get_method_from_name(
            type,
            name,
            count
        ) != IntPtr.Zero;
    }

    /// <summary>
    /// Finds a method, or throws when the class doesn't have it.
    /// </summary>
    /// <param name="type">The native class.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="count">The number of its parameters.</param>
    private static IntPtr Find(
        IntPtr type,
        string name,
        int count
    )
    {
        if (!Methods.TryGetValue(
            (type, name, count),
            out IntPtr method
        ))
        {
            method = IL2CPP.il2cpp_class_get_method_from_name(
                type,
                name,
                count
            );
            if (method == IntPtr.Zero)
            {
                throw new MissingMethodException($"The game has no {name} with {count} parameters here.");
            }

            Methods[(type, name, count)] = method;
        }

        return method;
    }
}
