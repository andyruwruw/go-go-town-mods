using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameData.Data;
using Core.Serialization;
using Core.Utils;
using GoGoTownMods.Tests.SaveDataProps;

// Stand-ins for the classes of SaveData that call the game by pointer or are about other things.
namespace GoGoTownMods.SaveData
{
    internal static class Plugin
    {
        public static Props.PropService Props { get; set; }
    }

    internal static class SaveDataApi
    {
        public static void RegisterProp()
        {
        }
    }
}

namespace GoGoTownMods.SaveData.Props
{
    internal static class NativeCall
    {
        public static IntPtr Invoke(
            IntPtr type,
            string method,
            IntPtr target,
            params IntPtr[] arguments
        )
        {
            if (method != "SerializeChild")
            {
                throw new MissingMethodException(method);
            }

            var component = (FakeComponent)Il2CppSystem.Object.At(target);
            var serializer = (Serializer)Il2CppSystem.Object.At(arguments[0]);
            if (serializer is SerializerRead read)
            {
                component.Read(read.Reader);
            }
            else
            {
                component.Write(serializer.BinaryWriter);
            }

            return IntPtr.Zero;
        }
    }

    internal sealed class ComponentTable
    {
        private readonly Il2CppSystem.Type _type;
        private readonly Dictionary<int, FakeComponent> _table;

        public ComponentTable(Il2CppSystem.Type component)
        {
            _type = component;
            _table = FakeTown.Now.Table(component.System);
        }

        public static Il2CppSystem.Type TypeOf(string name)
        {
            return new Il2CppSystem.Type(typeof(FakeComponent).Assembly.GetTypes().SingleOrDefault(type => type.FullName == name)
                ?? throw new TypeLoadException(name));
        }

        public IntPtr ComponentClass => IntPtr.Zero;

        public void Set(
            int actorId,
            Il2CppSystem.Object component
        )
        {
            _table[actorId] = (FakeComponent)component;
        }

        public void Add(Actor actor)
        {
            var component = (FakeComponent)Activator.CreateInstance(_type.System);
            component.ActorId = actor.Id;
            _table.Add(
                actor.Id,
                component
            );
            actor.ComponentTypes.Add(_type);
        }

        public void Drop(Actor actor)
        {
            Remove(actor.Id);
            actor.ComponentTypes.Remove(_type);
        }

        public bool IsValid(int actorId)
        {
            return _table[actorId].IsValidComponent();
        }

        public Il2CppSystem.Object Get(int actorId)
        {
            return _table.TryGetValue(
                actorId,
                out FakeComponent component
            ) ? component.Box() : null;
        }

        public void Remove(int actorId)
        {
            _table.Remove(actorId);
        }
    }

    internal static class UidLookup
    {
        public static void Set(
            IDictionary dictionary,
            UID key,
            Il2CppSystem.Object value
        )
        {
            dictionary[key] = value;
        }
    }

    internal static class PropInventory
    {
        public const int Unlimited = -1;

        public static GameData_Inventory_Props Find()
        {
            return null;
        }

        public static bool Has(
            GameData_Inventory_Props inventory,
            PropActorType type
        )
        {
            return false;
        }

        public static void Add(
            GameData_Inventory_Props inventory,
            PropActorType type,
            int limit
        )
        {
        }

        public static void Remove(
            GameData_Inventory_Props inventory,
            PropActorType type
        )
        {
        }

        public static Action TakeOut(IEnumerable<ModdedProp> types)
        {
            return () => { };
        }
    }

    internal sealed class GuestFilter
    {
        public GuestFilter(ModdedProps props)
        {
        }

        public void Tick()
        {
        }
    }
}
