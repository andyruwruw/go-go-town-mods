using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData.Core.Sharing;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Sharing;

/// <summary>Messages as short pieces of text and back.</summary>
public sealed class ShareTextTests
{
    private readonly ShareText _incoming = new();

    private static HostMessage Message(
        int first,
        int types
    )
    {
        return new HostMessage
        {
            Types = Enumerable.Range(
                first,
                types
            ).ToDictionary(
                number => $"me.mod/statue \"é\" {number}",
                number => number
            ),
        };
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(200)]
    public void AMessage_ArrivesAsItWasSent(int types)
    {
        HostMessage sent = Message(
            7,
            types
        );
        List<string> pieces = ShareText.Write(sent);

        HostMessage read = Read(pieces);

        Assert.All(
            pieces,
            piece => Assert.InRange(
                piece.Length,
                1,
                ShareText.PieceLength
            )
        );
        Assert.Equal(
            sent.Types,
            read.Types
        );
        Assert.Null(read.Town);
    }

    [Fact]
    public void AMessageOfExactlyOnePiece_NeedsNoSecondOne()
    {
        int fits = Enumerable.Range(
            0,
            300
        ).First(length => ShareText.Write(new string(
            'a',
            length
        ))[0].Length == ShareText.PieceLength);

        Assert.Equal(
            new[] { 1, 2 },
            new[] { fits, fits + 1 }.Select(length => ShareText.Write(new string(
                'a',
                length
            )).Count)
        );
    }

    [Fact]
    public void WhicheverPieceIsLost_TheMessageIsSkipped_AndALaterOneIsRead()
    {
        int count = ShareText.Write(Message(
            1,
            30
        )).Count;
        Assert.True(count > 3);
        for (int lost = 0; lost < count; lost++)
        {
            List<string> pieces = ShareText.Write(Message(
                1,
                30
            ));
            pieces.RemoveAt(lost);
            Assert.Null(Read(pieces));
            Read(ShareText.Write(Message(
                2,
                1
            )));

            CheckNextIsRead(3);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData(".")]
    [InlineData(".{}")]
    [InlineData(".x {}")]
    [InlineData(".3 {}")]
    [InlineData(".2 {]")]
    [InlineData(".4 null")]
    [InlineData(".2 []")]
    public void AnythingElse_IsIgnored(string piece)
    {
        Assert.Null(_incoming.Read<HostMessage>(piece));
        CheckNextIsRead(4);
    }

    [Fact]
    public void AnEndlessMessage_DoesNotFillTheMemory()
    {
        for (int i = 0; i < 10000; i++)
        {
            Assert.Null(_incoming.Read<HostMessage>("+" + new string(
                '1',
                199
            )));
        }

        Assert.Null(_incoming.Read<HostMessage>(".1"));
        CheckNextIsRead(5);
    }

    private HostMessage Read(IEnumerable<string> pieces)
    {
        return pieces.Select(piece => _incoming.Read<HostMessage>(piece)).LastOrDefault(message => message != null);
    }

    private void CheckNextIsRead(int number)
    {
        Assert.Equal(
            number,
            Assert.Single(Read(ShareText.Write(Message(
                number,
                1
            ))).Types).Value
        );
    }
}
