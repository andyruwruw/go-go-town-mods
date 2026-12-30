using System.Text.Json.Nodes;
using GoGoTownMods.SaveData.Core.Serialization;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public class EntryEnvelopeTests
{
    [Fact]
    public void Wrap_ThenUnwrap_GivesVersionAndValue()
    {
        string json = EntryEnvelope.Wrap(
            3,
            JsonNode.Parse("{\"Coins\":5,\"Name\":\"é\"}")
        );

        Assert.Equal(
            "{\"SaveDataEntry\":1,\"Version\":3,\"Value\":{\"Coins\":5,\"Name\":\"é\"}}",
            json
        );
        Assert.True(EntryEnvelope.TryUnwrap(
            json,
            out int version,
            out JsonNode value
        ));
        Assert.Equal(
            3,
            version
        );
        Assert.Equal(
            5,
            value["Coins"].GetValue<int>()
        );
        Assert.Null(value.Parent);
    }

    [Fact]
    public void Wrap_AcceptsNodesThatHaveAParent()
    {
        JsonNode parent = JsonNode.Parse("{\"inner\":[1,2]}");

        string json = EntryEnvelope.Wrap(
            1,
            parent["inner"]
        );

        Assert.Contains(
            "\"Value\":[1,2]",
            json
        );
        Assert.NotNull(parent["inner"]);
    }

    [Theory]
    [InlineData(63)]
    [InlineData(65)]
    [InlineData(127)]
    public void WhateverCanBeWritten_CanBeReadBack(int depth)
    {
        var serializer = new SaveDataSerializer();
        Node chain = null;
        for (int i = 0; i < depth; i++)
        {
            chain = new Node
            {
                Name = i.ToString(),
                Next = chain,
            };
        }

        string json = EntryEnvelope.Wrap(
            1,
            serializer.ToNode(
                typeof(Node),
                chain
            )
        );

        Assert.True(EntryEnvelope.TryUnwrap(
            json,
            out _,
            out JsonNode value
        ));
        Assert.Equal(
            serializer.Serialize(
                typeof(Node),
                chain
            ),
            serializer.Serialize(
                typeof(Node),
                serializer.FromNode(
                    typeof(Node),
                    value
                )
            )
        );
    }

    [Fact]
    public void Wrap_NullValue()
    {
        string json = EntryEnvelope.Wrap(
            2,
            null
        );

        Assert.True(EntryEnvelope.TryUnwrap(
            json,
            out int version,
            out JsonNode value
        ));
        Assert.Equal(
            2,
            version
        );
        Assert.Null(value);
    }

    [Fact]
    public void LegacyJson_IsVersionZeroValue()
    {
        Assert.True(EntryEnvelope.TryUnwrap(
            "[{\"BuildingId\":1}]",
            out int version,
            out JsonNode value
        ));
        Assert.Equal(
            0,
            version
        );
        Assert.Equal(
            1,
            value[0]["BuildingId"].GetValue<int>()
        );

        Assert.True(EntryEnvelope.TryUnwrap(
            "{\"Coins\":2}",
            out version,
            out value
        ));
        Assert.Equal(
            0,
            version
        );
        Assert.Equal(
            2,
            value["Coins"].GetValue<int>()
        );

        Assert.True(EntryEnvelope.TryUnwrap(
            "42",
            out _,
            out value
        ));
        Assert.Equal(
            42,
            value.GetValue<int>()
        );
    }

    [Fact]
    public void NonJson_IsNotUnwrapped()
    {
        Assert.False(EntryEnvelope.TryUnwrap(
            null,
            out _,
            out _
        ));
        Assert.False(EntryEnvelope.TryUnwrap(
            "",
            out _,
            out _
        ));
        Assert.False(EntryEnvelope.TryUnwrap(
            "plain text",
            out _,
            out _
        ));
        Assert.False(EntryEnvelope.TryUnwrap(
            "{\"a\":1",
            out _,
            out _
        ));
    }

    [Fact]
    public void EnvelopeWithoutVersion_IsVersionZero()
    {
        Assert.True(EntryEnvelope.TryUnwrap(
            "{\"SaveDataEntry\":1,\"Value\":7}",
            out int version,
            out JsonNode value
        ));
        Assert.Equal(
            0,
            version
        );
        Assert.Equal(
            7,
            value.GetValue<int>()
        );
    }

    [Fact]
    public void IsEnvelope_OnlyForValidEnvelopes()
    {
        Assert.True(EntryEnvelope.IsEnvelope(EntryEnvelope.Wrap(
            1,
            JsonValue.Create(5)
        )));
        Assert.True(EntryEnvelope.IsEnvelope(" { \"SaveDataEntry\" : 1 , \"Value\" : null } "));
        Assert.False(EntryEnvelope.IsEnvelope("{\"Coins\":1}"));
        Assert.False(EntryEnvelope.IsEnvelope("{\"SaveDataEntry\":1"));
        Assert.False(EntryEnvelope.IsEnvelope("text mentioning SaveDataEntry"));
        Assert.False(EntryEnvelope.IsEnvelope("{\"SaveDataEntry\":\"yes\"}"));
        Assert.False(EntryEnvelope.IsEnvelope(null));
    }
}
