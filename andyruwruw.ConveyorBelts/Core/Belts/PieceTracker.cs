using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// Collects which pieces the game created and destroyed, until there is time to look at them.
/// </summary>
public sealed class PieceTracker
{
    /// <summary>
    /// Actor IDs of the pieces in the town.
    /// </summary>
    private readonly HashSet<int> _standing = new();

    /// <summary>
    /// Actor IDs of new pieces.
    /// </summary>
    private readonly List<int> _new = new();

    /// <summary>
    /// Actor IDs of destroyed pieces.
    /// </summary>
    private readonly List<int> _gone = new();

    /// <summary>
    /// The order in which the pieces are looked at again.
    /// </summary>
    private readonly Queue<int> _round = new();

    /// <summary>
    /// True while no piece is in the town and none was just destroyed.
    /// </summary>
    public bool IsEmpty => _standing.Count == 0 && _gone.Count == 0;

    /// <summary>
    /// Adds a new piece.
    /// </summary>
    /// <param name="id">Its actor ID.</param>
    public void Add(int id)
    {
        if (_standing.Add(id))
        {
            _new.Add(id);
        }
    }

    /// <summary>
    /// Takes note of a destroyed actor, if it was a piece.
    ///
    /// A piece that nobody has looked at yet was never finished, so it doesn't count as deleted.
    /// </summary>
    /// <param name="id">Its actor ID.</param>
    public void Remove(int id)
    {
        if (_standing.Remove(id) && !_new.Remove(id))
        {
            _gone.Add(id);
        }
    }

    /// <summary>
    /// Returns the pieces that were destroyed since the last call.
    /// </summary>
    public List<int> TakeGone()
    {
        List<int> gone = _gone.ToList();
        _gone.Clear();
        return gone;
    }

    /// <summary>
    /// Returns all new pieces, oldest first, and a few of the others, so that every piece has its turn.
    /// </summary>
    /// <param name="count">How many of the others to return.</param>
    public List<int> TakeNext(int count)
    {
        var next = new List<int>();
        for (int i = _round.Count; i > 0 && next.Count < count; i--)
        {
            int id = _round.Dequeue();
            if (_standing.Contains(id))
            {
                next.Add(id);
                _round.Enqueue(id);
            }
        }

        foreach (int id in _new.OrderBy(id => id))
        {
            next.Add(id);
            _round.Enqueue(id);
        }

        _new.Clear();
        return next;
    }

    /// <summary>
    /// Forgets all pieces.
    /// </summary>
    public void Clear()
    {
        _standing.Clear();
        _new.Clear();
        _gone.Clear();
        _round.Clear();
    }
}
