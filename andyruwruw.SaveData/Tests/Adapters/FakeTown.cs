using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Assets;
using Core.Items;

namespace GoGoTownMods.Tests.SaveDataProps;

/// <summary>
/// The running game: its types, its actors, and their components.
/// </summary>
public sealed class FakeTown
{
    private readonly Dictionary<Type, Dictionary<int, FakeComponent>> _tables = new();

    public static FakeTown Now { get; set; }

    public AssetManager Assets { get; } = new();

    public ActorManager Actors { get; } = new();

    public AchievementStats Stats { get; } = new();

    public bool IsLevelLoaded { get; set; } = true;

    /// <summary>The game's list of all components of one type, by actor ID.</summary>
    public Dictionary<int, FakeComponent> Table(Type component)
    {
        if (!_tables.TryGetValue(
            component,
            out Dictionary<int, FakeComponent> table
        ))
        {
            _tables[component] = table = new Dictionary<int, FakeComponent>();
        }

        return table;
    }

    /// <summary>The component itself, not a copy like the game's own method returns.</summary>
    public T Get<T>(int actorId)
        where T : FakeComponent
    {
        return (T)Table(typeof(T)).GetValueOrDefault(actorId);
    }

    /// <summary>Gives a new actor the components its type calls for.</summary>
    public void AddComponents(Actor actor)
    {
        Add(
            actor,
            new PositionModule.Component()
        );
        Add(
            actor,
            new FootprintModule.Component()
        );
        Add(
            actor,
            new VisualModule.Component()
        );
        if (actor.ActorType is ConstructionActorType)
        {
            Add(
                actor,
                new ConstructionActorType.Component()
            );
        }

        foreach (ActorModule module in actor.ActorType.Modules)
        {
            switch (module)
            {
                case StorageModule storage:
                    var items = new ActorItemStorage
                    {
                        m_size = storage.m_storageSize,
                        m_maxQuantity = storage.m_maxQuantity,
                    };
                    items.RefreshArea();
                    Add(
                        actor,
                        new StorageModule.Component { StoredItems = items }
                    );
                    break;
                case DockModule:
                    Add(
                        actor,
                        new DockModule.Component()
                    );
                    break;
                case ItemModule:
                    Add(
                        actor,
                        new ItemModule.Component()
                    );
                    break;
            }
        }
    }

    public void Add(
        Actor actor,
        FakeComponent component
    )
    {
        component.ActorId = actor.Id;
        Table(component.GetType())[actor.Id] = component;
        actor.ComponentTypes.Add(new Il2CppSystem.Type(component.GetType()));
    }
}
