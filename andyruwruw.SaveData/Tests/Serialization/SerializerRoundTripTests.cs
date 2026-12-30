using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using GoGoTownMods.SaveData.Core.Serialization;
using UnityEngine;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public class SerializerRoundTripTests
{
    private readonly SaveDataSerializer _serializer = new();

    [Fact]
    public void Primitives_RoundTrip()
    {
        var when = new DateTime(
            2026,
            12,
            22,
            8,
            30,
            15,
            DateTimeKind.Utc
        );
        var original = new Primitives
        {
            Flag = true,
            Byte = 250,
            SByte = -100,
            Short = -30000,
            UShort = 60000,
            Int = -2000000000,
            UInt = 4000000000,
            Long = long.MinValue,
            ULong = ulong.MaxValue,
            Float = 1.25f,
            Double = Math.PI,
            Decimal = 12345.6789m,
            Char = 'é',
            Text = "Beebs & Babs \"Town\" é",
            When = when,
            WhenOffset = new DateTimeOffset(
                2026,
                12,
                22,
                8,
                30,
                15,
                TimeSpan.FromHours(-8)
            ),
            Duration = TimeSpan.FromMinutes(95.5),
            Id = Guid.NewGuid(),
            Bytes = new byte[] { 0, 1, 2, 255 },
            Maybe = 7,
            Missing = null,
            Shade = Shade.Green,
            Tags = Tags.Shiny | Tags.Rare,
        };

        Primitives read = RoundTrip(original);

        Assert.True(read.Flag);
        Assert.Equal(
            original.Byte,
            read.Byte
        );
        Assert.Equal(
            original.SByte,
            read.SByte
        );
        Assert.Equal(
            original.Short,
            read.Short
        );
        Assert.Equal(
            original.UShort,
            read.UShort
        );
        Assert.Equal(
            original.Int,
            read.Int
        );
        Assert.Equal(
            original.UInt,
            read.UInt
        );
        Assert.Equal(
            original.Long,
            read.Long
        );
        Assert.Equal(
            original.ULong,
            read.ULong
        );
        Assert.Equal(
            original.Float,
            read.Float
        );
        Assert.Equal(
            original.Double,
            read.Double
        );
        Assert.Equal(
            original.Decimal,
            read.Decimal
        );
        Assert.Equal(
            original.Char,
            read.Char
        );
        Assert.Equal(
            original.Text,
            read.Text
        );
        Assert.Equal(
            original.When,
            read.When
        );
        Assert.Equal(
            DateTimeKind.Utc,
            read.When.Kind
        );
        Assert.Equal(
            original.WhenOffset,
            read.WhenOffset
        );
        Assert.Equal(
            original.Duration,
            read.Duration
        );
        Assert.Equal(
            original.Id,
            read.Id
        );
        Assert.Equal(
            original.Bytes,
            read.Bytes
        );
        Assert.Equal(
            7,
            read.Maybe
        );
        Assert.Null(read.Missing);
        Assert.Equal(
            Shade.Green,
            read.Shade
        );
        Assert.Equal(
            Tags.Shiny | Tags.Rare,
            read.Tags
        );
    }

    [Fact]
    public void Collections_RoundTrip()
    {
        Guid key = Guid.NewGuid();
        var stack = new Stack<int>();
        stack.Push(1);
        stack.Push(2);
        stack.Push(3);
        var original = new Collections
        {
            Jagged = new[] { new[] { 1, 2 }, new[] { 3 }, Array.Empty<int>() },
            List = new List<string> { "a", "b" },
            IList = new List<int> { 1, 2 },
            ICollection = new List<int> { 3 },
            IEnumerable = new[] { 4, 5 },
            IReadOnlyList = new List<int> { 6 },
            IReadOnlyCollection = new List<int> { 7, 8 },
            HashSet = new HashSet<string> { "x", "y" },
            ISet = new HashSet<int> { 9 },
            Queue = new Queue<int>(new[] { 1, 2, 3 }),
            Stack = stack,
            ByName = new Dictionary<string, int> { ["one"] = 1 },
            ById = new Dictionary<int, string>
            {
                [42] = "answer",
                [-1] = "minus",
            },
            ByGuid = new Dictionary<Guid, int> { [key] = 5 },
            Sorted = new SortedDictionary<string, int>
            {
                ["b"] = 2,
                ["a"] = 1,
            },
            ByShade = new Dictionary<Shade, int>
            {
                [Shade.Blue] = 3,
                [Shade.Red] = 1,
            },
            Nested = new Dictionary<long, List<int>> { [long.MaxValue] = new List<int> { 1, 2 } },
        };

        Collections read = RoundTrip(original);

        Assert.Equal(
            new[] { 1, 2 },
            read.Jagged[0]
        );
        Assert.Empty(read.Jagged[2]);
        Assert.Equal(
            original.List,
            read.List
        );
        Assert.Equal(
            original.IList,
            read.IList
        );
        Assert.Equal(
            original.ICollection,
            read.ICollection
        );
        Assert.Equal(
            original.IEnumerable,
            read.IEnumerable
        );
        Assert.Equal(
            original.IReadOnlyList,
            read.IReadOnlyList
        );
        Assert.Equal(
            original.IReadOnlyCollection,
            read.IReadOnlyCollection
        );
        Assert.Equal(
            original.HashSet,
            read.HashSet
        );
        Assert.Equal(
            original.ISet,
            read.ISet
        );
        Assert.Equal(
            new[] { 1, 2, 3 },
            read.Queue
        );
        Assert.Equal(
            3,
            read.Stack.Pop()
        );
        Assert.Equal(
            2,
            read.Stack.Pop()
        );
        Assert.Equal(
            1,
            read.Stack.Pop()
        );
        Assert.Equal(
            1,
            read.ByName["one"]
        );
        Assert.Equal(
            "answer",
            read.ById[42]
        );
        Assert.Equal(
            "minus",
            read.ById[-1]
        );
        Assert.Equal(
            5,
            read.ByGuid[key]
        );
        Assert.Equal(
            new[] { "a", "b" },
            read.Sorted.Keys
        );
        Assert.Equal(
            3,
            read.ByShade[Shade.Blue]
        );
        Assert.Equal(
            new[] { 1, 2 },
            read.Nested[long.MaxValue]
        );
    }

    [Fact]
    public void EnumDictionaryKeys_AreWrittenByName()
    {
        string json = _serializer.Serialize(
            typeof(Dictionary<Shade, int>),
            new Dictionary<Shade, int> { [Shade.Blue] = 3 }
        );

        Assert.Contains(
            "\"Blue\"",
            json
        );
    }

    [Fact]
    public void ClassesStructsTuplesAndConstructors_RoundTrip()
    {
        var original = new KitchenSink
        {
            Tuple = (3, "three"),
            Corner = new Point(
                4,
                -5
            ),
            Plots = new List<Plot>
            {
                new()
                {
                    Crop = "wheat",
                    Spot = new GridSpot
                    {
                        X = 1,
                        Y = 2,
                    },
                    Neighbours =
                    {
                        new GridSpot
                        {
                            X = 3,
                            Y = 4,
                        },
                    },
                },
            },
        };
        original.PlotsByName["home"] = new Plot { Crop = "corn" };

        KitchenSink read = RoundTrip(original);

        Assert.Equal(
            3,
            read.Tuple.Count
        );
        Assert.Equal(
            "three",
            read.Tuple.Label
        );
        Assert.Equal(
            4,
            read.Corner.X
        );
        Assert.Equal(
            -5,
            read.Corner.Y
        );
        Assert.Equal(
            "wheat",
            read.Plots[0].Crop
        );
        Assert.Equal(
            2,
            read.Plots[0].Spot.Y
        );
        Assert.Equal(
            4,
            read.Plots[0].Neighbours[0].Y
        );
        Assert.Equal(
            "corn",
            read.PlotsByName["home"].Crop
        );
    }

    [Fact]
    public void JsonAttributes_AreHonored()
    {
        string json = _serializer.Serialize(
            typeof(Renamed),
            new Renamed
            {
                Number = 9,
                Secret = "hidden",
            }
        );
        var read = (Renamed)_serializer.Deserialize(
            typeof(Renamed),
            json
        );

        Assert.Contains(
            "\"n\":9",
            json
        );
        Assert.DoesNotContain(
            "hidden",
            json
        );
        Assert.Equal(
            9,
            read.Number
        );
        Assert.Null(read.Secret);
    }

    [Fact]
    public void ObjectValues_ReadBackAsPlainValues()
    {
        var original = new Loose
        {
            Anything = new Plot { Crop = "beet" },
            Bag = new Dictionary<string, object>
            {
                ["int"] = 5,
                ["text"] = "hi",
                ["flag"] = true,
                ["nothing"] = null,
                ["real"] = 2.5,
                ["list"] = new List<int> { 1, 2 },
                ["map"] = new Dictionary<string, int> { ["a"] = 1 },
                ["shade"] = Shade.Red,
                ["empty"] = new object(),
            },
        };

        Loose read = RoundTrip(original);

        var anything = Assert.IsType<Dictionary<string, object>>(read.Anything);
        Assert.Equal(
            "beet",
            anything["Crop"]
        );
        Assert.Equal(
            5L,
            read.Bag["int"]
        );
        Assert.Equal(
            "hi",
            read.Bag["text"]
        );
        Assert.Equal(
            true,
            read.Bag["flag"]
        );
        Assert.Null(read.Bag["nothing"]);
        Assert.Equal(
            2.5,
            read.Bag["real"]
        );
        Assert.Equal(
            new List<object> { 1L, 2L },
            read.Bag["list"]
        );
        Assert.Equal(
            1L,
            Assert.IsType<Dictionary<string, object>>(read.Bag["map"])["a"]
        );
        Assert.Equal(
            "Red",
            read.Bag["shade"]
        );
        Assert.Empty(Assert.IsType<Dictionary<string, object>>(read.Bag["empty"]));
    }

    [Fact]
    public void NaNAndInfinity_RoundTrip()
    {
        Floats read = RoundTrip(new Floats
        {
            NotANumber = double.NaN,
            Up = double.PositiveInfinity,
            Down = float.NegativeInfinity,
        });

        Assert.True(double.IsNaN(read.NotANumber));
        Assert.True(double.IsPositiveInfinity(read.Up));
        Assert.True(float.IsNegativeInfinity(read.Down));
    }

    [Fact]
    public void Enums_AreWrittenByName_AndReadFromNamesOrNumbers()
    {
        string json = _serializer.Serialize(
            typeof(Primitives),
            new Primitives
            {
                Shade = Shade.Blue,
                Tags = Tags.Heavy | Tags.Rare,
            }
        );

        Assert.Contains(
            "\"Shade\":\"Blue\"",
            json
        );
        Assert.Contains(
            "Heavy",
            json
        );
        Assert.Equal(
            Shade.Blue,
            ((Primitives)_serializer.Deserialize(
                typeof(Primitives),
                "{\"Shade\":2}"
            )).Shade
        );
        Assert.Equal(
            Shade.Green,
            ((Primitives)_serializer.Deserialize(
                typeof(Primitives),
                "{\"shade\":\"green\"}"
            )).Shade
        );
    }

    [Fact]
    public void UnknownMembers_AreIgnored_AndNamesAreCaseInsensitive()
    {
        var read = (Plot)_serializer.Deserialize(
            typeof(Plot),
            "{\"crop\":\"rye\",\"Gone\":{\"deep\":[1,2,3]},\"Older\":5}"
        );

        Assert.Equal(
            "rye",
            read.Crop
        );
    }

    [Fact]
    public void NumbersWrittenAsStrings_AreRead()
    {
        var read = (Primitives)_serializer.Deserialize(
            typeof(Primitives),
            "{\"Int\":\"12\",\"Double\":\"2.5\"}"
        );

        Assert.Equal(
            12,
            read.Int
        );
        Assert.Equal(
            2.5,
            read.Double
        );
    }

    [Fact]
    public void KitchenSink_RoundTrips()
    {
        var farm = (IFarmData)_serializer.CreateDefault(typeof(IFarmData));
        farm.Coins = 99;
        farm.Crops.Add("wheat");
        farm.Plots = new List<IPlotData>
        {
            new PlotImpl
            {
                X = 1,
                Y = 2,
            },
        };
        var original = new KitchenSink
        {
            Farm = farm,
            Position = new Vector3(
                1,
                2,
                3
            ),
            MaybePosition = new Vector3(
                4,
                5,
                6
            ),
            Palette =
            {
                new Color
                {
                    r = 1,
                    a = 0.5f,
                },
            },
            Extra =
            {
                new PlotImpl
                {
                    X = 7,
                    Y = 8,
                },
            },
            Loose = new Loose { Bag = new Dictionary<string, object> { ["k"] = 1 } },
        };
        original.Primitives.Text = "sink";
        original.Collections.List = new List<string> { "q" };

        string json = _serializer.Serialize(
            typeof(KitchenSink),
            original
        );
        var read = (KitchenSink)_serializer.Deserialize(
            typeof(KitchenSink),
            json
        );

        Assert.Equal(
            "sink",
            read.Primitives.Text
        );
        Assert.Equal(
            "q",
            read.Collections.List[0]
        );
        Assert.Equal(
            99,
            read.Farm.Coins
        );
        Assert.Equal(
            "wheat",
            read.Farm.Crops[0]
        );
        Assert.Equal(
            2,
            read.Farm.Plots[0].Y
        );
        Assert.Equal(
            3,
            read.Position.z
        );
        Assert.Equal(
            6,
            read.MaybePosition.Value.z
        );
        Assert.Equal(
            0.5f,
            read.Palette[0].a
        );
        Assert.Equal(
            8,
            read.Extra[0].Y
        );
        Assert.Equal(
            1L,
            read.Loose.Bag["k"]
        );
        Assert.Equal(
            json,
            _serializer.Serialize(
                typeof(KitchenSink),
                read
            )
        );
    }

    [Fact]
    public void Roots_CanBeCollections()
    {
        List<Plot> read = RoundTrip(new List<Plot> { new() { Crop = "a" }, new() { Crop = "b" } });
        Dictionary<string, int> map = RoundTrip(new Dictionary<string, int> { ["x"] = 1 });

        Assert.Equal(
            new[] { "a", "b" },
            read.Select(plot => plot.Crop)
        );
        Assert.Equal(
            1,
            map["x"]
        );
    }

    [Fact]
    public void ClassCycles_AreWrittenAsNull()
    {
        var node = new Node { Name = "loop" };
        node.Next = node;

        Node read = RoundTrip(node);

        Assert.Equal(
            "loop",
            read.Name
        );
        Assert.Null(read.Next);
    }

    [Fact]
    public void InterfaceCycles_AreWrittenAsNull()
    {
        var chain = (IChain)_serializer.CreateDefault(typeof(IChain));
        chain.Child = chain;

        Assert.Null(RoundTrip(chain).Child);
    }

    [Fact]
    public void ObjectCycles_AreWrittenAsNull()
    {
        var loose = new Loose { Bag = new Dictionary<string, object>() };
        loose.Bag["me"] = loose;
        loose.Bag["chain"] = _serializer.CreateDefault(typeof(IChain));
        loose.Bag["stack"] = new Stack<int>(new[] { 1, 2 });

        Loose read = RoundTrip(loose);

        var inner = (Dictionary<string, object>)((Dictionary<string, object>)read.Bag["me"])["Bag"];
        Assert.Null(inner["me"]);
        Assert.IsType<Dictionary<string, object>>(inner["chain"]);
        Assert.Equal(
            new List<object> { 2L, 1L },
            read.Bag["stack"]
        );
    }

    [Fact]
    public void StackCycles_AreWrittenAsNull()
    {
        var pile = new Pile { Name = "loop" };
        pile.Parts.Push(pile);

        Pile read = RoundTrip(pile);

        Assert.Equal(
            "loop",
            read.Parts.Peek().Name
        );
        Assert.Null(read.Parts.Peek().Parts);
    }

    [Fact]
    public void TheSameObjectTwice_IsWrittenTwice()
    {
        var plot = new PlotImpl { X = 7 };

        List<IPlotData> read = RoundTrip(new List<IPlotData> { plot, plot });

        Assert.All(
            read,
            item => Assert.Equal(
                7,
                item.X
            )
        );
    }

    [Theory]
    [InlineData(65)]
    [InlineData(127)]
    public void DeepData_RoundTripsThroughNodes(int depth)
    {
        Node root = null;
        for (int i = 0; i < depth; i++)
        {
            root = new Node
            {
                Name = i.ToString(),
                Next = root,
            };
        }

        var read = (Node)_serializer.FromNode(
            typeof(Node),
            _serializer.ToNode(
                typeof(Node),
                root
            )
        );

        for (int i = depth - 1; i >= 0; i--)
        {
            Assert.Equal(
                i.ToString(),
                read.Name
            );
            read = read.Next;
        }

        Assert.Null(read);
    }

    [Fact]
    public void DataThatNeverEnds_Throws()
    {
        Assert.Throws<JsonException>(() => _serializer.Serialize(
            typeof(Endless),
            new Endless()
        ));
    }

    [Fact]
    public void Nodes_RoundTrip()
    {
        var plot = new Plot { Crop = "kale" };

        var read = (Plot)_serializer.FromNode(
            typeof(Plot),
            _serializer.ToNode(
                typeof(Plot),
                plot
            )
        );

        Assert.Equal(
            "kale",
            read.Crop
        );
        Assert.Null(_serializer.FromNode(
            typeof(Plot),
            null
        ));
    }

    [Fact]
    public void Indented_WritesNewLines()
    {
        string json = new SaveDataSerializer(indented: true).Serialize(
            typeof(Plot),
            new Plot { Crop = "a" }
        );

        Assert.Contains(
            "\n",
            json
        );
    }

    [Fact]
    public void CreateDefault_GivesNonNullValues()
    {
        Assert.IsType<Plot>(_serializer.CreateDefault(typeof(Plot)));
        Assert.Equal(
            string.Empty,
            _serializer.CreateDefault(typeof(string))
        );
        Assert.Equal(
            0,
            _serializer.CreateDefault(typeof(int))
        );
        Assert.Equal(
            0,
            _serializer.CreateDefault(typeof(int?))
        );
        Assert.Empty((List<int>)_serializer.CreateDefault(typeof(List<int>)));
        Assert.Empty((int[])_serializer.CreateDefault(typeof(int[])));
        Assert.IsType<List<int>>(_serializer.CreateDefault(typeof(IList<int>)));
        Assert.IsType<Dictionary<string, int>>(_serializer.CreateDefault(typeof(IReadOnlyDictionary<string, int>)));
        Assert.IsType<HashSet<int>>(_serializer.CreateDefault(typeof(ISet<int>)));
        Assert.IsAssignableFrom<IFarmData>(_serializer.CreateDefault(typeof(IFarmData)));
        Assert.Equal(
            0,
            ((Point)_serializer.CreateDefault(typeof(Point))).X
        );
        Assert.IsType<Dictionary<string, object>>(_serializer.CreateDefault(typeof(object)));
    }

    [Fact]
    public void CreateDefault_ThrowsWhenNothingCanBeMade()
    {
        Assert.Throws<NotSupportedException>(() => _serializer.CreateDefault(typeof(Shape)));
        Assert.Throws<NotSupportedException>(() => _serializer.CreateDefault(typeof(IWithMethod)));
    }

    [Fact]
    public void BadJson_Throws()
    {
        Assert.Throws<JsonException>(() => _serializer.Deserialize(
            typeof(Plot),
            "{oops"
        ));
        Assert.Throws<JsonException>(() => _serializer.Deserialize(
            typeof(Plot),
            "[1,2]"
        ));
    }

    private T RoundTrip<T>(T value)
    {
        return (T)_serializer.Deserialize(
            typeof(T),
            _serializer.Serialize(
                typeof(T),
                value
            )
        );
    }
}
