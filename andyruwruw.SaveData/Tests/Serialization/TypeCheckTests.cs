using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using GoGoTownMods.SaveData.Core.Serialization;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public class TypeCheckTests
{
    public static IEnumerable<object[]> Collections()
    {
        var list = new List<int> { 1, 2, 3 };
        var map = new Dictionary<string, int> { ["a"] = 1 };
        var numbers = new NumberStack();
        numbers.Push(1);
        numbers.Push(2);
        return new object[]
        {
            list,
            map,
            new HashSet<int>(list),
            new SortedSet<int>(list),
            new LinkedList<int>(list),
            new Queue<int>(list),
            new Stack<int>(list),
            new SortedDictionary<string, int>(map),
            new SortedList<string, int>(map),
            new Collection<int>(list),
            new ObservableCollection<int>(list),
            new ReadOnlyCollection<int>(list),
            new ReadOnlyDictionary<string, int>(map),
            new ConcurrentBag<int>(list),
            new ConcurrentQueue<int>(list),
            new ConcurrentStack<int>(list),
            new ConcurrentDictionary<string, int>(map),
            new BlockingCollection<int> { 1, 2 },
            list.ToImmutableList(),
            list.ToImmutableHashSet(),
            ImmutableQueue.CreateRange(list),
            ImmutableStack.CreateRange(list),
            map.ToImmutableDictionary(),
            new ArraySegment<int>(new[] { 1, 2 }),
            new BitArray(new[] { true, false }),
            new ArrayList { 1, 2 },
            new Hashtable { ["a"] = 1 },
            new Queue(list),
            new Stack(list),
            new NameValueCollection { ["a"] = "1" },
            new NumberList { 1, 2 },
            numbers,
            new ListWithoutConstructor(4) { 1, 2 },
        }.Select(collection => new[] { collection });
    }

    private static TypeCheckResult BadResult()
    {
        return SaveDataTypeCheck.Check(typeof(Bad));
    }

    private static void AssertError(
        TypeCheckResult result,
        string start,
        string contains
    )
    {
        Assert.Contains(
            result.Errors,
            error => error.StartsWith(
                start + ":",
                StringComparison.Ordinal
            ) && error.Contains(
                contains,
                StringComparison.Ordinal
            )
        );
    }

    /// <summary>Compares the type check with what the serializer makes of a value of that type.</summary>
    private static void AssertCheckIsRight(
        Type type,
        object value
    )
    {
        var serializer = new SaveDataSerializer();
        string json = serializer.Serialize(
            type,
            value
        );
        bool comesBack;
        try
        {
            comesBack = serializer.Serialize(
                type,
                serializer.Deserialize(
                    type,
                    json
                )
            ) == json;
        }
        catch (NotSupportedException)
        {
            comesBack = false;
        }

        TypeCheckResult result = SaveDataTypeCheck.Check(type);
        Assert.True(
            result.IsValid == comesBack,
            $"{type}: comes back {comesBack}, but errors are [{string.Join(", ", result.Errors)}]"
        );
    }

    [Fact]
    public void SupportedTypes_AreValid()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(KitchenSink));

        Assert.True(
            result.IsValid,
            string.Join(
                "\n",
                result.Errors
            )
        );
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void RootCollectionsAndInterfaces_AreValid()
    {
        Assert.True(SaveDataTypeCheck.Check(typeof(List<Plot>)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(Dictionary<Shade, IPlotData>)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(IFarmData)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(int)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(string)).IsValid);
    }

    [Fact]
    public void GameObjects_AreErrorsWithPaths()
    {
        TypeCheckResult result = BadResult();

        Assert.False(result.IsValid);
        AssertError(
            result,
            "Bad.Building",
            "FakeGame.Actors.Actor is a game object; store its id or name instead."
        );
        AssertError(
            result,
            "Bad.Transform",
            "UnityEngine.Transform is a game object"
        );
    }

    [Fact]
    public void FirstPathToAType_IsReported()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(List<FakeGame.Actors.Actor>));

        AssertError(
            result,
            "List<Actor>[]",
            "is a game object"
        );
    }

    [Fact]
    public void UnsupportedKinds_AreErrors()
    {
        TypeCheckResult result = BadResult();

        AssertError(
            result,
            "Bad.BadKeys",
            "dictionary keys of type Point aren't supported"
        );
        AssertError(
            result,
            "Bad.Callback",
            "is a delegate"
        );
        AssertError(
            result,
            "Bad.Handle",
            "is a pointer"
        );
        AssertError(
            result,
            "Bad.Kind",
            "reflection metadata"
        );
        AssertError(
            result,
            "Bad.Pending",
            "is a task"
        );
        AssertError(
            result,
            "Bad.Outline",
            "Shape can't be created when loading"
        );
        AssertError(
            result,
            "Bad.Comparable",
            "IComparable can't be created when loading"
        );
        AssertError(
            result,
            "Bad.WithMethod",
            "IWithMethod can't be created when loading"
        );
        AssertError(
            result,
            "Bad.Grid",
            "multi-dimensional arrays aren't supported"
        );
        AssertError(
            result,
            "Bad.Pair",
            "needs a public parameterless constructor"
        );
        AssertError(
            result,
            "Bad.Matrix",
            "UnityEngine.Matrix4x4 isn't supported"
        );
        AssertError(
            result,
            "Bad.Curve",
            "UnityEngine.AnimationCurve isn't supported"
        );
        AssertError(
            result,
            "Bad.Native",
            "is an IL2CPP interop type"
        );
    }

    [Fact]
    public void IgnoredMembers_AreSkipped()
    {
        Assert.DoesNotContain(
            BadResult().Errors,
            error => error.StartsWith(
                "Bad.IgnoredActor",
                StringComparison.Ordinal
            )
        );
    }

    [Fact]
    public void ListElements_UseBracketPaths()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(Dictionary<string, List<Bad>>));

        AssertError(
            result,
            "Dictionary<string, List<Bad>>[][].Building",
            "is a game object"
        );
    }

    [Fact]
    public void DateOnly_IsAnError()
    {
        AssertError(
            SaveDataTypeCheck.Check(typeof(DateOnly)),
            "DateOnly",
            "isn't supported by the game's .NET 6"
        );
    }

    [Fact]
    public void GetOnlyCollectionsOfStructs_AreWarningsToo()
    {
        Assert.Contains(
            "WarnedStruct.Items: get-only List<int> won't be read back on .NET 6; add a setter.",
            SaveDataTypeCheck.Check(typeof(WarnedStruct)).Warnings
        );
    }

    [Fact]
    public void GetOnlyCollectionsAndReadonlyFields_AreWarnings()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(Warned));

        Assert.True(result.IsValid);
        Assert.Contains(
            "Warned.Items: get-only List<int> won't be read back on .NET 6; add a setter.",
            result.Warnings
        );
        Assert.Contains(
            "Warned.Frozen: readonly field won't be read back; remove readonly.",
            result.Warnings
        );
        Assert.DoesNotContain(
            result.Warnings,
            warning => warning.StartsWith(
                "Warned.Total",
                StringComparison.Ordinal
            )
        );
    }

    [Fact]
    public void ValuesNothingSetsAtLoad_AreWarnings()
    {
        Assert.Equal(
            new[]
            {
                "LostOnLoad.GetOnly: get-only int won't be read back on .NET 6; add a setter.",
                "LostOnLoad.PrivateSetter: string won't be read back because its setter isn't public; make it public or add [JsonInclude].",
            },
            SaveDataTypeCheck.Check(typeof(LostOnLoad)).Warnings
        );
        Assert.Equal(
            "LostStruct.X: get-only int won't be read back on .NET 6; add a setter.",
            Assert.Single(SaveDataTypeCheck.Check(typeof(LostStruct)).Warnings)
        );
        Assert.Empty(SaveDataTypeCheck.Check(typeof(KeptStruct)).Warnings);
    }

    [Theory]
    [InlineData(typeof(WrongParameterName), "the constructor parameter amount of WrongParameterName needs a public property or field with the same name and the type int.")]
    [InlineData(typeof(WrongParameterType), "the constructor parameter count of WrongParameterType needs a public property or field with the same name and the type int?.")]
    public void ConstructorParametersWithoutAMember_AreErrors(
        Type type,
        string problem
    )
    {
        AssertError(
            SaveDataTypeCheck.Check(type),
            type.Name,
            problem
        );
        Assert.Throws<InvalidOperationException>(() => new SaveDataSerializer().Deserialize(
            type,
            "{\"Count\":1}"
        ));
    }

    [Fact]
    public void MembersWithTheSameStoredName_AreErrors()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(SameNames));

        AssertError(
            result,
            "SameNames.Title",
            "is stored under the same name as Name"
        );
        AssertError(
            result,
            "SameNames.coins",
            "is stored under the same name as Coins"
        );
        AssertError(
            SaveDataTypeCheck.Check(typeof(ISameNames)),
            "ISameNames.Money",
            "is stored under the same name as Coins"
        );
        Assert.True(SaveDataTypeCheck.Check(typeof(NamedOnceAndHidden)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(IOneIgnored)).IsValid);
    }

    [Fact]
    public void CodeInADataInterface_IsAnError()
    {
        AssertError(
            SaveDataTypeCheck.Check(typeof(IWithCode)),
            "IWithCode.Double",
            "code in a data interface never runs"
        );
    }

    [Fact]
    public void MembersOfACollectionClass_AreWarnings()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(NamedList));

        Assert.True(result.IsValid);
        Assert.StartsWith(
            "NamedList.Name: won't be stored",
            Assert.Single(result.Warnings)
        );
    }

    [Theory]
    [InlineData(typeof(JsonElement), "use JsonNode")]
    [InlineData(typeof(ImmutableArray<int>), "use ImmutableList<T>")]
    [InlineData(typeof(Memory<int>), "loses its value")]
    [InlineData(typeof(BigInteger), "loses its value")]
    [InlineData(typeof(Half), "loses its value")]
    [InlineData(typeof(Lazy<int>), "loses its value")]
    [InlineData(typeof(Dictionary<int?, int>), "dictionary keys of type int? aren't supported")]
    public void TypesThatLookFineButLoseData_AreErrors(
        Type type,
        string problem
    )
    {
        Assert.Contains(
            problem,
            Assert.Single(SaveDataTypeCheck.Check(type).Errors)
        );
    }

    [Theory]
    [MemberData(nameof(Collections))]
    public void Collections_AreRefused_ExactlyWhenTheyDoNotComeBack(object collection)
    {
        AssertCheckIsRight(
            collection.GetType(),
            collection
        );
    }

    [Fact]
    public void CollectionInterfaces_AreRefused_ExactlyWhenTheyDoNotComeBack()
    {
        var list = new List<int> { 1, 2, 3 };
        var map = new Dictionary<string, int> { ["a"] = 1 };
        foreach (Type type in new[]
        {
            typeof(IEnumerable<int>), typeof(ICollection<int>), typeof(IList<int>), typeof(IReadOnlyList<int>),
            typeof(IReadOnlyCollection<int>), typeof(IEnumerable), typeof(ICollection), typeof(IList),
        })
        {
            AssertCheckIsRight(
                type,
                list
            );
        }

        AssertCheckIsRight(
            typeof(ISet<int>),
            new HashSet<int>(list)
        );
        AssertCheckIsRight(
            typeof(IDictionary<string, int>),
            map
        );
        AssertCheckIsRight(
            typeof(IReadOnlyDictionary<string, int>),
            map
        );
        AssertCheckIsRight(
            typeof(IDictionary),
            map
        );
        AssertCheckIsRight(
            typeof(IImmutableList<int>),
            list.ToImmutableList()
        );
        AssertCheckIsRight(
            typeof(IImmutableStack<int>),
            ImmutableStack.CreateRange(list)
        );
        AssertCheckIsRight(
            typeof(ILookup<int, int>),
            list.ToLookup(item => item)
        );
        AssertCheckIsRight(
            typeof(IOrderedEnumerable<int>),
            list.OrderBy(item => item)
        );

        // .NET 8 can read this one, but the game runs on .NET 6.
        Assert.False(SaveDataTypeCheck.Check(typeof(IReadOnlySet<int>)).IsValid);
    }

    [Fact]
    public void MembersSetByTheConstructor_AreNotWarnings()
    {
        TypeCheckResult result = SaveDataTypeCheck.Check(typeof(ByConstructor));

        Assert.True(result.IsValid);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void SelfReferencingTypes_Finish()
    {
        Assert.True(SaveDataTypeCheck.Check(typeof(Node)).IsValid);
        Assert.True(SaveDataTypeCheck.Check(typeof(IChain)).IsValid);
    }

    [Fact]
    public void EachProblemIsReportedOnce()
    {
        TypeCheckResult result = BadResult();

        Assert.Equal(
            result.Errors.Count,
            result.Errors.Distinct().Count()
        );
        Assert.Single(
            result.Errors,
            error => error.Contains(
                "FakeGame.Actors.Actor",
                StringComparison.Ordinal
            )
        );
    }
}
