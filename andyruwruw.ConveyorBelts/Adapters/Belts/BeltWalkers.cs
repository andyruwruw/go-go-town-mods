using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Level;
using Core.Player;
using Core.Visuals.Types;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Moves players along with the belts they are on, and shows them standing on top. Residents plan their ways around the
/// pieces (<see cref="PieceModules"/>), so one who still ends up on a piece is put next to it.
///
/// The game moves everybody on its simulation thread, so <see cref="Move"/> only uses a copy of the pieces.
/// </summary>
public sealed class BeltWalkers
{
    /// <summary>
    /// The input that counts as walking, squared.
    /// </summary>
    private const float LeastInput = 0.01f;

    /// <summary>
    /// The distance from the middle of a cell to its sides.
    /// </summary>
    private const float HalfCell = 0.5f;

    /// <summary>
    /// The pieces.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The speeds of the belts.
    /// </summary>
    private readonly ConveyorSettings _settings;

    /// <summary>
    /// The places and shapes of the pieces.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The pieces by cell. It is replaced and never changed.
    /// </summary>
    private volatile Dictionary<Cell, BeltLane> _lanes = new();

    /// <summary>
    /// The <see cref="PieceModels.Revision"/> that <see cref="_lanes"/> are from.
    /// </summary>
    private int _revision = -1;

    /// <summary>
    /// Creates it without belts.
    /// </summary>
    /// <param name="network">The pieces.</param>
    /// <param name="settings">The speeds of the belts.</param>
    /// <param name="models">Where the pieces are.</param>
    public BeltWalkers(
        BeltNetwork network,
        ConveyorSettings settings,
        PieceModels models
    )
    {
        _network = network;
        _settings = settings;
        _models = models;
    }

    /// <summary>
    /// Returns true for players and for the people of the town.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    private static bool IsPerson(int actorId)
    {
        return PlayerManager.IsPlayer(actorId) || ActorManager.Instance?.GetActorType(actorId)?.TryCast<AgentActorType>() != null;
    }

    /// <summary>
    /// Puts somebody on the nearest cell that people can walk on. No path starts on a piece, so they could never leave.
    /// </summary>
    /// <param name="actorId">Their actor ID.</param>
    /// <param name="lane">The piece they are on.</param>
    private static void StepOff(
        int actorId,
        BeltLane lane
    )
    {
        if (!GridHelper.GetSafePosition(
            PositionModule.Components.Get(actorId).Position,
            out PositionModule.Component.LevelPosition place
        ))
        {
            return;
        }

        // The game closes the cell of a new piece a moment after it was placed.
        Vector3 offset = place.WorldPosition - lane.Middle;
        if (Math.Max(
            Math.Abs(offset.x),
            Math.Abs(offset.z)
        ) < HalfCell)
        {
            return;
        }

        PositionModule.Component.SetPosition(
            actorId,
            place,
            true,
            true
        );
    }

    /// <summary>
    /// Copies the pieces when they have changed.
    /// </summary>
    public void Tick()
    {
        if (_revision == _models.Revision)
        {
            return;
        }

        var lanes = new Dictionary<Cell, BeltLane>();
        foreach (Belt belt in _network.Belts)
        {
            if (_models.TryGetCentre(
                belt.Cell,
                out Vector3 centre
            ) && TownGrid.TryGetPosition(
                belt.Cell,
                out PositionModule.Component.LevelPosition middle
            ))
            {
                lanes[belt.Cell] = new BeltLane
                {
                    Kind = belt.Kind,
                    Facing = belt.Facing,
                    Towards = belt.Facing.Turn((int)belt.Exit),
                    IsMoving = BeltPush.Moves(belt.Kind),
                    Middle = middle.WorldPosition,
                    Centre = centre,
                    Shape = _models.ShapeOf(belt),
                    Lift = _models.LiftAt(belt.Cell),
                };
            }
        }

        _lanes = lanes;
        _revision = _models.Revision;
    }

    /// <summary>
    /// Moves nobody until the next <see cref="Tick"/>.
    /// </summary>
    public void Clear()
    {
        _lanes = new Dictionary<Cell, BeltLane>();
        _revision = -1;
    }

    /// <summary>
    /// Moves a player along with the belt they are on, and a resident off the piece they are on.
    /// </summary>
    /// <param name="actorId">Their actor ID, or that of something else the game moves.</param>
    /// <param name="seconds">The time that passed for them.</param>
    public void Move(
        int actorId,
        float seconds
    )
    {
        BeltLane lane = seconds > 0f ? LaneUnder(actorId) : null;
        if (lane == null)
        {
            return;
        }

        // Some things people do hold them in place, like sitting.
        MoveableModule.Component walker = MoveableModule.Components.Get(actorId);
        if (walker?.Source == null || !walker.ActiveActionMapAllowsMovement)
        {
            return;
        }

        if (!PlayerManager.IsPlayer(actorId))
        {
            StepOff(
                actorId,
                lane
            );
        }
        else if (lane.IsMoving)
        {
            Carry(
                actorId,
                walker,
                lane,
                seconds
            );
        }
    }

    /// <summary>
    /// Shows somebody on top of the piece they are on. The game has just put them on the floor.
    /// </summary>
    /// <param name="visual">Their model.</param>
    public void Raise(ActorVisual visual)
    {
        BeltLane lane = LaneUnder(visual.Id);
        if (lane == null)
        {
            return;
        }

        Vector3 place = visual.transform.position;
        Vector3 offset = place - lane.Centre;
        place.y += StandingHeight.At(
            lane.Shape,
            lane.Lift,
            Vector3.Dot(
                offset,
                TownGrid.StepVector(lane.Facing.Turn(1))
            ),
            Vector3.Dot(
                offset,
                TownGrid.StepVector(lane.Facing)
            )
        );
        visual.transform.position = place;
    }

    /// <summary>
    /// Moves somebody along with a belt. Walls stop them, like when they walk.
    /// </summary>
    /// <param name="actorId">Their actor ID.</param>
    /// <param name="walker">How they move.</param>
    /// <param name="lane">The belt.</param>
    /// <param name="seconds">The time that passed for them.</param>
    private void Carry(
        int actorId,
        MoveableModule.Component walker,
        BeltLane lane,
        float seconds
    )
    {
        PositionModule.Component position = PositionModule.Components.Get(actorId);
        Vector3 offset = position.Position.WorldPosition - lane.Middle;
        bool isWalking = walker.m_moveInput.sqrMagnitude > LeastInput
            || walker.m_moveType is MoveableModule.Component.MoveType.DESTINATION or MoveableModule.Component.MoveType.DESTINATION_ROAD;
        (float x, float y) = BeltPush.Shift(
            lane.Towards,
            (offset.x, offset.z),
            _settings.CellsPerSecond * _settings.Speed(lane.Kind),
            walker.Source.MoveSpeed * walker.MoveSpeedMultiplier,
            isWalking,
            seconds
        );
        walker.ShiftCollide(
            ref position,
            new Vector3(
                x,
                0f,
                y
            ),
            out Vector3 place
        );
        PositionModule.Component.SetPosition(
            actorId,
            new PositionModule.Component.LevelPosition(
                place,
                position.Position.LocalOffsets,
                position.Level
            ),
            true,
            true
        );
    }

    /// <summary>
    /// Returns the piece that somebody is on, or null. Those who sit in a vehicle are on none.
    /// </summary>
    /// <param name="actorId">Their actor ID, or that of something else.</param>
    private BeltLane LaneUnder(int actorId)
    {
        Dictionary<Cell, BeltLane> lanes = _lanes;
        return lanes.Count > 0
            && PositionModule.Component.TryGetGridPosition(
                actorId,
                out Vector2Int position,
                out LevelData.Level level
            )
            && lanes.TryGetValue(
                new Cell(
                    level.LevelIndex,
                    position.x,
                    position.y
                ),
                out BeltLane lane
            )
            && IsPerson(actorId)
            && !Actor.ActorHasParent(actorId)
            ? lane
            : null;
    }
}
