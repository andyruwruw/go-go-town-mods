using System.Collections.Generic;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Knows where the pieces of the town are in Unity's world, and gives their models the shape that fits their
/// neighbours.
/// </summary>
public sealed class PieceModels
{
    /// <summary>
    /// Time between two tries to find pieces on a level that is not loaded, in seconds.
    /// </summary>
    private const float RetrySeconds = 1f;

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The walls of the buildings next to the pieces.
    /// </summary>
    private readonly BuildingWalls _walls;

    /// <summary>
    /// The models of the pieces.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// Positions of the pieces, without those on levels that are not loaded.
    /// </summary>
    private readonly Dictionary<Cell, Vector3> _centres = new();

    /// <summary>
    /// The pieces by where they are, see <see cref="PlaceOf"/>.
    /// </summary>
    private readonly Dictionary<Vector2Int, Belt> _byPlace = new();

    /// <summary>
    /// The shapes of the pieces.
    /// </summary>
    private readonly Dictionary<Belt, PieceShape> _shapes = new();

    /// <summary>
    /// How far the pieces are lifted above the floor, in cells.
    /// </summary>
    private readonly Dictionary<Cell, float> _lifts = new();

    /// <summary>
    /// The models that show a piece of the town now.
    /// </summary>
    private readonly List<(PieceModel Model, Belt Belt)> _placed = new();

    /// <summary>
    /// The <see cref="BeltNetwork.Revision"/> that everything here is from.
    /// </summary>
    private int _networkRevision = -1;

    /// <summary>
    /// The <see cref="BuildingWalls.Revision"/> that the shapes are from.
    /// </summary>
    private int _wallsRevision = -1;

    /// <summary>
    /// The time to try missing pieces again, in seconds of Unity's unscaled time, or 0 when none are missing.
    /// </summary>
    private float _retryAt;

    /// <summary>
    /// Creates it. <see cref="Tick"/> finds the pieces.
    /// </summary>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="walls">The walls of the buildings next to the pieces.</param>
    /// <param name="look">The models of the pieces.</param>
    public PieceModels(
        BeltNetwork network,
        BuildingWalls walls,
        BeltLook look
    )
    {
        _network = network;
        _walls = walls;
        _look = look;
    }

    /// <summary>
    /// Returns the number of the place a point is in. Places are half a cell wide, so a small error doesn't matter.
    /// </summary>
    /// <param name="position">The point, in Unity's world.</param>
    private static Vector2Int PlaceOf(Vector3 position)
    {
        float halves = 2f / TownGrid.StepVector(Direction.North).magnitude;
        return new Vector2Int(
            Mathf.RoundToInt(position.x * halves),
            Mathf.RoundToInt(position.z * halves)
        );
    }

    /// <summary>
    /// Goes up whenever a position or shape may have changed.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// Returns the shape of a piece that <see cref="TryGetCentre"/> has found.
    /// </summary>
    /// <param name="belt">The piece.</param>
    public PieceShape ShapeOf(Belt belt)
    {
        return _shapes[belt];
    }

    /// <summary>
    /// Follows changes of the pieces and the buildings next to them, and gives all models their shape.
    /// </summary>
    public void Tick()
    {
        if (_networkRevision != _network.Revision
            || _wallsRevision != _walls.Revision
            || (_retryAt > 0f && Time.unscaledTime >= _retryAt))
        {
            FindPieces();
        }

        _placed.Clear();
        foreach (PieceModel model in _look.ShownModels())
        {
            if (_byPlace.TryGetValue(
                PlaceOf(model.Position),
                out Belt belt
            ) && belt.Kind == model.Kind)
            {
                model.ShowPlaced(
                    _shapes[belt],
                    LiftAt(belt.Cell)
                );
                _placed.Add((model, belt));
            }
            else
            {
                model.ShowAlone();
            }
        }
    }

    /// <summary>
    /// Moves the flaps and other parts of the pieces with the items.
    /// </summary>
    /// <param name="items">The models of the items, where they are now.</param>
    /// <param name="seconds">Seconds since the last time.</param>
    public void Move(
        BeltRenderer items,
        float seconds
    )
    {
        foreach ((PieceModel model, Belt belt) in _placed)
        {
            model.Move(
                _network,
                belt,
                _centres[belt.Cell],
                items,
                seconds
            );
        }
    }

    /// <summary>
    /// Forgets all pieces until the next <see cref="Tick"/>.
    /// </summary>
    public void Clear()
    {
        _centres.Clear();
        _byPlace.Clear();
        _shapes.Clear();
        _lifts.Clear();
        _placed.Clear();
        _networkRevision = -1;
        _retryAt = 0f;
        Revision++;
    }

    /// <summary>
    /// Finds the middle of a piece at its underside, or returns false while its level is not loaded.
    /// </summary>
    /// <param name="cell">The cell of the piece.</param>
    /// <param name="centre">The position in Unity's world.</param>
    public bool TryGetCentre(
        Cell cell,
        out Vector3 centre
    )
    {
        return _centres.TryGetValue(
            cell,
            out centre
        );
    }

    /// <summary>
    /// Returns how far a piece is lifted above the floor, in cells, to be level with the ones it is connected to.
    /// </summary>
    /// <param name="cell">The cell of the piece.</param>
    public float LiftAt(Cell cell)
    {
        return _lifts.TryGetValue(
            cell,
            out float lift
        ) ? lift : 0f;
    }

    /// <summary>
    /// Finds all pieces and their shapes again.
    /// </summary>
    private void FindPieces()
    {
        _centres.Clear();
        _byPlace.Clear();
        _shapes.Clear();
        _lifts.Clear();
        foreach (Belt belt in _network.Belts)
        {
            if (TownGrid.TryGetCentre(
                belt.Cell,
                out Vector3 centre
            ))
            {
                _centres[belt.Cell] = centre;
                _byPlace[PlaceOf(centre)] = belt;
                _shapes[belt] = PieceShaper.Of(
                    _network,
                    belt,
                    direction => _walls.At(
                        belt.Cell,
                        belt.Cell.Step(direction)
                    )
                );
            }
        }

        foreach ((Belt belt, float lift) in RunHeights.Lifts(
            _network,
            _shapes,
            belt => _centres[belt.Cell].y
        ))
        {
            _lifts[belt.Cell] = lift;
            _centres[belt.Cell] += Vector3.up * lift;
        }

        _networkRevision = _network.Revision;
        _wallsRevision = _walls.Revision;
        _retryAt = _shapes.Count < _network.Belts.Count ? Time.unscaledTime + RetrySeconds : 0f;
        Revision++;
    }
}
