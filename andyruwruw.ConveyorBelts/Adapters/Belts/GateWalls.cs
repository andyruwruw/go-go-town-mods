using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Keeps people from walking through gates. The game knows walls on the sides of a cell, so a piece gets one at each of
/// its gates.
/// </summary>
public sealed class GateWalls
{
    /// <summary>
    /// Time between two looks at what stands behind the gates, in seconds.
    /// </summary>
    private const float CheckSeconds = 1f;

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The pieces as props of the game.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// The shapes of the pieces.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The walls that the pieces have, by actor ID.
    /// </summary>
    private readonly Dictionary<int, FootprintModule.FootprintColliderFlag> _walls = new();

    /// <summary>
    /// The <see cref="PieceModels.Revision"/> that the walls are from.
    /// </summary>
    private int _revision = -1;

    /// <summary>
    /// The time of the next look, in seconds of Unity's unscaled time.
    /// </summary>
    private float _checkAt;

    /// <summary>
    /// Creates it without walls.
    /// </summary>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="pieces">The pieces as props of the game.</param>
    /// <param name="models">The shapes of the pieces.</param>
    public GateWalls(
        BeltNetwork network,
        ConveyorPieces pieces,
        PieceModels models
    )
    {
        _network = network;
        _pieces = pieces;
        _models = models;
    }

    /// <summary>
    /// Returns the game's name for a side of a cell.
    /// </summary>
    /// <param name="direction">The direction of the side.</param>
    private static FootprintModule.FootprintColliderFlag FlagOf(Direction direction)
    {
        return direction switch
        {
            Direction.North => FootprintModule.FootprintColliderFlag.N,
            Direction.East => FootprintModule.FootprintColliderFlag.E,
            Direction.South => FootprintModule.FootprintColliderFlag.S,
            _ => FootprintModule.FootprintColliderFlag.W,
        };
    }

    /// <summary>
    /// Follows changes of the pieces and of what stands behind their gates. The simulation must not be running.
    /// </summary>
    public void Tick()
    {
        if (_revision == _models.Revision && Time.unscaledTime < _checkAt)
        {
            return;
        }

        _revision = _models.Revision;
        _checkAt = Time.unscaledTime + CheckSeconds;
        foreach (Belt belt in _network.Belts)
        {
            if (!_models.TryGetCentre(
                belt.Cell,
                out Vector3 _
            ))
            {
                continue;
            }

            FootprintModule.FootprintColliderFlag walls = WallsOf(belt);
            if (!_walls.TryGetValue(
                belt.Id,
                out FootprintModule.FootprintColliderFlag known
            ) || known != walls)
            {
                // On a guest, the piece can arrive later than the host's message about it.
                if (TownGrid.SetWalls(
                    belt.Id,
                    belt.Cell.Level,
                    walls
                ))
                {
                    _walls[belt.Id] = walls;
                }
            }
        }
    }

    /// <summary>
    /// Forgets the walls until the next <see cref="Tick"/>.
    /// </summary>
    public void Clear()
    {
        _walls.Clear();
        _revision = -1;
    }

    /// <summary>
    /// Returns the walls a piece needs now.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private FootprintModule.FootprintColliderFlag WallsOf(Belt belt)
    {
        return PieceShaper.BlockedSides(
            belt.Kind,
            _models.ShapeOf(belt)
        )
            .Select(turns => belt.Facing.Turn(turns))
            .Where(direction => !HasProp(belt.Cell.Step(direction)))
            .Aggregate(
                FootprintModule.FootprintColliderFlag.NONE,
                (walls, direction) => walls | FlagOf(direction)
            );
    }

    /// <summary>
    /// Returns true when something other than a piece stands in a cell. Its own walls are enough, and a wall in front
    /// of it could block a door.
    /// </summary>
    /// <param name="cell">The cell.</param>
    private bool HasProp(Cell cell)
    {
        return _network.At(cell) == null && TownGrid.ActorsAt(cell).Any(actorId =>
            ActorManager.Instance?.GetActorType(actorId)?.TryCast<PropActorType>() != null
            && !_pieces.TryGetKind(
                actorId,
                out BeltKind _
            ));
    }
}
