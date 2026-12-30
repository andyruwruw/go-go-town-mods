using System;
using System.Collections.Generic;
using GoGoTownMods.SaveData;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Api;

public class EntryRegistryTests
{
    private readonly FakeEntryHost _host = new();
    private readonly EntryRegistry _registry;

    public EntryRegistryTests()
    {
        _registry = new EntryRegistry(_host);
    }

    [Fact]
    public void Open_ReturnsTheSameEntryForTheSameIdAndType()
    {
        SaveDataEntry<Data> first = _registry.Open<Data>(
            "mod",
            null,
            null
        );
        SaveDataEntry<Data> second = _registry.Open<Data>(
            "mod",
            null,
            null
        );

        Assert.Same(
            first,
            second
        );
        Assert.Single(_host.Registered);
        Assert.Equal(
            "mod",
            first.Id
        );
    }

    [Fact]
    public void Open_WithOptionsAgainWarns()
    {
        _registry.Open<Data>(
            "mod",
            null,
            null
        );
        _registry.Open(
            "mod",
            null,
            new SaveDataOptions<Data>()
        );

        Assert.Single(_host.FakeLog.Warnings);
    }

    [Fact]
    public void Keys_MakeSeparateEntries()
    {
        SaveDataEntry<Data> main = _registry.Open<Data>(
            "mod",
            null,
            null
        );
        SaveDataEntry<List<int>> extra = _registry.Open<List<int>>(
            "mod",
            "extra",
            null
        );

        Assert.Equal(
            "mod/extra",
            extra.Id
        );
        Assert.Equal(
            "extra",
            extra.Key
        );
        Assert.Null(main.Key);
        Assert.Equal(
            2,
            _host.Registered.Count
        );
    }

    [Fact]
    public void Open_WithAnotherTypeThrows()
    {
        _registry.Open<Data>(
            "mod",
            null,
            null
        );

        var error = Assert.Throws<InvalidOperationException>(() => _registry.Open<List<int>>(
            "mod",
            null,
            null
        ));
        Assert.Contains(
            "Data",
            error.Message
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Open_NeedsAModId(string modId)
    {
        Assert.Throws<ArgumentException>(() => _registry.Open<Data>(
            modId,
            null,
            null
        ));
    }

    [Fact]
    public void Open_RejectsVersionBelowOne()
    {
        Assert.Throws<ArgumentException>(() => _registry.Open(
            "mod",
            null,
            new SaveDataOptions<Data> { Version = 0 }
        ));
    }

    [Fact]
    public void Open_RejectsTypesThatCantBeStored()
    {
        var error = Assert.Throws<ArgumentException>(() => _registry.Open<HoldsDelegate>(
            "mod",
            null,
            null
        ));

        Assert.Contains(
            "Callback",
            error.Message
        );
        Assert.Empty(_host.Registered);
    }

    [Fact]
    public void Close_UnregistersAndAllowsReopeningWithAnotherType()
    {
        _registry.Open<Data>(
            "mod",
            null,
            null
        );

        Assert.True(_registry.Close(
            "mod",
            null
        ));
        Assert.Empty(_host.Registered);
        Assert.False(_registry.Close(
            "mod",
            null
        ));
        Assert.NotNull(_registry.Open<List<int>>(
            "mod",
            null,
            null
        ));
    }

    public sealed class Data
    {
        public int Value { get; set; }
    }

    public sealed class HoldsDelegate
    {
        public Action Callback { get; set; }
    }
}
