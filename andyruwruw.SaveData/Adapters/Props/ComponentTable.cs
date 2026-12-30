using System;
using Core.Actors;
using Il2CppInterop.Runtime;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// The game's list of all components of one type, by actor ID.
///
/// Reads and writes whole components of any type, which the generated classes of the game can't do for types that are
/// only known at run time.
/// </summary>
internal sealed class ComponentTable
{
    /// <summary>
    /// The type of the components.
    /// </summary>
    private readonly Il2CppSystem.Type _type;

    /// <summary>
    /// The game's dictionary.
    /// </summary>
    private readonly Il2CppSystem.Object _table;

    /// <summary>
    /// The dictionary's class.
    /// </summary>
    private readonly IntPtr _tableClass;

    /// <summary>
    /// Finds the list for a type of component.
    /// </summary>
    /// <param name="component">The component's type.</param>
    public unsafe ComponentTable(Il2CppSystem.Type component)
    {
        _type = component;
        ComponentClass = IL2CPP.il2cpp_class_from_system_type(component.Pointer);
        IntPtr field = IL2CPP.il2cpp_class_get_field_from_name(
            ComponentClass,
            "Components"
        );
        if (field == IntPtr.Zero)
        {
            throw new MissingFieldException($"The game has no list of {component.FullName}.");
        }

        IntPtr collection;
        IL2CPP.il2cpp_runtime_class_init(ComponentClass);
        IL2CPP.il2cpp_field_static_get_value(
            field,
            &collection
        );
        _table = new Il2CppSystem.Object(NativeCall.Invoke(
            IL2CPP.il2cpp_object_get_class(collection),
            "get_Actors",
            collection
        ));
        _tableClass = IL2CPP.il2cpp_object_get_class(_table.Pointer);
    }

    /// <summary>
    /// Finds a type of component by its full name, or throws when the game no longer has it.
    /// </summary>
    /// <param name="name">The full name, such as "Core.Actors.Modules.PositionModule+Component".</param>
    public static Il2CppSystem.Type TypeOf(string name)
    {
        string[] names = name.Split('+');
        int dot = names[0].LastIndexOf('.');
        IntPtr found = IL2CPP.GetIl2CppClass(
            "DWC.Core.dll",
            names[0].Substring(
                0,
                Math.Max(
                    dot,
                    0
                )
            ),
            names[0].Substring(dot + 1)
        );
        for (int i = 1; i < names.Length && found != IntPtr.Zero; i++)
        {
            found = IL2CPP.GetIl2CppNestedType(
                found,
                names[i]
            );
        }

        return found == IntPtr.Zero
            ? throw new TypeLoadException($"The game no longer has {name}.")
            : Il2CppType.TypeFromPointer(
                found,
                name
            );
    }

    /// <summary>
    /// The class of the components.
    /// </summary>
    public IntPtr ComponentClass { get; }

    /// <summary>
    /// Gives an actor an empty component, the way the game does it for one that its type doesn't call for.
    /// </summary>
    /// <param name="actor">The actor, without a component of this type.</param>
    public unsafe void Add(Actor actor)
    {
        var component = new Il2CppSystem.Object(IL2CPP.il2cpp_object_new(ComponentClass));
        IntPtr data = IL2CPP.il2cpp_object_unbox(component.Pointer);
        int id = actor.Id;
        bool replace = false;
        NativeCall.Invoke(
            ComponentClass,
            "set_ActorId",
            data,
            (IntPtr)(&id)
        );
        NativeCall.Invoke(
            ComponentClass,
            "Add",
            data,
            (IntPtr)(&id),
            (IntPtr)(&replace)
        );
        actor.ComponentTypes.Add(_type);
    }

    /// <summary>
    /// Takes away what <see cref="Add"/> gave an actor.
    /// </summary>
    /// <param name="actor">The actor.</param>
    public void Drop(Actor actor)
    {
        Remove(actor.Id);
        actor.ComponentTypes.Remove(_type);
    }

    /// <summary>
    /// Whether the game considers an actor's component usable. It removes all others when it loads a save.
    /// </summary>
    /// <param name="actorId">The ID of an actor that has one.</param>
    public unsafe bool IsValid(int actorId)
    {
        // Types without this method have no condition.
        return !NativeCall.Has(
            ComponentClass,
            "IsValidComponent",
            0
        ) || *(bool*)IL2CPP.il2cpp_object_unbox(NativeCall.Invoke(
            ComponentClass,
            "IsValidComponent",
            IL2CPP.il2cpp_object_unbox(Get(actorId).Pointer)
        ));
    }

    /// <summary>
    /// Returns a copy of an actor's component, or null when it has none.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    public unsafe Il2CppSystem.Object Get(int actorId)
    {
        IntPtr key = (IntPtr)(&actorId);
        IntPtr has = NativeCall.Invoke(
            _tableClass,
            "ContainsKey",
            _table.Pointer,
            key
        );
        return *(bool*)IL2CPP.il2cpp_object_unbox(has) ? new Il2CppSystem.Object(NativeCall.Invoke(
            _tableClass,
            "get_Item",
            _table.Pointer,
            key
        )) : null;
    }

    /// <summary>
    /// Adds or replaces an actor's component.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    /// <param name="component">The component, copied into the list.</param>
    public unsafe void Set(
        int actorId,
        Il2CppSystem.Object component
    )
    {
        NativeCall.Invoke(
            _tableClass,
            "set_Item",
            _table.Pointer,
            (IntPtr)(&actorId),
            IL2CPP.il2cpp_object_unbox(component.Pointer)
        );
    }

    /// <summary>
    /// Removes an actor's component without telling the game.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    public unsafe void Remove(int actorId)
    {
        NativeCall.Invoke(
            _tableClass,
            "Remove",
            _table.Pointer,
            (IntPtr)(&actorId)
        );
    }
}
