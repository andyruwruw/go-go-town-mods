using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Commands;
using Core.Common;
using Core.Level;
using Core.Triggers;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Core.Props;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Keeps the actors of mods' props out of the game's saves, stores them next to the save, and creates them again when
/// it is loaded.
///
/// While the town runs they are ordinary actors, and the game does everything else with them.
/// </summary>
internal sealed class ActorKeeper
{
    /// <summary>
    /// The props mods added.
    /// </summary>
    private readonly ModdedProps _props;

    /// <summary>
    /// Finds levels and positions.
    /// </summary>
    private readonly LevelMap _map = new();

    /// <summary>
    /// Reads and writes what the actors hold.
    /// </summary>
    private readonly ActorState _state;

    /// <summary>
    /// Gets a line for each object that can't be stored or created.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Stored objects that don't stand in the town, by mod: their type is missing, or they could not be created.
    /// </summary>
    private readonly Dictionary<string, List<ActorRecord>> _absent = new(StringComparer.Ordinal);

    /// <summary>
    /// Those of them that are still to be created.
    /// </summary>
    private readonly Dictionary<string, List<ActorRecord>> _waiting = new(StringComparer.Ordinal);

    /// <summary>
    /// The old IDs for the parts of the object that is being created right now, or null.
    /// </summary>
    private PartIds _partIds;

    /// <summary>
    /// Starts without a town.
    /// </summary>
    /// <param name="props">The props mods added.</param>
    /// <param name="log">Gets a line for each object that can't be stored or created.</param>
    public ActorKeeper(
        ModdedProps props,
        ISaveDataLog log
    )
    {
        _props = props;
        _log = log;
        _state = new ActorState(log);
    }

    /// <summary>
    /// Takes an actor and its parts out of every list of the game that is saved.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="holdOut">Puts everything back after the save.</param>
    private static void TakeOut(
        Actor actor,
        SaveHoldOut holdOut
    )
    {
        int id = actor.Id;
        foreach (Actor part in ActorParts.Of(
            actor,
            false
        ))
        {
            TakeOut(
                part,
                holdOut
            );
        }

        foreach (Actor visitor in ActorParts.Of(
            actor,
            true
        ))
        {
            holdOut.TakeOut(
                () => visitor.m_parentId = -1,
                () => visitor.m_parentId = id
            );
        }

        foreach (Il2CppSystem.Type type in ActorState.TypesOf(actor))
        {
            var table = new ComponentTable(type);
            Il2CppSystem.Object component = table.Get(id);
            if (component != null)
            {
                holdOut.TakeOut(
                    () => table.Remove(id),
                    () => table.Set(
                        id,
                        component
                    )
                );
            }
        }

        TakeOutOfZones(
            actor,
            holdOut
        );
        ActorManager actors = ActorManager.Instance;
        if (actors.TryGetActor(
            actor.ParentId,
            out Actor parent
        ) && parent != null)
        {
            Il2CppSystem.Collections.Generic.List<int> all = parent.m_children;
            holdOut.TakeOut(
                () => parent.m_children = Without(
                    all,
                    id
                ),
                () => parent.m_children = all
            );
        }

        if (actors.m_actorsByType.TryGetValue(
            actor.ActorType,
            out Il2CppSystem.Collections.Generic.HashSet<int> sameType
        ) && sameType.Contains(id))
        {
            holdOut.TakeOut(
                () => sameType.Remove(id),
                () => sameType.Add(id)
            );
        }

        holdOut.TakeOut(
            () => actors.m_actors.Remove(id),
            () => actors.m_actors[id] = actor
        );
    }

    /// <summary>
    /// Takes an actor out of the lists of the zones it stands in, such as a shop.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="holdOut">Puts it back after the save.</param>
    private static void TakeOutOfZones(
        Actor actor,
        SaveHoldOut holdOut
    )
    {
        int id = actor.Id;
        Il2CppSystem.Collections.Generic.HashSet<int> zones = actor.m_zones;
        if (zones == null)
        {
            return;
        }

        foreach (int zone in zones)
        {
            // Most zones, such as shops, have no list of what is inside.
            Il2CppSystem.Collections.Generic.HashSet<int> inside = TriggerZoneModule.Components.Has(zone)
                ? TriggerZoneModule.Components.Get(zone).CurrentTriggers
                : null;
            if (inside?.Contains(id) == true)
            {
                holdOut.TakeOut(
                    () => inside.Remove(id),
                    () => inside.Add(id)
                );
            }
        }
    }

    /// <summary>
    /// Copies a list of actors without one of them.
    /// </summary>
    /// <param name="all">The list.</param>
    /// <param name="left">The ID to leave out.</param>
    private static Il2CppSystem.Collections.Generic.List<int> Without(
        Il2CppSystem.Collections.Generic.List<int> all,
        int left
    )
    {
        var others = new Il2CppSystem.Collections.Generic.List<int>();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != left)
            {
                others.Add(all[i]);
            }
        }

        return others;
    }

    /// <summary>
    /// Returns every actor of a type, also those the game is about to destroy.
    /// </summary>
    /// <param name="type">The type.</param>
    private static List<Actor> ActorsOf(ActorType type)
    {
        var found = new Il2CppSystem.Collections.Generic.List<Actor>();
        ActorManager.Instance?.GetActorsOfType(
            type,
            ref found
        );
        var actors = new List<Actor>();
        for (int i = 0; i < found.Count; i++)
        {
            actors.Add(found[i]);
        }

        return actors;
    }

    /// <summary>
    /// Finds a construction site of the game by its GUID.
    /// </summary>
    /// <param name="id">The GUID.</param>
    private static ConstructionActorType FindSite(string id)
    {
        Il2CppSystem.Collections.Generic.List<ScriptableObjectWithGUID> sites =
            AssetManager.Instance.m_scriptableObjects[Il2CppType.Of<ConstructionActorType>()];
        for (int i = 0; i < sites.Count; i++)
        {
            if (sites[i].GUID.ToString() == id)
            {
                return sites[i].Cast<ConstructionActorType>();
            }
        }

        throw new InvalidOperationException("The game no longer has its construction site.");
    }

    /// <summary>
    /// Tells a new construction site what is being built there, before the game reads its size.
    /// </summary>
    /// <param name="site">The site.</param>
    /// <param name="target">The type that will stand there.</param>
    private static void SetTarget(
        Actor site,
        PropActorType target
    )
    {
        ConstructionActorType.Component component = ConstructionActorType.Components.Get(site.Id);
        component.Target = target;
        new ComponentTable(Il2CppType.Of<ConstructionActorType.Component>()).Set(
            site.Id,
            component
        );
    }

    /// <summary>
    /// Whether stored objects are still to be created.
    /// </summary>
    public bool IsWaiting => _waiting.Values.Any(waiting => waiting.Count > 0);

    /// <summary>
    /// Takes over what one mod had in the town that was just loaded.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="data">Its stored objects.</param>
    public void Start(
        string modId,
        ActorsData data
    )
    {
        _absent[modId] = data.Actors.ToList();
        _waiting[modId] = data.Actors.ToList();

        // New actors must not take the IDs of objects, parts, and items that come later.
        ActorManager.s_actorId = Math.Max(
            ActorManager.s_actorId,
            data.Actors.SelectMany(record => record.WithContents()).Select(record => record.Actor + 1).DefaultIfEmpty().Max()
        );
    }

    /// <summary>
    /// Returns the ID an actor the game is about to create had before, or <see cref="PartIds.Any"/> when it is not a
    /// part of a stored object.
    /// </summary>
    /// <param name="type">The type of the new actor.</param>
    public int OldIdOf(ActorType type)
    {
        return _partIds == null ? PartIds.Any : _partIds.Take(
            type.GUID.ToString(),
            id => ActorManager.Instance.HasActor(id)
        );
    }

    /// <summary>
    /// Forgets the town. The game removes the actors itself.
    /// </summary>
    public void Stop()
    {
        _absent.Clear();
        _waiting.Clear();
    }

    /// <summary>
    /// Creates the stored objects whose type is there and whose level is loaded.
    /// </summary>
    public void Tick()
    {
        foreach ((string modId, List<ActorRecord> waiting) in _waiting)
        {
            foreach (ActorRecord record in waiting.ToList())
            {
                ModdedProp modded = _props.Find($"{modId}/{record.Type}");
                if (modded == null || !_map.TryGetPosition(
                    record.Level,
                    new Vector2Int(
                        record.X,
                        record.Y
                    ),
                    out PositionModule.Component.LevelPosition position
                ))
                {
                    continue;
                }

                waiting.Remove(record);
                Actor actor;
                try
                {
                    actor = Create(
                        modded,
                        record,
                        position
                    );
                }
                catch (Exception ex)
                {
                    _log.Error($"{modded.Key} at ({record.X}, {record.Y}) could not be created. It stays stored and is tried again when the town is loaded the next time. {ExceptionText.Of(ex)}");
                    continue;
                }

                // It stands in the town now. Whatever fails from here on, storing it as missing too would double it.
                _absent[modId].Remove(record);
                Restore(
                    actor,
                    modded,
                    record,
                    position
                );
            }
        }
    }

    /// <summary>
    /// Stores everything of one mod that stands in the town, and takes it out of the save that is being written.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="data">Gets the records.</param>
    /// <param name="holdOut">Puts everything back after the save.</param>
    public void HoldOut(
        string modId,
        ActorsData data,
        SaveHoldOut holdOut
    )
    {
        data.Actors = _absent.TryGetValue(
            modId,
            out List<ActorRecord> absent
        ) ? absent.ToList() : new List<ActorRecord>();
        TakeOutTypes(
            modId,
            "its items in the build menu",
            PropInventory.TakeOut,
            holdOut
        );
        TakeOutTypes(
            modId,
            "how often its items were built",
            PropStats.TakeOut,
            holdOut
        );
        foreach ((Actor actor, ModdedProp modded) in Standing(modId))
        {
            string name = $"{modded.Id} ({actor.Id})";
            try
            {
                // One that was just deleted is still in the game's lists, so it only has to stay out of the save.
                if (!ActorManager.Instance.IsAwaitingDestruction(actor.Id))
                {
                    data.Actors.Add(RecordOf(
                        actor,
                        modded
                    ));
                }
            }
            catch (Exception ex)
            {
                // Still has to stay out of the game's save, which could not be loaded without the mod.
                _log.Error($"{modId}: {name} could not be stored, so it will be missing when this save is loaded. {ExceptionText.Of(ex)}");
            }

            holdOut.TryTakeOutTogether(
                name,
                () => TakeOut(
                    actor,
                    holdOut
                )
            );
        }
    }

    /// <summary>
    /// Takes the types of one mod out of a list of the game that is saved.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    /// <param name="what">Names the entries for the log.</param>
    /// <param name="takeOut">Takes types out of the list and returns a function that puts them back.</param>
    /// <param name="holdOut">Puts them back after the save.</param>
    private void TakeOutTypes(
        string modId,
        string what,
        Func<IEnumerable<ModdedProp>, Action> takeOut,
        SaveHoldOut holdOut
    )
    {
        Action putBack = null;
        holdOut.TryTakeOutTogether(
            what,
            () => holdOut.TakeOut(
                () => putBack = takeOut(_props.All.Where(modded => modded.ModId == modId)),
                () => putBack?.Invoke()
            )
        );
    }

    /// <summary>
    /// Finds everything of one mod that stands in the town, also what is still being built or about to be destroyed.
    /// </summary>
    /// <param name="modId">The mod's GUID.</param>
    private List<(Actor Actor, ModdedProp Type)> Standing(string modId)
    {
        var standing = new List<(Actor Actor, ModdedProp Type)>();
        foreach (ModdedProp modded in _props.All.Where(modded => modded.ModId == modId))
        {
            standing.AddRange(ActorsOf(modded.Type).Select(actor => (actor, modded)));
        }

        var sites = new Il2CppSystem.Collections.Generic.List<int>();
        ConstructionActorType.Components.GetActors(sites);
        for (int i = 0; i < sites.Count; i++)
        {
            if (ActorManager.Instance.TryGetActor(
                sites[i],
                out Actor site
            ) && site != null)
            {
                ModdedProp modded = _props.Of(ModdedProps.TargetOf(site));
                if (modded?.ModId == modId)
                {
                    standing.Add((site, modded));
                }
            }
        }

        return standing;
    }

    /// <summary>
    /// Describes an actor for the file.
    /// </summary>
    /// <param name="actor">The actor, or the construction site.</param>
    /// <param name="modded">The type it is or will be.</param>
    private ActorRecord RecordOf(
        Actor actor,
        ModdedProp modded
    )
    {
        if (!PositionModule.Component.TryGetGridPosition(
            actor.Id,
            out Vector2Int cell,
            out LevelData.Level level
        ))
        {
            throw new InvalidOperationException("It stands on no cell.");
        }

        VisualModule.VisualModeSelectable.TryGetVariationIndex(
            actor.Id,
            out int variation
        );
        var record = new ActorRecord
        {
            Actor = actor.Id,
            Type = modded.Id,
            Site = modded.Type.Pointer == actor.ActorType.Pointer ? null : actor.ActorType.GUID.ToString(),
            Level = _map.IdOf(level.LevelIndex),
            X = cell.x,
            Y = cell.y,
            Rotation = FootprintModule.Components.Get(actor.Id).Rotation,
            Variation = variation,
        };
        _state.Read(
            actor,
            record
        );
        return record;
    }

    /// <summary>
    /// Creates a stored object again, with its old ID if that is still free, but not yet with what it held.
    /// </summary>
    /// <param name="modded">Its type.</param>
    /// <param name="record">What was stored.</param>
    /// <param name="position">Where it stands.</param>
    private Actor Create(
        ModdedProp modded,
        ActorRecord record,
        PositionModule.Component.LevelPosition position
    )
    {
        ActorManager actors = ActorManager.Instance;
        int before = record.Actor;
        bool isSite = record.Site != null;
        _partIds = new PartIds(record);
        try
        {
            return actors.CreateActorWithPosition(
                isSite ? FindSite(record.Site) : modded.Type,
                position,
                -1,
                isSite ? (Action<Actor>)(site => SetTarget(
                    site,
                    modded.Type
                )) : null,
                string.Empty,
                actors.HasActor(before) ? PartIds.Any : before,
                false,
                false,
                false,
                record.Rotation
            ) ?? throw new InvalidOperationException("The game did not create it.");
        }
        finally
        {
            _partIds = null;
        }
    }

    /// <summary>
    /// Gives a created object back what it held. A step that fails doesn't keep the others from running.
    /// </summary>
    /// <param name="actor">The object.</param>
    /// <param name="modded">Its type.</param>
    /// <param name="record">What was stored.</param>
    /// <param name="position">Where it stands.</param>
    private void Restore(
        Actor actor,
        ModdedProp modded,
        ActorRecord record,
        PositionModule.Component.LevelPosition position
    )
    {
        Try(
            $"{modded.Key} could not be turned the way it stood",
            () => CMD_Build_Place.DoPositioning(
                actor,
                record.Rotation
            )
        );
        if (record.Site == null)
        {
            Try(
                $"{modded.Key} could not get its look back",
                () => CMD_Build_Place.TryApplyVisualVariation(
                    actor,
                    record.Variation
                )
            );
        }

        Try(
            $"{modded.Key} could not get back what it held",
            () => _state.Apply(
                actor,
                record,
                position
            )
        );
        if (actor.Id != record.Actor)
        {
            Try(
                $"{modded.ModId} failed to take in the new ID of {modded.Id}",
                () => modded.OnActorIdChanged(
                    record.Actor,
                    actor.Id
                )
            );
        }
    }

    /// <summary>
    /// Runs one step, and logs an error instead of throwing.
    /// </summary>
    /// <param name="failure">The start of the log line.</param>
    /// <param name="step">The step.</param>
    private void Try(
        string failure,
        Action step
    )
    {
        try
        {
            step();
        }
        catch (Exception ex)
        {
            _log.Error($"{failure}. {ExceptionText.Of(ex)}");
        }
    }
}
