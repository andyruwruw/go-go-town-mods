using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Core.Towns;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Sharing;

/// <summary>What a guest answers.</summary>
public sealed class ShareReplyTests
{
    private static ShareReply Sent(ShareReply reply)
    {
        return new ShareText().Read<ShareReply>(ShareText.Write(reply).Single());
    }

    [Fact]
    public void AHello_IsNoAnswer()
    {
        Assert.True(Sent(new ShareReply()).IsHello);
    }

    [Fact]
    public void AnEmptyList_IsAnAnswer()
    {
        Assert.False(Sent(new ShareReply { Types = new List<string>() }).IsHello);
    }

    [Fact]
    public void SomethingAboutTheTown_IsNoHello()
    {
        Assert.False(Sent(new ShareReply { Town = new TownAsk() }).IsHello);
    }
}
