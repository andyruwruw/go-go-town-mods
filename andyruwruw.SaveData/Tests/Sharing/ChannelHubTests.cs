using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.SaveData;
using GoGoTownMods.SaveData.Core.Sharing;
using GoGoTownMods.Tests.SaveData.Api;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Sharing;

/// <summary>Messages of other mods between a host and its guests.</summary>
public sealed class ChannelHubTests
{
    private const string Belts = "me.belts";

    private readonly FakeLog _log = new();

    private readonly ChannelHub _host;

    private readonly ChannelHub _guest;

    private readonly CoopGuest _onHost = new(playerId => playerId is 7 or 8);

    private readonly List<string> _events = new();

    /// <summary>A host and a guest that are not connected yet.</summary>
    public ChannelHubTests()
    {
        _host = new ChannelHub(_log);
        _guest = new ChannelHub(_log);
    }

    private static T Sent<T>(T message)
        where T : class
    {
        var text = new ShareText();
        return ShareText.Write(message).Select(piece => text.Read<T>(piece)).ToList().Last();
    }

    [Fact]
    public void AMod_GetsTheSameChannelEveryTime()
    {
        Assert.Same(
            _host.Open(Belts),
            _host.Open(Belts)
        );
        Assert.Equal(
            new[] { Belts },
            _host.Mods
        );
        Assert.Throws<ArgumentException>(() => _host.Open(" "));
    }

    [Fact]
    public void ModsOnBothSides_AreConnected_AndOthersAreNot()
    {
        CoopChannel here = _host.Open(Belts);
        CoopChannel onlyHere = _host.Open("me.host");
        CoopChannel there = _guest.Open(Belts);
        CoopChannel onlyThere = _guest.Open("me.guest");
        here.GuestJoined += guest => _events.Add(guest.HasPlayer(8) && !guest.HasPlayer(1) ? "joined" : "wrong player");
        there.Connected += () => _events.Add("connected");

        Connect();

        Assert.Equal(
            new[] { "connected", "joined" },
            _events
        );
        Assert.Same(
            _onHost,
            Assert.Single(here.Guests)
        );
        Assert.Empty(onlyHere.Guests);
        Assert.True(there.IsConnected);
        Assert.False(onlyThere.IsConnected);
    }

    [Fact]
    public void Messages_ArriveInOrder_WithTheirBytes()
    {
        CoopChannel here = _host.Open(Belts);
        CoopChannel there = _guest.Open(Belts);
        var toGuest = new List<byte[]>();
        var toHost = new List<byte[]>();
        there.ReceivedFromHost += toGuest.Add;
        here.ReceivedFromGuest += (
            guest,
            data
        ) => toHost.Add(data);
        here.GuestJoined += guest => here.Send(
            guest,
            new byte[] { 0 }
        );
        byte[] all = Enumerable.Range(
            0,
            256
        ).Select(value => (byte)value).ToArray();

        Connect();
        here.SendToGuests(all);
        there.SendToHost(all);
        there.SendToHost(Array.Empty<byte>());
        Deliver();

        Assert.Equal(
            new[] { new byte[] { 0 }, all },
            toGuest
        );
        Assert.Equal(
            new[] { all, Array.Empty<byte>() },
            toHost
        );
    }

    [Fact]
    public void TheLongestMessage_FitsInOne()
    {
        CoopChannel here = _host.Open(Belts);
        CoopChannel there = _guest.Open(Belts);
        int length = 0;
        there.ReceivedFromHost += data => length = data.Length;
        Connect();

        here.SendToGuests(Enumerable.Repeat(
            (byte)251,
            CoopChannel.MaxLength
        ).ToArray());
        Deliver();

        Assert.Equal(
            CoopChannel.MaxLength,
            length
        );
        Assert.Throws<ArgumentException>(() => here.SendToGuests(new byte[CoopChannel.MaxLength + 1]));
        Assert.Throws<ArgumentNullException>(() => there.SendToHost(null));
    }

    [Fact]
    public void VersionsWithoutChannels_GetNoMessages()
    {
        CoopChannel here = _host.Open(Belts);
        CoopChannel there = _guest.Open(Belts);

        _guest.Connect(Sent(new HostMessage { Types = new Dictionary<string, int>() }).Channels);
        _host.Join(
            _onHost,
            Sent(new ShareReply { Types = new List<string>() }).Channels
        );
        here.SendToGuests(new byte[] { 1 });
        there.SendToHost(new byte[] { 1 });

        Assert.Empty(here.Guests);
        Assert.False(there.IsConnected);
        Assert.Empty(_onHost.Outgoing);
        Assert.Empty(_guest.TakeOutgoing());
    }

    [Fact]
    public void AMessageOfAMod_IsNoHello()
    {
        Assert.False(Sent(new ShareReply { Mod = new ModMessage() }).IsHello);
    }

    [Fact]
    public void AGuestWhoLeaves_IsGone_AndJoinsAgain()
    {
        CoopChannel here = _host.Open(Belts);
        _guest.Open(Belts);
        here.GuestJoined += guest => _events.Add("joined");
        here.GuestLeft += guest => _events.Add("left");
        here.ReceivedFromGuest += (
            guest,
            data
        ) => _events.Add("message");
        Connect();
        Connect();

        here.SendToGuests(new byte[] { 1 });
        _host.Leave(_onHost);
        here.Send(
            _onHost,
            new byte[] { 1 }
        );
        _host.Take(
            _onHost,
            new ModMessage
            {
                Mod = Belts,
                Data = new byte[] { 1 },
            }
        );

        Assert.Empty(_onHost.Outgoing);
        Assert.Equal(
            new[] { "joined", "left", "joined", "left" },
            _events
        );
    }

    [Fact]
    public void WhenTheSessionEnds_BothSidesHearIt()
    {
        CoopChannel here = _host.Open(Belts);
        CoopChannel there = _guest.Open(Belts);
        here.GuestLeft += guest => _events.Add("left");
        there.Disconnected += () => _events.Add("disconnected");
        Connect();
        there.SendToHost(new byte[] { 1 });

        _host.Close();
        _guest.Close();
        _guest.Disconnect();

        Assert.Equal(
            new[] { "left", "disconnected" },
            _events
        );
        Assert.Empty(_guest.TakeOutgoing());
    }

    [Fact]
    public void AHandlerThatFails_StopsNobodyElse()
    {
        CoopChannel here = _host.Open(Belts);
        _guest.Open(Belts);
        here.GuestJoined += guest => throw new InvalidOperationException("broken");
        here.GuestJoined += guest => _events.Add("joined");

        Connect();

        Assert.Equal(
            new[] { "joined" },
            _events
        );
        Assert.Contains(
            _log.Errors,
            error => error.Contains(Belts) && error.Contains("broken")
        );
    }

    [Fact]
    public void DamagedMessages_AreIgnored()
    {
        CoopChannel there = _guest.Open(Belts);
        _host.Open(Belts);
        there.ReceivedFromHost += data => _events.Add("message");
        Connect();

        _guest.Take(new ModMessage());
        _guest.Take(new ModMessage { Mod = Belts });
        _guest.Take(new ModMessage
        {
            Mod = "me.other",
            Data = new byte[] { 1 },
        });

        Assert.Empty(_events);
    }

    /// <summary>Does what both links do when they meet.</summary>
    private void Connect()
    {
        HostMessage answer = Sent(new HostMessage
        {
            Types = new Dictionary<string, int>(),
            Channels = _host.Mods,
        });
        _guest.Connect(answer.Channels);
        _host.Join(
            _onHost,
            Sent(new ShareReply
            {
                Types = new List<string>(),
                Channels = _guest.Mods,
            }).Channels
        );
    }

    /// <summary>Carries all waiting messages over, as text.</summary>
    private void Deliver()
    {
        while (_onHost.Outgoing.TryDequeue(out ModMessage message))
        {
            _guest.Take(Sent(new HostMessage { Mod = message }).Mod);
        }

        foreach (ModMessage message in _guest.TakeOutgoing())
        {
            _host.Take(
                _onHost,
                Sent(new ShareReply { Mod = message }).Mod
            );
        }
    }
}
