using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;
using UnityEngine;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public enum Shade
{
    Red,
    Green,
    Blue,
}

[Flags]
public enum Tags
{
    None = 0,
    Shiny = 1,
    Heavy = 2,
    Rare = 4,
}

public sealed class Primitives
{
    public Guid Id;
    public bool Flag;
    public byte Byte;
    public sbyte SByte;
    public short Short;
    public ushort UShort;
    public int Int;
    public uint UInt;
    public long Long;
    public ulong ULong;
    public float Float;
    public double Double;
    public decimal Decimal;
    public char Char;
    public string Text;
    public DateTime When;
    public DateTimeOffset WhenOffset;
    public TimeSpan Duration;
    public byte[] Bytes;
    public int? Maybe;
    public int? Missing;
    public Shade Shade;
    public Tags Tags;
}

public sealed class Collections
{
    public int[][] Jagged { get; set; }

    public List<string> List { get; set; }

    public IList<int> IList { get; set; }

    public ICollection<int> ICollection { get; set; }

    public IEnumerable<int> IEnumerable { get; set; }

    public IReadOnlyList<int> IReadOnlyList { get; set; }

    public IReadOnlyCollection<int> IReadOnlyCollection { get; set; }

    public HashSet<string> HashSet { get; set; }

    public ISet<int> ISet { get; set; }

    public Queue<int> Queue { get; set; }

    public Stack<int> Stack { get; set; }

    public Dictionary<string, int> ByName { get; set; }

    public IDictionary<int, string> ById { get; set; }

    public IReadOnlyDictionary<Guid, int> ByGuid { get; set; }

    public SortedDictionary<string, int> Sorted { get; set; }

    public Dictionary<Shade, int> ByShade { get; set; }

    public Dictionary<long, List<int>> Nested { get; set; }
}

public struct GridSpot
{
    public int X;
    public int Y;
}

public sealed class Plot
{
    public GridSpot Spot;

    public string Crop { get; set; }

    public List<GridSpot> Neighbours { get; set; } = new();
}

public sealed class Point
{
    public Point(
        int x,
        int y
    )
    {
        X = x;
        Y = y;
    }

    public int X { get; }

    public int Y { get; }
}

public sealed class Renamed
{
    [JsonPropertyName("n")]
    public int Number { get; set; }

    [JsonIgnore]
    public string Secret { get; set; }
}

public sealed class Loose
{
    public object Anything { get; set; }

    public Dictionary<string, object> Bag { get; set; }
}

public sealed class Floats
{
    public double NotANumber;
    public double Up;
    public float Down;
}

public sealed class Node
{
    public string Name { get; set; }

    public Node Next { get; set; }
}

public sealed class Pile
{
    public string Name { get; set; }

    public Stack<Pile> Parts { get; set; } = new();
}

public sealed class Endless
{
    public object Next => new Endless();
}

public interface IPlotData
{
    public int X { get; set; }

    public int Y { get; set; }
}

public interface INamedPlot : IPlotData
{
    public string Label { get; set; }
}

public interface IFarmData
{
    public string Name { get; set; }

    public int Coins { get; set; }

    public List<string> Crops { get; }

    public IDictionary<string, int> Counts { get; }

    public IPlotData Home { get; set; }

    public List<IPlotData> Plots { get; set; }

    public Dictionary<string, IPlotData> ByName { get; set; }

    [DefaultValue(5)]
    public int Level { get; set; }

    [DefaultValue("Town")]
    public string Title { get; set; }

    [DefaultValue(Shade.Blue)]
    public Shade Shade { get; set; }

    [JsonPropertyName("v")]
    public Vector3 Spot { get; set; }

    public int[] Scores { get; set; }
}

public interface IWithDefaultArray
{
    [DefaultValue(new[] { 1, 2 })]
    public int[] Levels { get; set; }
}

public struct WarnedStruct
{
    public WarnedStruct(int count)
    {
        Items = new List<int>(count);
    }

    public List<int> Items { get; }
}

public interface IChain
{
    public IChain Child { get; set; }
}

public interface IWithMethod
{
    public int Count { get; set; }

    public void Reset();
}

public sealed class PlotImpl : IPlotData
{
    public int X { get; set; }

    public int Y { get; set; }

    public string NotOnInterface { get; set; } = "hidden";
}

public sealed class KitchenSink
{
    public (int Count, string Label) Tuple;

    public Vector3 Position;

    public Vector3? MaybePosition;

    public Primitives Primitives { get; set; } = new();

    public Collections Collections { get; set; } = new();

    public List<Plot> Plots { get; set; } = new();

    public Point Corner { get; set; }

    public Dictionary<string, Plot> PlotsByName { get; set; } = new();

    public IFarmData Farm { get; set; }

    public List<IPlotData> Extra { get; set; } = new();

    public List<Color> Palette { get; set; } = new();

    public Loose Loose { get; set; } = new();
}

public abstract class Shape
{
    public int Sides { get; set; }
}

public sealed class NoDefaultConstructor
{
    public NoDefaultConstructor(int a)
    {
        A = a;
    }

    public NoDefaultConstructor(
        int a,
        int b
    )
    {
        A = a + b;
    }

    public int A { get; set; }
}

public sealed class Bad
{
    public FakeGame.Actors.Actor Building { get; set; }

    public List<FakeGame.Actors.Actor> Buildings { get; set; }

    public Dictionary<Point, int> BadKeys { get; set; }

    public Action Callback { get; set; }

    public IntPtr Handle { get; set; }

    public Type Kind { get; set; }

    public System.Threading.Tasks.Task<int> Pending { get; set; }

    public Shape Outline { get; set; }

    public IComparable Comparable { get; set; }

    public int[,] Grid { get; set; }

    public NoDefaultConstructor Pair { get; set; }

    public Matrix4x4 Matrix { get; set; }

    public Transform Transform { get; set; }

    public AnimationCurve Curve { get; set; }

    public Il2CppSystem.Collections.Generic.FakeIl2CppList Native { get; set; }

    public IWithMethod WithMethod { get; set; }

    [JsonIgnore]
    public FakeGame.Actors.Actor IgnoredActor { get; set; }
}

public sealed class Warned
{
    public readonly int Frozen = 3;

    public List<int> Items { get; } = new();

    public int Total => Items.Count;
}

public sealed class ByConstructor
{
    public readonly int Frozen;

    public ByConstructor(
        int frozen,
        List<int> items
    )
    {
        Frozen = frozen;
        Items = items;
    }

    public List<int> Items { get; }
}

public sealed class LostOnLoad
{
    [JsonInclude]
    public int Included { get; private set; }

    public int GetOnly { get; }

    public string PrivateSetter { get; private set; }

    public int Doubled => GetOnly * 2;
}

public readonly struct LostStruct
{
    public LostStruct(int x)
    {
        X = x;
    }

    public int X { get; }
}

public readonly struct KeptStruct
{
    [JsonConstructor]
    public KeptStruct(int x)
    {
        X = x;
    }

    public int X { get; }
}

public sealed class WrongParameterName
{
    public WrongParameterName(int amount)
    {
        Count = amount;
    }

    public int Count { get; }
}

public sealed class WrongParameterType
{
    public WrongParameterType(int? count)
    {
        Count = count ?? 0;
    }

    public int Count { get; }
}

public sealed class SameNames
{
    public int coins;

    public string Name { get; set; }

    [JsonPropertyName("Name")]
    public string Title { get; set; }

    public int Coins { get; set; }
}

public class NamedOnce
{
    public int Value { get; set; }
}

public sealed class NamedOnceAndHidden : NamedOnce
{
    [JsonIgnore]
    public int VALUE { get; set; }

    public new string Value { get; set; }
}

public interface ISameNames
{
    public int Coins { get; set; }

    [JsonPropertyName("coins")]
    public int Money { get; set; }
}

public interface IOneIgnored
{
    [JsonIgnore]
    public int COINS { get; set; }

    public int Coins { get; set; }
}

public interface IWithCode
{
    public int Price { get; set; }

    public int Double => Price * 2;
}

public sealed class NamedList : List<int>
{
    public string Name { get; set; }

    [JsonIgnore]
    public int Ignored { get; set; }

    public int Doubled => Count * 2;
}

public sealed class NumberStack : Stack<int>
{
}

public sealed class NumberList : List<int>
{
}

public sealed class ListWithoutConstructor : List<int>
{
    public ListWithoutConstructor(int first)
    {
        Add(first);
    }
}
