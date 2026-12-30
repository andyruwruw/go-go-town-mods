using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Commands;
using Core.Serialization;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Props;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Reads and writes what an actor's modules hold, with the game's own serializer, and what players put in or on it.
/// </summary>
internal sealed class ActorState
{
    /// <summary>
    /// The components that follow from the spot, the rotation, and the variation, so they are not stored.
    /// </summary>
    private static readonly HashSet<string> ComesFromTheSpot = new(StringComparer.Ordinal)
    {
        NameOf(Il2CppType.Of<PositionModule.Component>()),
        NameOf(Il2CppType.Of<FootprintModule.Component>()),
        NameOf(Il2CppType.Of<VisualModule.Component>()),
    };

    /// <summary>
    /// Gets a line for each component that could not be read, and each item or decor that could not be created.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Every type of item and decor in the game by GUID, read on first use.
    /// </summary>
    private Dictionary<string, ActorType> _looseTypes;

    /// <summary>
    /// Starts with a log.
    /// </summary>
    /// <param name="log">
    /// Gets a line for each component that could not be read, and each item or decor that could not be created.
    /// </param>
    public ActorState(ISaveDataLog log)
    {
        _log = log;
    }

    /// <summary>
    /// Lists the types of an actor's components.
    /// </summary>
    /// <param name="actor">The actor.</param>
    public static List<Il2CppSystem.Type> TypesOf(Actor actor)
    {
        var types = new List<Il2CppSystem.Type>();
        foreach (Il2CppSystem.Type type in actor.ComponentTypes)
        {
            types.Add(type);
        }

        return types;
    }

    /// <summary>
    /// Returns the full name of a type.
    /// </summary>
    /// <param name="type">The type.</param>
    private static string NameOf(Il2CppSystem.Type type)
    {
        return type.FullName;
    }

    /// <summary>
    /// Returns the GUID of an actor's type.
    /// </summary>
    /// <param name="actor">The actor.</param>
    private static string TypeOf(Actor actor)
    {
        return actor.ActorType.GUID.ToString();
    }

    /// <summary>
    /// Stores how a player turned a piece of decor, and which look they chose. All other parts follow their object.
    /// </summary>
    /// <param name="actorId">The actor ID of the decor.</param>
    /// <param name="record">The record to fill.</param>
    private static void ReadPlacement(
        int actorId,
        ActorRecord record
    )
    {
        if (FootprintModule.Components.Has(actorId))
        {
            record.Rotation = FootprintModule.Components.Get(actorId).LocalRotation;
        }

        VisualModule.VisualModeSelectable.TryGetVariationIndex(
            actorId,
            out int variation
        );
        record.Variation = variation;
    }

    /// <summary>
    /// Finds the stored parts that a new actor already has, because the game made them along with it.
    /// </summary>
    /// <param name="actor">The new actor.</param>
    /// <param name="record">Its record.</param>
    private static Dictionary<ActorRecord, Actor> PartsOf(
        Actor actor,
        ActorRecord record
    )
    {
        var found = new Dictionary<ActorRecord, Actor>();
        List<Actor> parts = ActorParts.Of(
            actor,
            false
        );
        foreach (ActorRecord stored in record.Parts)
        {
            Actor part = parts.Find(part => TypeOf(part) == stored.Type);
            if (part != null)
            {
                parts.Remove(part);
                found[stored] = part;
            }
        }

        return found;
    }

    /// <summary>
    /// Docks a piece of decor where it was before.
    /// </summary>
    /// <param name="dockId">The actor ID of the object it was docked on, with its components restored.</param>
    /// <param name="stored">The record of the decor.</param>
    /// <param name="decorId">The actor ID it has now.</param>
    private static void Dock(
        int dockId,
        ActorRecord stored,
        int decorId
    )
    {
        DockGrid grid = DockModule.Components.Has(dockId) ? DockModule.Components.Get(dockId).Grid : null;
        int place = 0;
        if (grid?.TryGetActorIndex(
            stored.Actor,
            out place
        ) != true)
        {
            throw new InvalidOperationException("The object has no place for it any more.");
        }

        // The place still counts as taken by the decor itself.
        grid.Remove(stored.Actor);
        if (!DockModule.Component.TryDockItem(
            decorId,
            stored.Rotation,
            PartIds.Any,
            dockId,
            place
        ))
        {
            throw new InvalidOperationException("The game refused it.");
        }
    }

    /// <summary>
    /// Puts the created items of an actor into its storage, and attaches those that were docked on it.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="record">Its record.</param>
    /// <param name="items">Its items by their old ID.</param>
    private static void Attach(
        Actor actor,
        ActorRecord record,
        Dictionary<int, Actor> items
    )
    {
        if (items.Count == 0)
        {
            return;
        }

        List<int> stored = record.Stored.Where(items.ContainsKey).ToList();
        if (stored.Count > 0 && StorageModule.Components.Has(actor.Id))
        {
            StorageContents.Put(
                actor.Id,
                stored.Select(id => items[id])
            );
        }

        foreach (int docked in items.Keys.Except(record.Stored))
        {
            Actor.AddChild(
                actor.Id,
                items[docked].Id
            );
        }
    }

    /// <summary>
    /// Replaces one component with its stored state.
    /// </summary>
    /// <param name="actorId">The actor's ID.</param>
    /// <param name="table">The list the component is in.</param>
    /// <param name="stored">Its state in the game's format.</param>
    /// <param name="version">The game's version number of that format.</param>
    private static void Apply(
        int actorId,
        ComponentTable table,
        byte[] stored,
        int version
    )
    {
        Il2CppSystem.Object component = table.Get(actorId);
        var site = component.TryCast<ConstructionActorType.Component>();
        int siteStorage = site?.StorageActor ?? 0;
        var storage = component.TryCast<StorageModule.Component>();
        int most = storage?.StoredItems?.m_maxQuantity ?? 0;
        var reader = new SerializerRead();
        reader.Init(new Il2CppStructArray<byte>(stored));
        reader.Version = version;
        Serialize(
            table,
            component,
            reader
        );
        if (site != null)
        {
            // The site's storage is a new actor, which may have a new ID.
            site.StorageActor = siteStorage;
        }

        if (storage?.StoredItems != null)
        {
            // The game doesn't store this limit.
            storage.StoredItems.m_maxQuantity = most;
        }

        table.Set(
            actorId,
            component
        );
    }

    /// <summary>
    /// Turns a component into the game's format.
    /// </summary>
    /// <param name="table">The list the component is in.</param>
    /// <param name="component">The component.</param>
    private static byte[] Write(
        ComponentTable table,
        Il2CppSystem.Object component
    )
    {
        var writer = new SerializerWrite();
        writer.Version = (int)SerializationVersion.LatestMasterVersion;
        Serialize(
            table,
            component,
            writer
        );
        writer.BinaryWriter.Flush();
        return writer.MemoryStream.ToArray();
    }

    /// <summary>
    /// Lets a component read or write itself.
    /// </summary>
    /// <param name="table">The list the component is in.</param>
    /// <param name="component">The component.</param>
    /// <param name="serializer">The game's reader or writer.</param>
    private static void Serialize(
        ComponentTable table,
        Il2CppSystem.Object component,
        Serializer serializer
    )
    {
        NativeCall.Invoke(
            table.ComponentClass,
            "SerializeChild",
            IL2CPP.il2cpp_object_unbox(component.Pointer),
            serializer.Pointer
        );
    }

    /// <summary>
    /// Stores the components of an actor, its parts, and its items in its record.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="record">The record to fill.</param>
    public void Read(
        Actor actor,
        ActorRecord record
    )
    {
        record.Version = (int)SerializationVersion.LatestMasterVersion;
        foreach (Il2CppSystem.Type type in TypesOf(actor))
        {
            var table = new ComponentTable(type);
            Il2CppSystem.Object component = ComesFromTheSpot.Contains(NameOf(type)) ? null : table.Get(actor.Id);
            if (component != null)
            {
                record.Components[NameOf(type)] = Convert.ToBase64String(StorageContents.WithoutItems(
                    component,
                    () => Write(
                        table,
                        component
                    )
                ));
            }
        }

        record.Stored = StorageContents.IdsIn(actor.Id);
        foreach (Actor child in ActorParts.Of(
            actor,
            false
        ))
        {
            var stored = new ActorRecord
            {
                Actor = child.Id,
                Type = TypeOf(child),
            };
            if (ActorParts.IsDecor(child))
            {
                ReadPlacement(
                    child.Id,
                    stored
                );
            }

            Read(
                child,
                stored
            );
            (ActorParts.IsItem(child) ? record.Items : record.Parts).Add(stored);
        }
    }

    /// <summary>
    /// Gives an actor and its parts the components, items, and decor from its record. What can't be read keeps its
    /// fresh state.
    /// </summary>
    /// <param name="actor">The actor, already created.</param>
    /// <param name="record">The record.</param>
    /// <param name="position">Where the object stands.</param>
    public void Apply(
        Actor actor,
        ActorRecord record,
        PositionModule.Component.LevelPosition position
    )
    {
        Dictionary<ActorRecord, Actor> parts = PartsOf(
            actor,
            record
        );

        // Before the components, which refer to them by ID.
        Dictionary<int, Actor> items = CreateLoose(
            record.Items,
            position
        );
        List<ActorRecord> decor = record.Parts.Where(part => !parts.ContainsKey(part) && IsStoredDecor(
            record,
            part
        )).ToList();
        Dictionary<int, Actor> placed = CreateLoose(
            decor,
            position
        );

        Dictionary<string, Il2CppSystem.Type> own = TypesOf(actor).ToDictionary(NameOf);
        foreach ((string name, string stored) in record.Components)
        {
            Restore(
                actor,
                record,
                name,
                stored,
                own.GetValueOrDefault(name)
            );
        }

        foreach ((ActorRecord stored, Actor part) in parts)
        {
            Apply(
                part,
                stored,
                position
            );
        }

        try
        {
            Attach(
                actor,
                record,
                items
            );
        }
        catch (Exception ex)
        {
            _log.Error($"{record.Type}: its items could not be put back, so they may lie on the floor. {ExceptionText.Of(ex)}");
        }

        foreach (ActorRecord stored in decor.Where(stored => placed.ContainsKey(stored.Actor)))
        {
            try
            {
                Dock(
                    actor.Id,
                    stored,
                    placed[stored.Actor].Id
                );
            }
            catch (Exception ex)
            {
                _log.Error($"{record.Type}: decor of type {stored.Type} could not be put back in its place, so it may lie on the floor. {ExceptionText.Of(ex)}");
            }
        }
    }

    /// <summary>
    /// Gives an actor one stored component back, also one that was added while it stood there, such as paint.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="record">Its record.</param>
    /// <param name="name">The full name of the component's type.</param>
    /// <param name="stored">The component's state as Base64.</param>
    /// <param name="own">The component's type when the new actor already has one, or null.</param>
    private void Restore(
        Actor actor,
        ActorRecord record,
        string name,
        string stored,
        Il2CppSystem.Type own
    )
    {
        ComponentTable added = null;
        try
        {
            var table = new ComponentTable(own ?? ComponentTable.TypeOf(name));
            if (own == null)
            {
                table.Add(actor);
                added = table;
            }

            Apply(
                actor.Id,
                table,
                Convert.FromBase64String(stored),
                record.Version
            );
            if (added?.IsValid(actor.Id) == false)
            {
                throw new InvalidOperationException("It doesn't belong on this object any more.");
            }
        }
        catch (Exception ex)
        {
            added?.Drop(actor);
            _log.Error($"{record.Type}: {name} could not be restored, so it starts fresh. {ExceptionText.Of(ex)}");
        }
    }

    /// <summary>
    /// Whether a stored part is decor a player put there. Any other part that is missing belonged to an older version
    /// of the mod, which is logged.
    /// </summary>
    /// <param name="record">The record of the object.</param>
    /// <param name="part">The record of a part the new object doesn't have.</param>
    private bool IsStoredDecor(
        ActorRecord record,
        ActorRecord part
    )
    {
        if (LooseTypes().TryGetValue(
            part.Type,
            out ActorType type
        ) && type.TryCast<DockableActorType>() != null)
        {
            return true;
        }

        _log.Warning($"{record.Type}: it no longer has a part of type {part.Type}, so what that part held is gone.");
        return false;
    }

    /// <summary>
    /// Creates stored items or decor again, with their old IDs if those are still free, and returns them by their old
    /// ID.
    /// </summary>
    /// <param name="records">The stored items or decor.</param>
    /// <param name="position">Where to create them.</param>
    private Dictionary<int, Actor> CreateLoose(
        List<ActorRecord> records,
        PositionModule.Component.LevelPosition position
    )
    {
        var created = new Dictionary<int, Actor>();
        foreach (ActorRecord record in records)
        {
            try
            {
                created[record.Actor] = CreateLoose(
                    record,
                    position
                );
            }
            catch (Exception ex)
            {
                _log.Error($"An item or decor of type {record.Type} could not be created, so it is gone. {ExceptionText.Of(ex)}");
            }
        }

        return created;
    }

    /// <summary>
    /// Creates one stored item or piece of decor, not yet in or on anything.
    /// </summary>
    /// <param name="record">What was stored.</param>
    /// <param name="position">Where to create it.</param>
    private Actor CreateLoose(
        ActorRecord record,
        PositionModule.Component.LevelPosition position
    )
    {
        ActorManager actors = ActorManager.Instance;
        Actor created = actors.CreateActorWithPosition(
            LooseTypes()[record.Type],
            position,
            a_specificId: actors.HasActor(record.Actor) ? PartIds.Any : record.Actor
        ) ?? throw new InvalidOperationException("The game did not create it.");
        if (ActorParts.IsDecor(created))
        {
            CMD_Build_Place.TryApplyVisualVariation(
                created,
                record.Variation
            );
        }

        Apply(
            created,
            record,
            position
        );
        return created;
    }

    /// <summary>
    /// Finds every type of item and decor in the game.
    /// </summary>
    private Dictionary<string, ActorType> LooseTypes()
    {
        if (_looseTypes != null)
        {
            return _looseTypes;
        }

        _looseTypes = new Dictionary<string, ActorType>(StringComparer.Ordinal);
        foreach (Il2CppSystem.Type kind in new[] { Il2CppType.Of<ItemActorType>(), Il2CppType.Of<DockableActorType>() })
        {
            foreach (UnityEngine.Object found in Resources.FindObjectsOfTypeAll(kind))
            {
                ActorType type = found?.TryCast<ActorType>();
                // Not "!= null", which calls the game's own operator, and that throws for null.
                if (type?.GUID is not null)
                {
                    _looseTypes[type.GUID.ToString()] = type;
                }
            }
        }

        return _looseTypes;
    }
}
