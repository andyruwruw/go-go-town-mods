using System;
using GoGoTownMods.SaveData.Core.Sharing;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Sharing;

/// <summary>
/// The chat line that tells guests what the mod could do for them.
/// </summary>
public sealed class ShareGreetingTests
{
    private static void CheckGreeting(
        GreetingTopic topic,
        int maxLength
    )
    {
        string line = ShareGreeting.Write(
            topic,
            maxLength
        );

        Assert.True(line.Length <= maxLength || line == "[SaveData 1]");
        Assert.True(ShareGreeting.TryRead(
            line,
            out int protocol
        ));
        Assert.Equal(
            ShareGreeting.Protocol,
            protocol
        );
    }

    [Theory]
    [InlineData(500)]
    [InlineData(120)]
    [InlineData(80)]
    [InlineData(60)]
    [InlineData(10)]
    public void TheGreeting_FitsWhenItCan_AndIsRecognised(int maxLength)
    {
        Assert.All(
            Enum.GetValues<GreetingTopic>(),
            topic => CheckGreeting(
                topic,
                maxLength
            )
        );
    }

    [Theory]
    [InlineData(500)]
    [InlineData(80)]
    public void GuestsWhoMayImportTheTown_AreTold(int maxLength)
    {
        Assert.Contains(
            "save this town as your own",
            ShareGreeting.Write(
                GreetingTopic.Town,
                maxLength
            )
        );
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hi there")]
    [InlineData("[Storage Plus 1] This town uses a storage mod.")]
    [InlineData("[SaveData ")]
    [InlineData("[SaveData x] hi")]
    [InlineData("[SaveData -1] hi")]
    [InlineData("look: [SaveData 1]")]
    public void OtherLines_AreNotGreetings(string line)
    {
        Assert.False(ShareGreeting.TryRead(
            line,
            out _
        ));
    }
}
