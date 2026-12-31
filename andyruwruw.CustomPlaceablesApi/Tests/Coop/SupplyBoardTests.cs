using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.CustomPlaceables.Core.Coop;
using GoGoTownMods.CustomPlaceables.Core.Tech;
using Xunit;

namespace GoGoTownMods.Tests.CustomPlaceablesApi.Coop;

/// <summary>What guests know about the number of props that are left, and what more of them cost.</summary>
public sealed class SupplyBoardTests
{
    private const string Bench = "me.garden/bench";

    private readonly RebuyOffer _offer = new(
        4,
        70,
        10,
        140
    );

    private readonly Dictionary<string, PropSupply> _town = new();

    private readonly SupplyBoard _host = new();

    private readonly SupplyBoard _guest = new();

    private static T Sent<T>(T message)
        where T : class
    {
        return CoopText.Read<T>(CoopText.Write(message));
    }

    [Fact]
    public void AGuestSeesWhatTheHostSees()
    {
        Buy(2);

        Assert.Empty(Share());

        PropSupply supply = _guest.Of(Bench);
        Assert.Equal(
            12,
            supply.Limit
        );
        Assert.Equal(
            4,
            supply.Amount
        );
        Assert.Equal(
            90,
            supply.Price
        );
    }

    [Fact]
    public void AGuestHearsOfEachPurchaseOnce()
    {
        Buy(0);
        Share();
        Buy(1);

        Assert.Equal(
            new[] { Bench },
            Share()
        );
        Assert.Empty(Share());
        Assert.Equal(
            8,
            _guest.Of(Bench).Limit
        );
    }

    [Fact]
    public void ABoughtPackageIsNoRebuy()
    {
        Buy(1);
        Share();
        _town[Bench] = PropSupply.Of(
            new[] { 4, 6 },
            _offer,
            1
        );

        Assert.Empty(Share());
        Assert.Equal(
            14,
            _guest.Of(Bench).Limit
        );
    }

    [Fact]
    public void OnlyChangesAreSent_AndEverythingToAGuestWhoJoins()
    {
        _town["me.garden/free"] = PropSupply.Of(
            null,
            _offer,
            0
        );
        Buy(0);
        Assert.Equal(
            new[] { Bench },
            _host.Update(_town).Single().Keys
        );
        Assert.Empty(_host.Update(_town));

        _host.All().ForEach(message => _guest.Take(Sent(message)));

        Assert.Equal(
            4,
            _guest.Of(Bench).Limit
        );
        Assert.Null(_guest.Of("me.garden/free").Limit);
    }

    [Fact]
    public void ManyPropsAreSplit_AndNoneIsLost()
    {
        for (int i = 0; i < 250; i++)
        {
            _town[$"me.garden/{i}"] = PropSupply.Of(
                new[] { i },
                null,
                0
            );
        }

        List<Dictionary<string, PropSupply>> messages = _host.Update(_town);
        messages.ForEach(message => _guest.Take(Sent(message)));

        Assert.Equal(
            3,
            messages.Count
        );
        Assert.All(
            messages,
            message => Assert.True(CoopText.Write(message).Length < 32 * 1024)
        );
        Assert.Equal(
            249,
            _guest.Of("me.garden/249").Limit
        );
    }

    [Fact]
    public void TheNextTownStartsWithoutLimits()
    {
        Buy(1);
        Share();

        _guest.Clear();

        Assert.Null(_guest.Of(Bench).Limit);
        Assert.Equal(
            0,
            _guest.Of(Bench).Amount
        );
    }

    [Fact]
    public void ARequestArrivesAsItWasSent_AndOtherBytesAreIgnored()
    {
        RebuyRequest request = Sent(new RebuyRequest
        {
            PlayerId = 77,
            Prop = Bench,
        });

        Assert.Equal(
            77,
            request.PlayerId
        );
        Assert.Equal(
            Bench,
            request.Prop
        );
        Assert.Null(CoopText.Read<RebuyRequest>(new byte[] { 1, 2, 3 }));
    }

    [Theory]
    [InlineData(1, null, 0, null)]
    [InlineData(1, 4, 0, 4)]
    [InlineData(1, -1, 3, null)]
    [InlineData(0, 4, 3, 4)]
    public void WithoutAnOffer_OnlyPackagesCount(
        int offers,
        int? package,
        int purchases,
        int? limit
    )
    {
        PropSupply supply = PropSupply.Of(
            package == null ? null : new[] { package.Value },
            offers == 0 ? null : _offer,
            purchases
        );

        Assert.Equal(
            limit,
            supply.Limit
        );
        Assert.Equal(
            offers == 0 || package == null ? 0 : 4,
            supply.Amount
        );
    }

    private void Buy(int purchases)
    {
        _town[Bench] = PropSupply.Of(
            new[] { 4 },
            _offer,
            purchases
        );
    }

    /// <summary>Sends what has changed, and returns what the guest hears was bought.</summary>
    private List<string> Share()
    {
        return _host.Update(_town).SelectMany(message => _guest.Take(Sent(message))).ToList();
    }
}
