using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core.Coop;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class CoopMessageTests
{
    [Fact]
    public void Settings_come_back_as_they_were_sent()
    {
        var settings = new Dictionary<string, int>
        {
            ["Speed"] = 150,
            ["Enabled"] = 0,
        };
        Assert.True(CoopMessage.TryRead(
            CoopMessage.Write(settings),
            out Dictionary<string, int> received
        ));
        Assert.Equal(
            settings,
            received
        );
    }

    [Fact]
    public void Each_kind_of_message_is_only_read_as_what_it_is()
    {
        byte[] settings = CoopMessage.Write(new Dictionary<string, int>());
        byte[] belts = CoopMessage.Write(new BeltBatch());
        Assert.False(CoopMessage.TryRead(
            settings,
            out BeltBatch _
        ));
        Assert.False(CoopMessage.TryRead(
            belts,
            out Dictionary<string, int> _
        ));
    }

    [Fact]
    public void Damaged_messages_are_left_alone()
    {
        byte[] belts = CoopMessage.Write(new BeltBatch
        {
            Steps =
            {
                new BeltStep
                {
                    Changes =
                    {
                        new PieceChange
                        {
                            Id = 5,
                            Load = new PieceLoad
                            {
                                Item = new ItemState
                                {
                                    Id = 1,
                                    Name = "Wood",
                                },
                            },
                        },
                    },
                },
            },
        });
        for (int length = 0; length < belts.Length; length++)
        {
            Assert.False(CoopMessage.TryRead(
                belts.Take(length).ToArray(),
                out BeltBatch _
            ));
        }

        byte[] other = belts.ToArray();
        other[1]++;
        Assert.False(CoopMessage.TryRead(
            other,
            out BeltBatch _
        ));
    }
}
