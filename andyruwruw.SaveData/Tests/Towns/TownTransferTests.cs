using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.SaveData.Core.Towns;
using GoGoTownMods.Tests.SaveData.Api;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Towns;

/// <summary>
/// The host's and the guest's side of an import, talking to each other through text pieces as in the game.
/// </summary>
public sealed class TownTransferTests : TownFiles
{
    private const long Frame = 16;

    private readonly FakeLog _hostLog = new();
    private readonly FakeLog _guestLog = new();
    private readonly FakeTownStore _guestTowns = new();
    private readonly ShareText _toGuest = new();
    private readonly ShareText _toHost = new();
    private readonly List<TownPart> _parts = new();
    private readonly TownImport _import;
    private TownFeed _feed;
    private Func<byte[]> _read;
    private bool _isAllowed = true;
    private long _now;

    public TownTransferTests()
    {
        _import = new TownImport(
            _guestTowns,
            _guestLog
        );
        _feed = new TownFeed(
            () => _read(),
            _hostLog
        );
    }

    [Fact]
    public void TheWholeTown_Arrives_AtTheSetPace()
    {
        byte[] town = Sent();
        _import.Start(true);
        Assert.Equal(
            "IMPORTING 0%",
            _import.Label
        );

        Run(seconds: 1);
        Assert.InRange(
            _parts.Count,
            15,
            25
        );
        Assert.Matches(
            "^IMPORTING [1-9][0-9]%$",
            _import.Label
        );

        Run();
        Assert.Equal(
            TownImport.DoneLabel,
            _import.Label
        );
        Assert.False(_import.IsRunning);
        Assert.Equal(
            town,
            _guestTowns.Town.ToBytes()
        );
        Assert.Equal(
            (town.Length + TownFeed.BlockLength - 1) / TownFeed.BlockLength,
            _parts.Count
        );
        Assert.Contains(
            _hostLog.Infos,
            line => line.Contains("has the whole town")
        );
        Assert.Empty(_hostLog.Warnings.Concat(_guestLog.Warnings).Concat(_guestLog.Errors));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(TownFeed.BlockLength)]
    [InlineData(TownFeed.BlockLength + 1)]
    [InlineData(TownFeed.BlockLength * 2)]
    public void EveryLength_IsCutIntoWholeBlocks(int length)
    {
        _read = () => new byte[length];
        _feed.Take(
            new TownAsk { Import = 1 },
            true
        );
        var parts = new List<TownPart>();
        for (int i = 0; i < 9; i++)
        {
            TownPart part = _feed.Next(i * 1000);
            if (part != null)
            {
                parts.Add(part);
            }
        }

        Assert.Equal(
            length,
            parts.Sum(part => part.Data.Length)
        );
        Assert.All(
            parts,
            part => Assert.Equal(
                parts.Count,
                part.Count
            )
        );
        Assert.Equal(
            Enumerable.Range(
                0,
                parts.Count
            ),
            parts.Select(part => part.Number)
        );
    }

    [Fact]
    public void ABlock_IsAShortMessage_WithNothingEscaped()
    {
        var all = new byte[TownFeed.BlockLength];
        Array.Fill(
            all,
            (byte)0xFB
        );

        int pieces = ShareText.Write(new HostMessage
        {
            Town = new TownPart
            {
                Import = 9,
                Number = 9999,
                Count = 9999,
                Data = all,
            },
        }).Count;

        Assert.InRange(
            pieces,
            20,
            21
        );
    }

    [Fact]
    public void WithoutAnAnswer_OnlyAFewBlocksAreOnTheirWay()
    {
        Sent();
        _import.Start(true);

        Run(
            kind => kind == "part",
            4
        );

        Assert.Equal(
            TownFeed.Window,
            _parts.Count
        );
    }

    [Theory]
    [InlineData("ask", 1)]
    [InlineData("ask", 2)]
    [InlineData("part", 3)]
    [InlineData("part", 60)]
    public void WhateverIsLost_IsSentAgain(
        string kind,
        int which
    )
    {
        byte[] town = Sent();
        int seen = 0;
        _import.Start(true);

        Run(sent => sent == kind && ++seen == which);

        Assert.Equal(
            TownImport.DoneLabel,
            _import.Label
        );
        Assert.Equal(
            town,
            _guestTowns.Town.ToBytes()
        );
        Assert.Equal(
            1,
            _guestTowns.Added
        );
    }

    [Fact]
    public void ABadConnection_OnlyMakesItSlower()
    {
        byte[] town = Sent(30_000);
        var random = new Random(5);
        _import.Start(true);

        Run(
            _ => random.Next(200) == 0,
            600
        );

        Assert.Equal(
            TownImport.DoneLabel,
            _import.Label
        );
        Assert.Equal(
            town,
            _guestTowns.Town.ToBytes()
        );
    }

    [Fact]
    public void AHostThatGoesSilent_EndsTheImport_AndNothingIsSaved()
    {
        Sent();
        _import.Start(true);
        Run(seconds: 1);

        Run(_ => true);

        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );
        Assert.False(_import.IsRunning);
        Assert.Equal(
            0,
            _guestTowns.Added
        );
        Assert.Contains(
            "Nothing was saved",
            Assert.Single(_guestLog.Warnings)
        );
    }

    [Fact]
    public void AfterAFailure_TheButtonWorksAgain()
    {
        byte[] town = Sent();
        _import.Start(true);
        Run(seconds: 1);
        _import.Stop();
        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );

        _import.Start(true);
        Run();

        Assert.Equal(
            town,
            _guestTowns.Town.ToBytes()
        );
    }

    [Fact]
    public void AHostThatStartedOver_DoesNotSendTheRestOfAnotherSave()
    {
        Sent();
        _import.Start(true);
        Run(seconds: 1);
        _feed = new TownFeed(
            () => _read(),
            _hostLog
        );

        Run();

        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );
        Assert.Equal(
            0,
            _guestTowns.Added
        );
    }

    [Fact]
    public void AGuestWhoMayNot_GetsNothing_UntilTheHostAllowsIt()
    {
        byte[] town = Sent();
        _isAllowed = false;
        _import.Start(true);
        Run(seconds: 10);
        Assert.Equal(
            TownImport.AskHostLabel,
            _import.Label
        );
        Assert.Equal(
            TownProblem.NotAllowed,
            Assert.Single(_parts).Problem
        );
        Assert.Null(_parts[0].Data);

        _isAllowed = true;
        _import.Start(true);
        Run();

        Assert.Equal(
            town,
            _guestTowns.Town.ToBytes()
        );
    }

    [Fact]
    public void ARefusalThatIsLost_IsRepeated()
    {
        _isAllowed = false;
        int parts = 0;
        _import.Start(true);

        Run(kind => kind == "part" && ++parts == 1);

        Assert.Equal(
            TownImport.AskHostLabel,
            _import.Label
        );
    }

    [Fact]
    public void AHostThatNeverSaved_OrCannotRead_SaysSo()
    {
        _read = () => null;
        _import.Start(true);
        Run(seconds: 1);
        Assert.Equal(
            TownImport.NotSavedLabel,
            _import.Label
        );

        _read = () => throw new IOException("busy");
        _import.Start(true);
        Run(seconds: 1);
        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );
        Assert.Contains(
            "busy",
            Assert.Single(_hostLog.Warnings)
        );
    }

    [Fact]
    public void WithoutAHostOrRoom_NothingIsAsked()
    {
        _import.Start(false);
        Assert.Equal(
            TownImport.AskHostLabel,
            _import.Label
        );
        Assert.Null(_import.Next(0));

        _guestTowns.HasRoom = false;
        _import.Start(true);
        Assert.Equal(
            TownImport.NoRoomLabel,
            _import.Label
        );
        Assert.Null(_import.Next(0));
    }

    [Fact]
    public void PressingTwice_MakesOneTown_AndOpeningTheMenuAgainAllowsAnother()
    {
        Sent();
        _import.Start(true);
        Run(seconds: 1);
        _import.Start(true);
        _import.ForgetResult();
        Assert.StartsWith(
            "IMPORTING",
            _import.Label
        );
        Run();
        _import.Start(true);
        Run();
        Assert.Equal(
            (1, TownImport.DoneLabel),
            (_guestTowns.Added, _import.Label)
        );

        _import.ForgetResult();
        Assert.Equal(
            TownImport.IdleLabel,
            _import.Label
        );
        _import.Start(true);
        Run();
        Assert.Equal(
            2,
            _guestTowns.Added
        );
    }

    [Fact]
    public void ATownTheGameDoesNotListYet_SaysToRestart()
    {
        Sent();
        _guestTowns.IsListed = false;
        _import.Start(true);
        Run();

        Assert.Equal(
            TownImport.DoneAfterRestartLabel,
            _import.Label
        );
    }

    [Fact]
    public void ATownThatCannotBeSaved_OrArrivesDamaged_Fails()
    {
        byte[] town = Sent();
        _guestTowns.Error = new IOException("disk full");
        _import.Start(true);
        Run();
        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );
        Assert.Contains(
            "disk full",
            Assert.Single(_guestLog.Errors)
        );

        _guestTowns.Error = null;
        town[500] ^= 1;
        _import.Start(true);
        Run();
        Assert.Equal(
            TownImport.FailedLabel,
            _import.Label
        );
        Assert.Contains(
            "damaged",
            Assert.Single(_guestLog.Warnings)
        );
        Assert.Equal(
            0,
            _guestTowns.Added
        );
    }

    [Fact]
    public void PartsThatMakeNoSense_AreIgnored()
    {
        Sent();
        _import.Take(new TownPart
        {
            Import = 0,
            Number = 0,
            Count = 1,
            Data = new byte[3],
        });
        _import.Start(true);
        _import.Take(new TownPart
        {
            Import = 1,
            Number = 0,
            Count = 1,
        });
        _import.Take(new TownPart
        {
            Import = 1,
            Number = 0,
            Count = TownImport.MaxBlocks + 1,
            Data = new byte[3],
        });
        _import.Take(new TownPart
        {
            Import = 2,
            Number = 0,
            Count = 1,
            Data = new byte[3],
        });
        _import.Take(new TownPart
        {
            Import = 1,
            Number = 1,
            Count = 2,
            Data = new byte[3],
        });
        _feed.Take(
            new TownAsk
            {
                Import = 1,
                Next = 0,
            },
            true
        );
        _feed.Take(
            new TownAsk
            {
                Import = 1,
                Next = 5000,
            },
            true
        );
        _feed.Take(
            new TownAsk
            {
                Import = 1,
                Next = -1,
            },
            true
        );

        Run();

        Assert.Equal(
            TownImport.DoneLabel,
            _import.Label
        );
    }

    private void Run(
        Func<string, bool> isLost = null,
        int seconds = 60
    )
    {
        isLost ??= _ => false;
        for (long end = _now + (seconds * 1000); _now < end; _now += Frame)
        {
            TownAsk ask = _import.Next(_now);
            foreach (string piece in ask == null ? new List<string>() : ShareText.Write(new ShareReply { Town = ask }).Where(piece => !isLost("ask")))
            {
                ShareReply reply = _toHost.Read<ShareReply>(piece);
                if (reply != null)
                {
                    _feed.Take(
                        reply.Town,
                        _isAllowed
                    );
                }
            }

            TownPart part = _feed.Next(_now);
            if (part != null)
            {
                _parts.Add(part);
            }

            foreach (string piece in part == null ? new List<string>() : ShareText.Write(new HostMessage { Town = part }).Where(piece => !isLost("part")))
            {
                HostMessage message = _toGuest.Read<HostMessage>(piece);
                if (message != null)
                {
                    _import.Take(message.Town);
                }
            }
        }
    }

    private byte[] Sent(int bodySize = 100_000)
    {
        byte[] town = Town(bodySize).ToBytes();
        _read = () => town;
        return town;
    }
}
