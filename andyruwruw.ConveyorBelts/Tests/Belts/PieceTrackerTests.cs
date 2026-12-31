using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using Xunit;

namespace GoGoTownMods.Tests.ConveyorBelts;

public sealed class PieceTrackerTests
{
    private readonly PieceTracker _tracker = new();

    [Fact]
    public void NewPiecesAreReadAtOnceAndThenInTurn()
    {
        foreach (int id in Enumerable.Range(
            1,
            5
        ))
        {
            _tracker.Add(id);
        }

        Assert.Equal(
            new[] { 1, 2, 3, 4, 5 },
            _tracker.TakeNext(2)
        );
        Assert.Equal(
            new[] { 1, 2 },
            _tracker.TakeNext(2)
        );
        _tracker.Add(6);
        Assert.Equal(
            new[] { 3, 4, 6 },
            _tracker.TakeNext(2)
        );
        Assert.Equal(
            new[] { 5, 1 },
            _tracker.TakeNext(2)
        );
    }

    [Fact]
    public void NoPieceIsReadTwiceInOneGo()
    {
        _tracker.Add(1);
        _tracker.Add(1);
        _tracker.Add(2);

        Assert.Equal(
            new[] { 1, 2 },
            _tracker.TakeNext(20)
        );
        Assert.Equal(
            new[] { 1, 2 },
            _tracker.TakeNext(20)
        );
    }

    [Fact]
    public void DeletedPiecesAreReportedOnceAndNoLongerRead()
    {
        _tracker.Add(1);
        _tracker.Add(2);
        _tracker.TakeNext(0);

        _tracker.Remove(1);
        _tracker.Remove(77);

        Assert.Equal(
            new[] { 1 },
            _tracker.TakeGone()
        );
        Assert.Empty(_tracker.TakeGone());
        Assert.Equal(
            new[] { 2 },
            _tracker.TakeNext(20)
        );
    }

    [Fact]
    public void PiecesThatWereNeverFinishedDoNotCountAsDeleted()
    {
        _tracker.Add(1);
        _tracker.Remove(1);

        Assert.Empty(_tracker.TakeGone());
        Assert.Empty(_tracker.TakeNext(20));
        Assert.True(_tracker.IsEmpty);
    }

    [Fact]
    public void IsEmptyOnlyWhenNothingIsLeftToDo()
    {
        Assert.True(_tracker.IsEmpty);
        _tracker.Add(1);
        Assert.False(_tracker.IsEmpty);
        _tracker.TakeNext(20);
        _tracker.Remove(1);
        Assert.False(_tracker.IsEmpty);
        _tracker.TakeGone();
        Assert.True(_tracker.IsEmpty);

        _tracker.Add(2);
        _tracker.Clear();
        Assert.True(_tracker.IsEmpty);
        Assert.Equal(
            new List<int>(),
            _tracker.TakeNext(20)
        );
    }
}
