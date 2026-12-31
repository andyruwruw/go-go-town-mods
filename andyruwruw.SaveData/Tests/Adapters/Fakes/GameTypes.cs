using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Core.Achievements;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Items;
using Core.Level;
using Core.Utils;
using GoGoTownMods.Tests.SaveDataProps;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

#pragma warning disable IDE1006 // The game's own names.

// Stand-ins for the game types that props of mods are stored and created with, with the game's names and parameters.
// They work on FakeTown.Now, and are stricter than the game: an ID that is used twice or belongs to nothing throws.
public sealed class AchievementStats
{
    public static AchievementStats Instance => FakeTown.Now.Stats;

    public Il2CppSystem.Collections.Generic.Dictionary<AchievementStatUnlock.ECode, Il2CppSystem.Collections.Generic.Dictionary<ScriptableObjectWithGUID, int>> m_actorTypeStats { get; } = new();
}

namespace Core.Achievements
{
    public static class AchievementStatUnlock
    {
        public enum ECode
        {
            NONE,
            BUILD_DOCKABLE,
            PAINT_OBJECT,
        }
    }
}

namespace Core.Utils
{
    public sealed class UID : Il2CppSystem.Object
    {
        private readonly string _hex;

        private UID(string hex)
        {
            _hex = hex;
        }

        // The interop classes of the game's structs throw when one side is null.
        public static bool operator ==(
            UID left,
            UID right
        )
        {
            return left.Equals(right ?? throw new System.NullReferenceException());
        }

        public static bool operator !=(
            UID left,
            UID right
        )
        {
            return !(left == right);
        }

        public static UID Create(string hex)
        {
            return new UID(hex);
        }

        public override bool Equals(object obj)
        {
            return obj is UID other && other._hex == _hex;
        }

        public override string ToString()
        {
            return _hex;
        }

        public override int GetHashCode()
        {
            return _hex.GetHashCode();
        }
    }
}

namespace Core.Common
{
    public class ScriptableObjectWithGUID : ScriptableObject
    {
        public UID GUID { get; set; }

        public bool m_hashCached { get; set; }

        public void UpdateName()
        {
        }
    }
}

namespace Core.Level
{
    public class LevelData : ScriptableObjectWithGUID
    {
        public struct Level
        {
            public int LevelIndex { get; set; }
        }
    }
}

namespace Core.Assets
{
    public sealed class AssetManager
    {
        public static AssetManager Instance => FakeTown.Now?.Assets;

        /// <summary>Everything the game has loaded.</summary>
        public List<ScriptableObjectWithGUID> All { get; } = new();

        public Dictionary<Il2CppSystem.Type, Il2CppSystem.Collections.Generic.List<ScriptableObjectWithGUID>> m_scriptableObjects { get; } = new();

        public Dictionary<UID, ScriptableObjectWithGUID> m_uidToSO { get; } = new();

        public Dictionary<int, ScriptableObjectWithGUID> m_indexToSO { get; } = new();

        public Dictionary<ScriptableObjectWithGUID, int> m_soToIndex { get; } = new();

        public Dictionary<int, LevelData> m_indexToLevelSO { get; } = new();

        public bool IsDone => true;

        public LevelData GetLevelSOByLevelIndex(int a_levelIndex)
        {
            return m_indexToLevelSO.GetValueOrDefault(a_levelIndex);
        }

        public void Add(ScriptableObjectWithGUID asset)
        {
            var type = new Il2CppSystem.Type(asset.GetType());
            if (!m_scriptableObjects.ContainsKey(type))
            {
                m_scriptableObjects[type] = new Il2CppSystem.Collections.Generic.List<ScriptableObjectWithGUID>();
            }

            All.Add(asset);
            m_scriptableObjects[type].Add(asset);
            m_soToIndex[asset] = m_indexToSO.Count;
            m_indexToSO[m_indexToSO.Count] = asset;
        }
    }
}

namespace Core.Serialization
{
    public class Serializer : Il2CppSystem.Object
    {
        public int Version { get; set; }

        public MemoryBytes MemoryStream { get; } = new();

        public BinaryWriter BinaryWriter => MemoryStream.Writer;

        public sealed class MemoryBytes
        {
            private readonly MemoryStream _stream = new();

            public MemoryBytes()
            {
                Writer = new BinaryWriter(_stream);
            }

            public BinaryWriter Writer { get; }

            public Il2CppStructArray<byte> ToArray()
            {
                return new Il2CppStructArray<byte>(_stream.ToArray());
            }
        }
    }

    public sealed class SerializerWrite : Serializer
    {
    }

    public sealed class SerializerRead : Serializer
    {
        public BinaryReader Reader { get; private set; }

        public void Init(Il2CppStructArray<byte> a_bytes)
        {
            Reader = new BinaryReader(new MemoryStream(a_bytes.Items));
        }
    }

    public static class SerializationVersion
    {
        public static MasterVersion LatestMasterVersion => MasterVersion.Current;

        public enum MasterVersion
        {
            Current = 109,
        }
    }
}

namespace Core.Items
{
    public sealed class ItemSize : ScriptableObjectWithGUID
    {
        public Vector3Int m_itemSize { get; set; }
    }

    public class ItemStorage<TQuantityKey> : Il2CppSystem.Object
    {
        private static int AreaOf(Vector3Int size)
        {
            return size.x * size.y * size.z;
        }

        public Il2CppSystem.Collections.Generic.List<Item> m_items { get; set; } = new();

        public Vector3Int m_size { get; set; }

        public int m_maxQuantity { get; set; }

        public int m_availableStorage { get; set; }

        public int _Area_k__BackingField { get; set; }

        /// <summary>How many of each type there are. The game asks each actor for its type to count them.</summary>
        public Dictionary<ItemActorType, int> m_actorTypeTallies { get; } = new();

        public void RefreshArea()
        {
            _Area_k__BackingField = AreaOf(m_size);
            RecalculateAvailableStorage();
        }

        public void RecalculateAvailableStorage()
        {
            m_availableStorage = _Area_k__BackingField - m_items.Sum(item => AreaOf(item.Size));
        }

        public bool TryAdd(
            Vector3Int a_size,
            int a_data
        )
        {
            if (m_availableStorage < AreaOf(a_size) || (m_maxQuantity > 0 && m_items.Count >= m_maxQuantity))
            {
                return false;
            }

            Count(a_data);
            m_items.Add(new Item
            {
                Value = a_data,
                Size = a_size,
            });
            RecalculateAvailableStorage();
            return true;
        }

        public void Count(int actorId)
        {
            var type = (ItemActorType)FakeTown.Now.Actors.m_actors[actorId].ActorType;
            m_actorTypeTallies[type] = m_actorTypeTallies.GetValueOrDefault(type) + 1;
        }

        public sealed class Item : Il2CppSystem.Object
        {
            public int Value { get; set; }

            public Vector3Int Size { get; set; }
        }
    }

    public sealed class ActorItemStorage : ItemStorage<ItemActorType>
    {
    }
}

namespace Core.Actors
{
    public class ActorType : ScriptableObjectWithGUID
    {
        public Il2CppReferenceArray<ActorModule> Modules { get; set; } = new();

        /// <summary>The types of the parts the game makes along with it.</summary>
        public ActorType[] Parts { get; set; } = Array.Empty<ActorType>();
    }

    public sealed class Actor : Il2CppSystem.Object
    {
        public static void AddChild(
            int a_parentId,
            int a_childId
        )
        {
            Dictionary<int, Actor> actors = FakeTown.Now.Actors.m_actors;
            actors[a_childId].m_parentId = a_parentId;
            actors[a_parentId].m_children.Add(a_childId);
        }

        public int Id { get; init; }

        public ActorType ActorType { get; init; }

        public Vector2Int Cell { get; init; }

        public int Look { get; set; }

        public int m_parentId { get; set; } = -1;

        public Il2CppSystem.Collections.Generic.List<int> m_children { get; set; } = new();

        public Il2CppSystem.Collections.Generic.HashSet<int> m_zones { get; } = new();

        public List<Il2CppSystem.Type> ComponentTypes { get; } = new();

        public int ParentId => m_parentId;

        public Il2CppSystem.Collections.Generic.List<int> Children => m_children;
    }

    public sealed class ActorManager
    {
        /// <summary>
        /// The mod's prefixes by the method they name, so one on the wrong method does nothing here either.
        /// </summary>
        private static readonly ILookup<string, MethodInfo> Prefixes = typeof(ActorManager).Assembly.GetTypes()
            .Where(type => type.GetCustomAttribute<HarmonyPatch>() != null)
            .ToLookup(
                type => type.GetCustomAttribute<HarmonyPatch>().Target,
                type => type.GetMethod(
                    "Prefix",
                    BindingFlags.NonPublic | BindingFlags.Static
                )
            );

        /// <summary>Raised for each new actor, before it has its place and state.</summary>
        public event Action<Actor> OnActorCreated;

        public static ActorManager Instance => FakeTown.Now.Actors;

        public static int s_actorId
        {
            get => Instance.NextId;
            set => Instance.NextId = value;
        }

        private static int Patched(
            string method,
            ActorType type,
            int specificId
        )
        {
            object[] arguments = { type, specificId };
            foreach (MethodInfo prefix in Prefixes[$"{typeof(ActorManager)}.{method}"])
            {
                prefix.Invoke(
                    null,
                    arguments
                );
            }

            return (int)arguments[1];
        }

        public int NextId { get; set; } = 1;

        public Dictionary<int, Actor> m_actors { get; } = new();

        public Dictionary<ActorType, Il2CppSystem.Collections.Generic.HashSet<int>> m_actorsByType { get; } = new();

        public HashSet<int> m_actorsToDestroy { get; } = new();

        public Actor CreateActor(
            ActorType a_type,
            int a_parent = -1,
            bool bAutoAddToGrid = true,
            int a_specificId = -1
        )
        {
            return Create(
                a_type,
                a_parent,
                Patched(
                    nameof(CreateActor),
                    a_type,
                    a_specificId
                ),
                default,
                null
            );
        }

        public Actor CreateChildActorWithPosition(
            ActorType a_type,
            int a_parent,
            int a_specificId = -1
        )
        {
            return Create(
                a_type,
                a_parent,
                Patched(
                    nameof(CreateChildActorWithPosition),
                    a_type,
                    a_specificId
                ),
                default,
                null
            );
        }

        public Actor CreateActorWithPosition(
            ActorType a_type,
            PositionModule.Component.LevelPosition a_position,
            int a_parent = -1,
            Il2CppSystem.Action<Actor> a_customInitFunction = null,
            string a_id = "",
            int a_specificId = -1,
            bool a_sampleY = false,
            bool a_deferCreationEvent = false,
            bool a_newGhostObject = false,
            int a_rotation = 0
        )
        {
            Actor actor = Create(
                a_type,
                a_parent,
                Patched(
                    nameof(CreateActorWithPosition),
                    a_type,
                    a_specificId
                ),
                new Vector2Int(
                    (int)a_position.Position.x,
                    (int)a_position.Position.z
                ),
                a_customInitFunction
            );
            FakeTown.Now.Get<FootprintModule.Component>(actor.Id).Rotation = a_rotation;
            return actor;
        }

        public bool TryGetActor(
            int a_id,
            out Actor a_actor
        )
        {
            return m_actors.TryGetValue(
                a_id,
                out a_actor
            );
        }

        public bool HasActor(
            int a_id,
            bool a_checkDestroyed = true
        )
        {
            return m_actors.ContainsKey(a_id) && !(a_checkDestroyed && IsAwaitingDestruction(a_id));
        }

        public bool IsAwaitingDestruction(int a_actorId)
        {
            return m_actorsToDestroy.Contains(a_actorId);
        }

        /// <summary>Marks an actor, which stays in all lists until the end of the frame.</summary>
        public void DestroyActor(int a_actorId)
        {
            m_actorsToDestroy.Add(a_actorId);
        }

        public void GetActorsOfType(
            ActorType a_type,
            ref Il2CppSystem.Collections.Generic.List<Actor> a_actorCache,
            bool a_ignoreDestroyed = false
        )
        {
            if (m_actorsByType.TryGetValue(
                a_type,
                out Il2CppSystem.Collections.Generic.HashSet<int> ids
            ))
            {
                a_actorCache.AddRange(ids.Where(id => !a_ignoreDestroyed || !IsAwaitingDestruction(id)).Select(id => m_actors[id]));
            }
        }

        /// <summary>
        /// Makes the actor itself, as each of the game's methods does: none of them calls another one.
        /// </summary>
        private Actor Create(
            ActorType type,
            int parent,
            int specificId,
            Vector2Int cell,
            Il2CppSystem.Action<Actor> init
        )
        {
            int id = specificId < 0 ? NextId++ : specificId;
            var actor = new Actor
            {
                Id = id,
                ActorType = type,
                Cell = cell,
            };
            m_actors.Add(
                id,
                actor
            );
            if (!m_actorsByType.ContainsKey(type))
            {
                m_actorsByType[type] = new Il2CppSystem.Collections.Generic.HashSet<int>();
            }

            m_actorsByType[type].Add(id);
            if (parent >= 0)
            {
                Actor.AddChild(
                    parent,
                    id
                );
            }

            FakeTown.Now.AddComponents(actor);
            init?.Invoke(actor);
            OnActorCreated?.Invoke(actor);
            for (int i = 0; i < type.Parts.Length; i++)
            {
                // The game makes parts with either method, depending on the part.
                Actor made = i % 2 == 0 ? CreateChildActorWithPosition(
                    type.Parts[i],
                    id
                ) : CreateActorWithPosition(
                    type.Parts[i],
                    default,
                    id
                );
                if (type is ConstructionActorType)
                {
                    FakeTown.Now.Get<ConstructionActorType.Component>(id).StorageActor = made.Id;
                }
            }

            return actor;
        }
    }
}

namespace Core.Actors.Types
{
    public class ItemActorType : ActorType
    {
    }

    public class PropActorType : ActorType
    {
    }

    public class AgentActorType : ActorType
    {
    }

    public class PlayerActorType : ActorType
    {
    }

    public class VehicleActorType : ActorType
    {
    }

    public class ConstructionActorType : ActorType
    {
        public static ComponentCollection<Component> Components { get; } = new();

        public sealed class Component : FakeComponent
        {
            public PropActorType Target { get; set; }

            public int StorageActor { get; set; }

            public override void Write(BinaryWriter writer)
            {
                writer.Write(StorageActor);
            }

            public override void Read(BinaryReader reader)
            {
                StorageActor = reader.ReadInt32();
            }
        }
    }
}

namespace Core.Actors.Modules
{
    /// <summary>One component of an actor, which can write and read itself like the game's.</summary>
    public abstract class FakeComponent : Il2CppSystem.Object
    {
        public int ActorId { get; set; }

        public virtual bool IsValidComponent()
        {
            return true;
        }

        public virtual void Write(BinaryWriter writer)
        {
        }

        public virtual void Read(BinaryReader reader)
        {
        }
    }

    public sealed class ComponentCollection<T>
        where T : FakeComponent
    {
        public bool Has(int a_actorId)
        {
            return FakeTown.Now.Table(typeof(T)).ContainsKey(a_actorId);
        }

        public T Get(int a_actorId)
        {
            return (T)FakeTown.Now.Table(typeof(T))[a_actorId].Box();
        }

        public void GetActors(Il2CppSystem.Collections.Generic.List<int> a_actors)
        {
            a_actors.AddRange(FakeTown.Now.Table(typeof(T)).Keys);
        }
    }

    public class ActorModule : ScriptableObject
    {
    }

    public sealed class ItemSizeModule : ActorModule
    {
        public ItemSize m_itemSize { get; set; }
    }

    public static class PositionModule
    {
        public sealed class Component : FakeComponent
        {
            public static bool TryGetGridPosition(
                int a_actorId,
                out Vector2Int a_cell,
                out LevelData.Level a_level
            )
            {
                a_level = default;
                a_cell = FakeTown.Now.Actors.m_actors[a_actorId].Cell;
                return true;
            }

            public struct LevelPosition
            {
                public LevelPosition(
                    Vector3 a_position,
                    LevelData.Level a_level
                )
                {
                    Position = a_position;
                    Level = a_level;
                }

                public Vector3 Position { get; }

                public LevelData.Level Level { get; }
            }
        }
    }

    public static class FootprintModule
    {
        public static ComponentCollection<Component> Components { get; } = new();

        public sealed class Component : FakeComponent
        {
            public int Rotation { get; set; }

            public int LocalRotation { get; set; }
        }
    }

    public static class VisualModule
    {
        public sealed class Component : FakeComponent
        {
        }

        public static class VisualModeSelectable
        {
            public static bool TryGetVariationIndex(
                int a_actorId,
                out int a_index
            )
            {
                a_index = FakeTown.Now.Actors.m_actors[a_actorId].Look;
                return true;
            }
        }
    }
}

namespace Core.Actors.Modules.Interaction
{
    /// <summary>The storage of an actor, with a size and a limit that its type decides.</summary>
    public sealed class StorageModule : ActorModule
    {
        public static ComponentCollection<Component> Components { get; } = new();

        public Vector3Int m_storageSize { get; set; }

        public int m_maxQuantity { get; set; }

        public sealed class Component : FakeComponent
        {
            /// <summary>How often the game told others that the storage has changed.</summary>
            public static int Commits { get; set; }

            /// <summary>Whether changes to storages fail.</summary>
            public static bool Refuses { get; set; }

            public ActorItemStorage StoredItems { get; set; }

            public void Commit(bool a_triggerChangeEvent = true)
            {
                if (Refuses)
                {
                    throw new InvalidOperationException("refused");
                }

                FakeTown.Now.Table(typeof(Component))[ActorId] = this;
                Commits++;
            }

            public override void Write(BinaryWriter writer)
            {
                writer.Write(StoredItems.m_size.x);
                writer.Write(StoredItems.m_size.y);
                writer.Write(StoredItems.m_size.z);
                writer.Write(StoredItems.m_items.Count);
                foreach (ItemStorage<ItemActorType>.Item item in StoredItems.m_items)
                {
                    writer.Write(item.Value);
                }
            }

            public override void Read(BinaryReader reader)
            {
                StoredItems = new ActorItemStorage
                {
                    m_size = new Vector3Int(
                        reader.ReadInt32(),
                        reader.ReadInt32(),
                        reader.ReadInt32()
                    ),
                };
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    int id = reader.ReadInt32();
                    StoredItems.Count(id);
                    StoredItems.m_items.Add(new ItemStorage<ItemActorType>.Item { Value = id });
                }

                StoredItems.RefreshArea();
            }
        }
    }

    /// <summary>How long an item has been around.</summary>
    public sealed class ItemModule : ActorModule
    {
        public sealed class Component : FakeComponent
        {
            public int Age { get; set; }

            public override void Write(BinaryWriter writer)
            {
                writer.Write(Age);
            }

            public override void Read(BinaryReader reader)
            {
                Age = reader.ReadInt32();
            }
        }
    }
}

namespace Core.Actors.Components
{
    /// <summary>Paint, which an actor only has once a player used some.</summary>
    public sealed class CustomisationComponent : FakeComponent
    {
        public int Colour { get; set; }

        public override bool IsValidComponent()
        {
            return Colour >= 0;
        }

        public override void Write(BinaryWriter writer)
        {
            writer.Write(Colour);
        }

        public override void Read(BinaryReader reader)
        {
            Colour = reader.ReadInt32();
        }
    }
}

namespace Core.Actors.Dockable
{
    /// <summary>Decor that players dock on shelves and walls.</summary>
    public sealed class DockableActorType : ActorType
    {
    }

    /// <summary>The places on something with a dock, and which actor has which.</summary>
    public sealed class DockGrid : Il2CppSystem.Object
    {
        public Dictionary<int, int> Places { get; } = new();

        public bool TryGetActorIndex(
            int a_actorId,
            out int a_index
        )
        {
            return Places.TryGetValue(
                a_actorId,
                out a_index
            );
        }

        public bool Remove(int a_actorId)
        {
            return Places.Remove(a_actorId);
        }
    }

    /// <summary>A shelf that shows items and decor at fixed places.</summary>
    public sealed class DockModule : ActorModule
    {
        public static ComponentCollection<Component> Components { get; } = new();

        public sealed class Component : FakeComponent
        {
            /// <summary>Refuses a place that is taken, also by the same actor.</summary>
            public static bool TryDockItem(
                int a_actorId,
                int a_rotation,
                int a_previousDockId,
                int a_newDockId,
                int a_newDockIndex
            )
            {
                DockGrid grid = FakeTown.Now.Get<Component>(a_newDockId).Grid;
                if (grid.Places.ContainsValue(a_newDockIndex))
                {
                    return false;
                }

                grid.Places.Add(
                    a_actorId,
                    a_newDockIndex
                );
                FakeTown.Now.Get<FootprintModule.Component>(a_actorId).LocalRotation = a_rotation;
                Actor.AddChild(
                    a_newDockId,
                    a_actorId
                );
                return true;
            }

            public DockGrid Grid { get; set; } = new();

            public override void Write(BinaryWriter writer)
            {
                writer.Write(Grid.Places.Count);
                foreach ((int actor, int place) in Grid.Places)
                {
                    writer.Write(actor);
                    writer.Write(place);
                }
            }

            public override void Read(BinaryReader reader)
            {
                Grid = new DockGrid();
                for (int left = reader.ReadInt32(); left > 0; left--)
                {
                    int actor = reader.ReadInt32();
                    _ = FakeTown.Now.Actors.m_actors[actor];
                    Grid.Places[actor] = reader.ReadInt32();
                }
            }
        }
    }
}

namespace Core.Triggers
{
    public static class TriggerZoneModule
    {
        public static ComponentCollection<Component> Components { get; } = new();

        public sealed class Component : FakeComponent
        {
            public Il2CppSystem.Collections.Generic.HashSet<int> CurrentTriggers { get; } = new();
        }
    }
}

namespace Core.Grids
{
    public sealed class GridManager
    {
        public static GridManager Instance { get; } = new();

        public float SampleFloorHeight(
            LevelData.Level a_level,
            Vector3 a_position
        )
        {
            return 0;
        }

        public bool TryGetLevelGrid(
            LevelData.Level a_level,
            out Grid a_grid
        )
        {
            a_grid = new Grid { Level = a_level };
            return FakeTown.Now.IsLevelLoaded;
        }

        public sealed class Grid
        {
            public LevelData.Level Level { get; init; }

            public Vector3 GetWorldPositionForCoordinates(Vector2Int a_cell)
            {
                return new Vector3
                {
                    x = a_cell.x,
                    z = a_cell.y,
                };
            }
        }
    }
}

namespace Core.Commands
{
    public static class CMD_Build_Place
    {
        public static void DoPositioning(
            Actors.Actor a_actor,
            int a_rotation
        )
        {
        }

        public static void TryApplyVisualVariation(
            Actors.Actor a_actor,
            int a_variation
        )
        {
            a_actor.Look = a_variation;
        }
    }
}

namespace Core.GameData.Data
{
    public sealed class GameData_Inventory_Props
    {
    }
}

namespace Core.Networking
{
    public static class NetworkState
    {
        public static bool IsOnlineCoopClient => false;
    }
}

namespace Core.Player
{
    public sealed class PlayerManager
    {
        public static PlayerManager Instance { get; } = new();

        public bool HasLocalPrimaryPlayer => true;
    }
}

namespace Core.Saving
{
    public sealed class LoadSaveManager
    {
        public static LoadSaveManager Instance { get; } = new();

        public bool m_loading => false;
    }
}

namespace Core.Sim
{
    public static class SimManager
    {
        public static void WaitForSimWindow()
        {
        }
    }
}
