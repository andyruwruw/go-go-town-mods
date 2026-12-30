using System.Collections.Generic;
using GoGoTownMods.SaveData.Core.Serialization;
using UnityEngine;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public class DataInterfaceTests
{
    private readonly SaveDataSerializer _serializer = new();

    [Fact]
    public void Defaults_FillUnsetProperties()
    {
        IFarmData farm = NewFarm();

        Assert.Equal(
            0,
            farm.Coins
        );
        Assert.Null(farm.Name);
        Assert.Empty(farm.Crops);
        Assert.Empty(farm.Counts);
        Assert.Empty(farm.Plots);
        Assert.Empty(farm.ByName);
        Assert.Empty(farm.Scores);
        Assert.Equal(
            5,
            farm.Level
        );
        Assert.Equal(
            "Town",
            farm.Title
        );
        Assert.Equal(
            Shade.Blue,
            farm.Shade
        );
        Assert.NotNull(farm.Home);
        Assert.Same(
            farm.Home,
            farm.Home
        );
    }

    [Fact]
    public void ADefaultArray_IsNotSharedByTwoTowns()
    {
        var first = (IWithDefaultArray)_serializer.CreateDefault(typeof(IWithDefaultArray));
        first.Levels[0] = 99;

        Assert.Equal(
            new[] { 1, 2 },
            ((IWithDefaultArray)_serializer.CreateDefault(typeof(IWithDefaultArray))).Levels
        );
    }

    [Fact]
    public void GetOnlyCollections_KeepChanges()
    {
        IFarmData farm = NewFarm();
        farm.Crops.Add("wheat");
        farm.Counts["wheat"] = 3;

        Assert.Equal(
            new[] { "wheat" },
            farm.Crops
        );
        Assert.Equal(
            3,
            farm.Counts["wheat"]
        );
    }

    [Fact]
    public void Setters_Store()
    {
        IFarmData farm = NewFarm();
        farm.Coins = 12;
        farm.Name = "Beebs";
        farm.Level = 1;
        farm.Spot = new Vector3(
            1,
            2,
            3
        );

        Assert.Equal(
            12,
            farm.Coins
        );
        Assert.Equal(
            "Beebs",
            farm.Name
        );
        Assert.Equal(
            1,
            farm.Level
        );
        Assert.Equal(
            2,
            farm.Spot.y
        );
    }

    [Fact]
    public void Root_RoundTrips_WithNestedListsAndDictionaries()
    {
        IFarmData farm = NewFarm();
        farm.Coins = 40;
        farm.Name = "Babs";
        farm.Crops.Add("corn");
        farm.Counts["corn"] = 2;
        farm.Home.X = 3;
        farm.Plots.Add(new PlotImpl
        {
            X = 1,
            Y = 1,
        });
        var named = (IPlotData)_serializer.CreateDefault(typeof(IPlotData));
        named.Y = 9;
        farm.ByName["north"] = named;
        farm.Spot = new Vector3(
            4,
            5,
            6
        );
        farm.Scores = new[] { 1, 2 };

        IFarmData read = RoundTrip(farm);

        Assert.Equal(
            40,
            read.Coins
        );
        Assert.Equal(
            "Babs",
            read.Name
        );
        Assert.Equal(
            new[] { "corn" },
            read.Crops
        );
        Assert.Equal(
            2,
            read.Counts["corn"]
        );
        Assert.Equal(
            3,
            read.Home.X
        );
        Assert.Equal(
            1,
            read.Plots[0].X
        );
        Assert.Equal(
            9,
            read.ByName["north"].Y
        );
        Assert.Equal(
            6,
            read.Spot.z
        );
        Assert.Equal(
            new[] { 1, 2 },
            read.Scores
        );
        Assert.Equal(
            5,
            read.Level
        );
    }

    [Fact]
    public void UnsetProperties_AreLeftOut_AndStillDefaultAfterLoading()
    {
        IFarmData farm = NewFarm();
        farm.Coins = 1;

        string json = _serializer.Serialize(
            typeof(IFarmData),
            farm
        );
        var read = (IFarmData)_serializer.Deserialize(
            typeof(IFarmData),
            json
        );

        Assert.Equal(
            "{\"Coins\":1}",
            json
        );
        Assert.Equal(
            "Town",
            read.Title
        );
        Assert.Empty(read.Crops);
    }

    [Fact]
    public void NonProxyImplementations_AreWrittenThroughTheInterface()
    {
        string json = _serializer.Serialize(
            typeof(IPlotData),
            new PlotImpl
            {
                X = 2,
                Y = 3,
            }
        );
        var read = (IPlotData)_serializer.Deserialize(
            typeof(IPlotData),
            json
        );

        Assert.DoesNotContain(
            "NotOnInterface",
            json
        );
        Assert.Equal(
            2,
            read.X
        );
        Assert.Equal(
            3,
            read.Y
        );
    }

    [Fact]
    public void InheritedProperties_Work()
    {
        var plot = (INamedPlot)_serializer.CreateDefault(typeof(INamedPlot));
        plot.X = 4;
        plot.Label = "pond";

        INamedPlot read = RoundTrip(plot);

        Assert.Equal(
            4,
            read.X
        );
        Assert.Equal(
            "pond",
            read.Label
        );
    }

    [Fact]
    public void Reading_IsCaseInsensitive_IgnoresUnknownMembers_AndHonorsJsonPropertyName()
    {
        var read = (IFarmData)_serializer.Deserialize(
            typeof(IFarmData),
            "{\"coins\":7,\"Removed\":[1,2],\"v\":{\"x\":1,\"y\":2,\"z\":3},\"crops\":[\"a\"]}"
        );

        Assert.Equal(
            7,
            read.Coins
        );
        Assert.Equal(
            3,
            read.Spot.z
        );
        Assert.Equal(
            new[] { "a" },
            read.Crops
        );
    }

    [Fact]
    public void ObjectValueHoldingAProxy_IsWrittenAsItsInterface()
    {
        var plot = (IPlotData)_serializer.CreateDefault(typeof(IPlotData));
        plot.X = 5;

        string json = _serializer.Serialize(
            typeof(Loose),
            new Loose { Anything = plot }
        );

        Assert.Contains(
            "\"X\":5",
            json
        );
    }

    [Fact]
    public void ProxyInLists_AndDictionaries_RoundTrip()
    {
        var plot = (IPlotData)_serializer.CreateDefault(typeof(IPlotData));
        plot.X = 8;

        List<IPlotData> list = RoundTrip(new List<IPlotData> { plot });
        Dictionary<string, IPlotData> map = RoundTrip(new Dictionary<string, IPlotData> { ["a"] = plot });

        Assert.Equal(
            8,
            list[0].X
        );
        Assert.Equal(
            8,
            map["a"].X
        );
    }

    [Fact]
    public void InterfacesWithMethods_AreNotDataInterfaces()
    {
        Assert.False(DataInterfaceShape.IsDataInterface(typeof(IWithMethod)));
        Assert.False(DataInterfaceShape.IsDataInterface(typeof(IList<int>)));
        Assert.True(DataInterfaceShape.IsDataInterface(typeof(INamedPlot)));
    }

    private IFarmData NewFarm()
    {
        return (IFarmData)_serializer.CreateDefault(typeof(IFarmData));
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
