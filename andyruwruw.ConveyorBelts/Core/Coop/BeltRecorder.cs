using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core.Coop;

/// <summary>
/// Writes down what happens on the host's belts, for guests to play back with <see cref="BeltPlayback"/>.
///
/// Items move along without a word. Only what guests can't foresee is written down, which is everything that differs
/// from a <see cref="BeltCopy"/> like the ones they have.
/// </summary>
internal sealed class BeltRecorder
{
    /// <summary>
    /// The most changes in one message, so that it doesn't get longer than SaveData allows.
    /// </summary>
    public const int ChangesPerBatch = 120;

    /// <summary>
    /// The host's pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The belts as the guests have them.
    /// </summary>
    private readonly BeltCopy _copy;

    /// <summary>
    /// Returns the place that a new item had in a building or a player's hands, or null.
    /// </summary>
    private readonly Func<Belt, BeltItem, Vector3?> _origin;

    /// <summary>
    /// The changes since the last <see cref="Take"/>.
    /// </summary>
    private readonly List<BeltStep> _steps = new();

    /// <summary>
    /// The current moment, like <see cref="BeltStep.At"/>.
    /// </summary>
    private double _now;

    /// <summary>
    /// The moment of the last <see cref="Take"/>.
    /// </summary>
    private double _taken;

    /// <summary>
    /// The <see cref="BeltItem.Id"/> of the newest item.
    /// </summary>
    private int _lastItem;

    /// <summary>
    /// The <see cref="BeltNetwork.Revision"/> that <see cref="_copy"/> is from.
    /// </summary>
    private int _revision = -1;

    /// <summary>
    /// True when the items of every piece have to be written down again.
    /// </summary>
    private bool _isRepeating;

    /// <summary>
    /// Creates a recorder that has seen nothing.
    /// </summary>
    /// <param name="network">The host's pieces with their items.</param>
    /// <param name="speed">
    /// Returns the speed of a kind of piece, as a factor. Null for the same speed everywhere.
    /// </param>
    /// <param name="origin">
    /// Returns the place that a new item had in a building or a player's hands, in Unity's world, or null. Null when it
    /// is never known.
    /// </param>
    public BeltRecorder(
        BeltNetwork network,
        Func<BeltKind, float> speed = null,
        Func<Belt, BeltItem, Vector3?> origin = null
    )
    {
        _network = network;
        _copy = new BeltCopy(
            new BeltNetwork { IsCopy = true },
            speed
        );
        _origin = origin ?? ((
            _,
            _
        ) => null);
    }

    /// <summary>
    /// Returns true when an item is described the same on both sides.
    /// </summary>
    /// <param name="item">The host's item, or null.</param>
    /// <param name="copy">The guests' item, or null.</param>
    private static bool IsSame(
        BeltItem item,
        BeltItem copy
    )
    {
        return item == null || copy == null ? item == copy : item.IsSameAs(copy);
    }

    /// <summary>
    /// Returns true when guests see the same items on a piece.
    /// </summary>
    /// <param name="belt">The host's piece.</param>
    /// <param name="copy">The guests' piece.</param>
    private static bool IsSameLoad(
        Belt belt,
        Belt copy
    )
    {
        return IsSame(
            belt.Item,
            copy.Item
        ) && IsSame(
            belt.Joining,
            copy.Joining
        ) && IsSame(
            belt.Leaving,
            copy.Leaving
        ) && IsSame(
            belt.OnTop,
            copy.OnTop
        ) && belt.LastFedFrom == copy.LastFedFrom && belt.Teleports == copy.Teleports;
    }

    /// <summary>
    /// Divides changes into messages. There is always at least one.
    /// </summary>
    /// <param name="isStart">True when the guest forgets everything first.</param>
    /// <param name="from">The moment the first message starts at.</param>
    /// <param name="to">The moment the last one ends at.</param>
    /// <param name="steps">The changes, oldest first.</param>
    private static List<BeltBatch> Divide(
        bool isStart,
        double from,
        double to,
        IEnumerable<BeltStep> steps
    )
    {
        List<BeltStep> parts = steps.SelectMany(step => step.Changes.Chunk(ChangesPerBatch).Select(part => new BeltStep
        {
            At = step.At,
            Changes = part.ToList(),
        })).ToList();
        var batches = new List<BeltBatch>();
        do
        {
            int changes = 0;
            List<BeltStep> next = parts.TakeWhile(step => (changes += step.Changes.Count) <= ChangesPerBatch).ToList();
            parts.RemoveRange(
                0,
                next.Count
            );
            double end = parts.Count == 0 ? to : next[^1].At;
            batches.Add(new BeltBatch
            {
                IsStart = isStart && batches.Count == 0,
                From = from,
                To = end,
                Steps = next,
            });
            from = end;
        }
        while (parts.Count > 0);
        return batches;
    }

    /// <summary>
    /// Writes the items of all pieces down again the next time, after guests got other speeds a moment too early or too
    /// late.
    /// </summary>
    public void Repeat()
    {
        _isRepeating = true;
    }

    /// <summary>
    /// Writes down what is different from the last time.
    /// </summary>
    /// <param name="cells">How many cells a piece at normal speed has moved its item since then.</param>
    public void Record(float cells)
    {
        _now += cells;
        _copy.Advance(cells);
        var changes = new List<PieceChange>();
        if (_revision != _network.Revision)
        {
            _revision = _network.Revision;
            changes.AddRange(_copy.Network.Belts.Where(copy => !IsThere(copy.Id)).Select(copy => new PieceChange
            {
                Id = copy.Id,
                IsGone = true,
            }));
            changes.ForEach(_copy.Apply);
        }

        foreach (Belt belt in _network.Belts)
        {
            PieceChange change = Compare(
                belt,
                _copy.Network.Find(belt.Id)
            );
            if (change != null)
            {
                _copy.Apply(change);
                changes.Add(change);
            }
        }

        _isRepeating = false;
        if (changes.Count > 0)
        {
            _steps.Add(new BeltStep
            {
                At = _now,
                Changes = changes,
            });
        }
    }

    /// <summary>
    /// Returns the messages about everything since the last call, or none when nothing has moved or changed.
    /// </summary>
    public List<BeltBatch> Take()
    {
        if (_now == _taken && _steps.Count == 0)
        {
            return new List<BeltBatch>();
        }

        List<BeltBatch> batches = Divide(
            false,
            _taken,
            _now,
            _steps
        );
        _steps.Clear();
        _taken = _now;
        return batches;
    }

    /// <summary>
    /// Returns the messages for a guest who knows nothing yet. Send everyone what <see cref="Take"/> returns first, so
    /// that the next message goes on from here for all of them.
    /// </summary>
    public List<BeltBatch> TakeAll()
    {
        // All places come first, because a teleporter's partner has to be there.
        IReadOnlyList<Belt> belts = _copy.Network.Belts;
        return Divide(
            true,
            _now,
            _now,
            new[]
            {
                new BeltStep
                {
                    At = _now,
                    Changes = belts.Select(belt => new PieceChange
                    {
                        Id = belt.Id,
                        Place = PiecePlace.Of(belt),
                    }).ToList(),
                },
                new BeltStep
                {
                    At = _now,
                    Changes = belts.Select(belt => new PieceChange
                    {
                        Id = belt.Id,
                        Load = Describe(belt),
                    }).ToList(),
                },
            }
        );
    }

    /// <summary>
    /// Forgets everything, because there are no guests who know it.
    /// </summary>
    public void Clear()
    {
        _copy.Clear();
        _steps.Clear();
        _taken = _now;
        _revision = -1;
        _isRepeating = false;
    }

    /// <summary>
    /// Returns true when a piece is still in the town and has its cell.
    /// </summary>
    /// <param name="id">The actor ID of the piece.</param>
    private bool IsThere(int id)
    {
        Belt belt = _network.Find(id);
        return belt != null && _network.At(belt.Cell) == belt;
    }

    /// <summary>
    /// Returns the actor ID of a teleporter's other end, or null. One that shares its cell while it is moved doesn't
    /// count, because guests don't have it.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private int? PartnerOf(Belt belt)
    {
        return belt.Partner != null && IsThere(belt.Partner.Id) ? belt.Partner.Id : null;
    }

    /// <summary>
    /// Returns what guests have to hear about a piece, or null when they know it all.
    /// </summary>
    /// <param name="belt">The host's piece.</param>
    /// <param name="copy">The guests' piece, or null when they have none.</param>
    private PieceChange Compare(
        Belt belt,
        Belt copy
    )
    {
        bool isSamePlace = copy != null
            && copy.Kind == belt.Kind
            && copy.Cell == belt.Cell
            && copy.Facing == belt.Facing
            && copy.Setup.IsSameAs(belt.Setup);

        // Moving a piece changes its items on both sides, so they are written down with it.
        if (isSamePlace && !_isRepeating && PartnerOf(belt) == copy.Partner?.Id && IsSameLoad(
            belt,
            copy
        ))
        {
            return null;
        }

        return new PieceChange
        {
            Id = belt.Id,
            Place = isSamePlace ? null : PiecePlace.Of(belt),
            Load = Describe(belt),
        };
    }

    /// <summary>
    /// Describes the items on a piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private PieceLoad Describe(Belt belt)
    {
        return new PieceLoad
        {
            Item = Describe(
                belt,
                belt.Item
            ),
            Joining = Describe(
                belt,
                belt.Joining
            ),
            Leaving = Describe(
                belt,
                belt.Leaving
            ),
            OnTop = Describe(
                belt,
                belt.OnTop
            ),
            LastFedFrom = belt.LastFedFrom,
            Partner = PartnerOf(belt),
            Teleports = belt.Teleports,
        };
    }

    /// <summary>
    /// Describes an item, and gives it a number when it is new. Returns null for null.
    /// </summary>
    /// <param name="belt">The piece it is on.</param>
    /// <param name="item">The item, or null.</param>
    private ItemState Describe(
        Belt belt,
        BeltItem item
    )
    {
        if (item == null)
        {
            return null;
        }

        Vector3? origin = null;
        if (item.Id == 0)
        {
            item.Id = ++_lastItem;
            origin = _origin(
                belt,
                item
            );
        }

        return item.Describe(origin);
    }
}
