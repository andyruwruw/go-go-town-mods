using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Remembers how far the buildings next to the pieces are away, and looks again at a few of them in every frame.
/// Buildings come, go, and change without an event for it.
/// </summary>
public sealed class BuildingWalls
{
    /// <summary>
    /// How many sides of new pieces are looked at in each frame.
    /// </summary>
    private const int NewPerFrame = 10;

    /// <summary>
    /// How many known sides are looked at again in each frame.
    /// </summary>
    private const int ChecksPerFrame = 2;

    /// <summary>
    /// The steps that distances are rounded to, in cells. Every distance needs its own meshes.
    /// </summary>
    private const float Step = 0.02f;

    /// <summary>
    /// The distances in cells from the middle of a piece to the building in the next cell, null without a building.
    /// </summary>
    private readonly Dictionary<(Cell Belt, Cell Next), float?> _walls = new();

    /// <summary>
    /// The sides where a piece would serve a building.
    /// </summary>
    private readonly List<(Cell Belt, Cell Next, bool IsExit)> _sides = new();

    /// <summary>
    /// The sides that nobody has looked at yet.
    /// </summary>
    private readonly Queue<(Cell Belt, Cell Next, bool IsExit)> _new = new();

    /// <summary>
    /// The <see cref="BeltNetwork.Revision"/> that the sides are from.
    /// </summary>
    private int _networkRevision = -1;

    /// <summary>
    /// The position in <see cref="_sides"/> of the one to look at next.
    /// </summary>
    private int _turn;

    /// <summary>
    /// Goes up whenever a distance has changed.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// Returns the distance from the middle of a piece to the building in the next cell, or null when there is none.
    /// </summary>
    /// <param name="belt">The cell of the piece.</param>
    /// <param name="next">The next cell.</param>
    /// <param name="unknown">What to return when nobody has looked yet.</param>
    public float? At(
        Cell belt,
        Cell next,
        float? unknown = null
    )
    {
        return _walls.TryGetValue(
            (belt, next),
            out float? wall
        ) ? wall : unknown;
    }

    /// <summary>
    /// Forgets everything.
    /// </summary>
    public void Clear()
    {
        _walls.Clear();
        _networkRevision = -1;
    }

    /// <summary>
    /// Looks at the buildings next to new pieces, and at a few others.
    /// </summary>
    /// <param name="network">All pieces.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    public void Tick(
        BeltNetwork network,
        MachineAccess machines
    )
    {
        if (_networkRevision != network.Revision)
        {
            FindSides(network);
        }

        for (int i = 0; i < NewPerFrame && _new.Count > 0; i++)
        {
            Look(
                _new.Dequeue(),
                machines
            );
        }

        for (int i = 0; i < Math.Min(
            ChecksPerFrame,
            _sides.Count
        ); i++)
        {
            _turn = (_turn + 1) % _sides.Count;
            Look(
                _sides[_turn],
                machines
            );
        }
    }

    /// <summary>
    /// Finds the sides where pieces would serve buildings, and forgets the distances on other sides.
    /// </summary>
    /// <param name="network">All pieces.</param>
    private void FindSides(BeltNetwork network)
    {
        _networkRevision = network.Revision;
        _sides.Clear();
        _new.Clear();
        foreach (Belt belt in network.Belts)
        {
            foreach (Direction direction in Enum.GetValues<Direction>())
            {
                Cell next = belt.Cell.Step(direction);
                if (PieceShaper.ServesBuildings(
                    belt,
                    direction
                ) && network.At(next) == null)
                {
                    _sides.Add((belt.Cell, next, BeltShape.Exits(
                        belt,
                        direction
                    )));
                }
            }
        }

        HashSet<(Cell, Cell)> current = new(_sides.Select(side => (side.Belt, side.Next)));
        foreach ((Cell, Cell) old in _walls.Keys.Where(key => !current.Contains(key)).ToList())
        {
            _walls.Remove(old);
        }

        foreach ((Cell Belt, Cell Next, bool IsExit) side in _sides.Where(side => !_walls.ContainsKey((side.Belt, side.Next))))
        {
            _new.Enqueue(side);
        }
    }

    /// <summary>
    /// Looks at a side again.
    /// </summary>
    /// <param name="side">The side.</param>
    /// <param name="machines">The buildings next to the belts.</param>
    private void Look(
        (Cell Belt, Cell Next, bool IsExit) side,
        MachineAccess machines
    )
    {
        (Cell Belt, Cell Next) key = (side.Belt, side.Next);
        float? wall = null;
        if (machines.IsBuilding(
            side.Belt,
            side.Next,
            side.IsExit,
            out List<int> actorIds
        ))
        {
            // Without a model there is nothing to measure: it is still loading, or out of sight.
            wall = ModelWalls.Measure(
                actorIds,
                side.Belt,
                side.Next
            ) is float distance
                ? MathF.Round(distance / Step) * Step
                : At(
                    side.Belt,
                    side.Next
                ) ?? BeltSizes.StraightReach;
        }

        if (!_walls.TryGetValue(
            key,
            out float? known
        ) || known != wall)
        {
            _walls[key] = wall;
            Revision++;
        }
    }
}
