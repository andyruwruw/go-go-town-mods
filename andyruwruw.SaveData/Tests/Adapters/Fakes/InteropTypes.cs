using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

#pragma warning disable IDE1006 // The game's and Unity's own names.

// Stand-ins for Il2CppInterop, Unity, and Harmony.
namespace Il2CppSystem
{
    public class Object
    {
        private static readonly Dictionary<IntPtr, WeakReference<Object>> Known = new();
        private static long _next = 0x1000;

        public Object()
        {
            Pointer = NewPointer(this);
        }

        public static Object At(IntPtr pointer)
        {
            lock (Known)
            {
                return Known[pointer].TryGetTarget(out Object found) ? found : null;
            }
        }

        private static IntPtr NewPointer(Object target)
        {
            lock (Known)
            {
                _next += 8;
                Known[(IntPtr)_next] = new WeakReference<Object>(target);
                return (IntPtr)_next;
            }
        }

        public IntPtr Pointer { get; private set; }

        public T TryCast<T>()
            where T : class
        {
            return this as T;
        }

        public T Cast<T>()
            where T : class
        {
            return (T)(object)this;
        }

        /// <summary>A copy in a box of its own, which is what the game's lists of structs return.</summary>
        public Object Box()
        {
            var copy = (Object)MemberwiseClone();
            copy.Pointer = NewPointer(copy);
            return copy;
        }
    }

    public sealed class Type : Object
    {
        public Type(System.Type system)
        {
            System = system;
        }

        public System.Type System { get; }

        public override bool Equals(object obj)
        {
            return obj is Type other && other.System == System;
        }

        public string FullName => System.FullName;

        public override int GetHashCode()
        {
            return System.GetHashCode();
        }
    }

    public sealed class Action<T>
    {
        private readonly System.Action<T> _action;

        private Action(System.Action<T> action)
        {
            _action = action;
        }

        public static implicit operator Action<T>(System.Action<T> action)
        {
            return action == null ? null : new Action<T>(action);
        }

        public void Invoke(T argument)
        {
            _action(argument);
        }
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public class List<T> : System.Collections.Generic.List<T>
    {
    }

    public class HashSet<T> : System.Collections.Generic.HashSet<T>
    {
    }

    public class Dictionary<TKey, TValue> : System.Collections.Generic.Dictionary<TKey, TValue>
    {
    }
}

namespace Il2CppInterop.Runtime
{
    public static class Il2CppType
    {
        public static Il2CppSystem.Type Of<T>()
        {
            return new Il2CppSystem.Type(typeof(T));
        }
    }

    public static class IL2CPP
    {
        public static IntPtr il2cpp_object_unbox(IntPtr box)
        {
            return box;
        }
    }
}

namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public class Il2CppReferenceArray<T> : IEnumerable<T>
    {
        private readonly T[] _items;

        public Il2CppReferenceArray(params T[] items)
        {
            _items = items;
        }

        public int Length => _items.Length;

        public T this[int index] => _items[index];

        public IEnumerator<T> GetEnumerator()
        {
            return ((IEnumerable<T>)_items).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _items.GetEnumerator();
        }
    }

    public class Il2CppStructArray<T>
    {
        public Il2CppStructArray(T[] items)
        {
            Items = items;
        }

        public static implicit operator T[](Il2CppStructArray<T> array)
        {
            return array.Items;
        }

        public T[] Items { get; }
    }
}

namespace UnityEngine
{
    public enum HideFlags
    {
        None,
        DontUnloadUnusedAsset = 32,
    }

    public struct Vector2Int
    {
        public Vector2Int(
            int x,
            int y
        )
        {
            this.x = x;
            this.y = y;
        }

        public int x { get; set; }

        public int y { get; set; }
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
    }

    public struct Vector3Int
    {
        public Vector3Int(
            int x,
            int y,
            int z
        )
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public int x { get; set; }

        public int y { get; set; }

        public int z { get; set; }
    }

    public class Object : Il2CppSystem.Object
    {
        public string name { get; set; }

        public HideFlags hideFlags { get; set; }
    }

    public class ScriptableObject : Object
    {
    }

    public static class Resources
    {
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Object> FindObjectsOfTypeAll(Il2CppSystem.Type type)
        {
            return new(GoGoTownMods.Tests.SaveDataProps.FakeTown.Now.Assets.All.Where(type.System.IsInstanceOfType).ToArray<Object>());
        }
    }
}

namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class HarmonyPatch : Attribute
    {
        public HarmonyPatch(
            Type declaringType,
            string methodName
        )
        {
            Target = $"{declaringType}.{methodName}";
        }

        public string Target { get; }
    }
}
