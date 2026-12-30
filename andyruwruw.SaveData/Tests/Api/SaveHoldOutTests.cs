using System;
using System.Collections.Generic;
using GoGoTownMods.SaveData;
using GoGoTownMods.Tests.SaveData.Api;
using Xunit;

namespace GoGoTownMods.Tests.SaveData;

public class SaveHoldOutTests
{
    private readonly SortedSet<string> _town = new() { "a", "b", "c" };
    private readonly List<string> _putBack = new();
    private readonly FakeLog _log = new();
    private readonly SaveHoldOut _holdOut = new();

    public SaveHoldOutTests()
    {
        _holdOut.Begin(
            _log,
            "my.mod"
        );
    }

    [Fact]
    public void EverythingGoesBack_NewestFirst()
    {
        TakeOut("a");
        TakeOut("b");
        Assert.Equal(
            new[] { "c" },
            _town
        );
        Assert.Equal(
            2,
            _holdOut.Count
        );

        _holdOut.End();

        Assert.Equal(
            new[] { "b", "a" },
            _putBack
        );
        Assert.Equal(
            new[] { "a", "b", "c" },
            _town
        );
        Assert.Empty(_log.Errors);
    }

    [Fact]
    public void ChangeThatFailsPartway_IsPutBackAtOnce()
    {
        TakeOut("a");

        Assert.Throws<InvalidOperationException>(() => TakeOut(
            "b",
            true
        ));

        Assert.Equal(
            new[] { "b", "c" },
            _town
        );
        Assert.Equal(
            1,
            _holdOut.Count
        );
    }

    [Fact]
    public void Group_ComesOutCompletelyOrNotAtAll()
    {
        Assert.True(_holdOut.TryTakeOutTogether(
            "the first",
            () => TakeOut("a")
        ));
        Assert.False(_holdOut.TryTakeOutTogether(
            "the others",
            () =>
            {
                TakeOut("b");
                TakeOut(
                    "c",
                    true
                );
            }
        ));

        Assert.Equal(
            new[] { "b", "c" },
            _town
        );
        Assert.Equal(
            new[] { "the others" },
            _holdOut.LeftIn
        );
        Assert.StartsWith(
            "my.mod: could not take the others out",
            Assert.Single(_log.Errors)
        );
    }

    [Fact]
    public void PutBack_StartsOver()
    {
        TakeOut("a");
        _holdOut.TryTakeOutTogether(
            "b",
            () => TakeOut(
                "b",
                true
            )
        );

        Assert.Equal(
            0,
            _holdOut.PutBack()
        );

        Assert.Equal(
            3,
            _town.Count
        );
        Assert.Empty(_holdOut.LeftIn);
        TakeOut("c");
        Assert.Equal(
            1,
            _holdOut.Count
        );
    }

    [Fact]
    public void FailingPutBack_IsLogged_AndTheRestStillGoesBack()
    {
        TakeOut("a");
        _holdOut.TakeOut(
            () => { },
            () => throw new InvalidOperationException("stuck")
        );
        TakeOut("b");

        Assert.Equal(
            1,
            _holdOut.PutBack()
        );

        Assert.Equal(
            3,
            _town.Count
        );
        Assert.Contains(
            "stuck",
            Assert.Single(_log.Errors)
        );
    }

    [Fact]
    public void OutsideASave_NothingCanBeTakenOut()
    {
        _holdOut.End();

        Assert.Throws<InvalidOperationException>(() => TakeOut("a"));
        Assert.Throws<InvalidOperationException>(() => _holdOut.TryTakeOutTogether(
            "a",
            () => TakeOut("a")
        ));
        Assert.Equal(
            3,
            _town.Count
        );
        Assert.Equal(
            0,
            _holdOut.PutBack()
        );
    }

    private void TakeOut(
        string name,
        bool failAfterRemoving = false
    )
    {
        _holdOut.TakeOut(
            () =>
            {
                _town.Remove(name);
                if (failAfterRemoving)
                {
                    throw new InvalidOperationException("no");
                }
            },
            () =>
            {
                _town.Add(name);
                _putBack.Add(name);
            }
        );
    }
}
