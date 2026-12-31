using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Reads the game's grid.
///
/// Never call <c>Grid2D.TryGetCellAtIndex</c> and similar methods, because receiving a <c>GridCell</c> crashes the
/// game.
/// </summary>
public static class TownGrid
{
    /// <summary>
    /// The middle of a cell, seen from its corner, which is what the game calls a cell's position.
    /// </summary>
    private static readonly Vector3 MiddleOfCell = new(
        0.5f,
        0f,
        0.5f
    );

    /// <summary>
    /// The steps to the next cell in Unity's world, once something has asked for them.
    /// </summary>
    private static Dictionary<Direction, Vector3> _steps;

    /// <summary>
    /// Returns true when people can walk on a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    public static bool IsWalkable(Cell cell)
    {
        if (!TryGetGrid(
            cell.Level,
            out GridManager.Grid grid
        )
            || !grid.GetIndexForCoordinates(
                new Vector2Int(
                    cell.X,
                    cell.Y
                ),
                out int index
            ))
        {
            return false;
        }

        PathNode node = grid.PathGrid?.GetNode(index);
        return node != null && node.IsPathableType(
            PathFilter.WALKABLE,
            false
        );
    }

    /// <summary>
    /// Finds the position for an item in the middle of a cell, or returns false while the level is not loaded.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <param name="position">The position on the floor.</param>
    public static bool TryGetPosition(
        Cell cell,
        out PositionModule.Component.LevelPosition position
    )
    {
        position = default;
        if (!TryGetGrid(
            cell.Level,
            out GridManager.Grid grid
        ))
        {
            return false;
        }

        position = new PositionModule.Component.LevelPosition(
            FloorPoint(
                grid,
                cell
            ),
            grid.Level
        );
        return true;
    }

    /// <summary>
    /// Finds the middle of a cell on the floor in Unity's world, or returns false while the level is not loaded.
    /// </summary>
    /// <param name="cell">The cell.</param>
    /// <param name="centre">The middle of the cell.</param>
    public static bool TryGetCentre(
        Cell cell,
        out Vector3 centre
    )
    {
        centre = default;
        if (!TryGetGrid(
            cell.Level,
            out GridManager.Grid grid
        ))
        {
            return false;
        }

        centre = grid.GridToUnityWorldSpace(FloorPoint(
            grid,
            cell
        ));
        return true;
    }

    /// <summary>
    /// Finds the cell and direction of an actor that covers one cell, or returns false when it stands on no cell.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="cell">The cell it stands in.</param>
    /// <param name="facing">The direction it points.</param>
    public static bool TryFindActor(
        int actorId,
        out Cell cell,
        out Direction facing
    )
    {
        cell = default;
        facing = default;
        if (!PositionModule.Component.TryGetGridPosition(
            actorId,
            out Vector2Int position,
            out LevelData.Level level
        ))
        {
            return false;
        }

        cell = new Cell(
            level.LevelIndex,
            position.x,
            position.y
        );
        Vector3 forward = FootprintModule.GetFootprintRotation(actorId) * Vector3.forward;
        facing = Enum.GetValues<Direction>().OrderByDescending(direction => Vector3.Dot(
            StepVector(direction),
            forward
        )).First();
        return true;
    }

    /// <summary>
    /// Returns the step from one cell to the next in Unity's world.
    /// </summary>
    /// <param name="direction">The direction of the step.</param>
    public static Vector3 StepVector(Direction direction)
    {
        _steps ??= Enum.GetValues<Direction>().ToDictionary(
            step => step,
            step => GridHelper.Grid2DToWorld(new Vector2Int(
                step.StepX(),
                step.StepY()
            )) - GridHelper.Grid2DToWorld(Vector2Int.zero)
        );
        return _steps[direction];
    }

    /// <summary>
    /// Returns the step from a cell to one next to it in Unity's world.
    /// </summary>
    /// <param name="from">The cell to start from.</param>
    /// <param name="to">The cell next to it.</param>
    public static Vector3 StepBetween(
        Cell from,
        Cell to
    )
    {
        return GridHelper.Grid2DToWorld(new Vector2Int(
            to.X - from.X,
            to.Y - from.Y
        ));
    }

    /// <summary>
    /// Finds a point between the middles of two cells, or returns false while the level is not loaded. It is in the
    /// grid's own coordinates, which the game's effects use.
    /// </summary>
    /// <param name="from">The cell to start from.</param>
    /// <param name="to">The cell next to it.</param>
    /// <param name="way">How far to go, from 0 to 1.</param>
    /// <param name="point">The point on the floor.</param>
    public static bool TryGetPointBetween(
        Cell from,
        Cell to,
        float way,
        out Vector3 point
    )
    {
        point = default;
        if (!TryGetGrid(
            from.Level,
            out GridManager.Grid grid
        ))
        {
            return false;
        }

        // Always the height of the first cell. The next one can be a building, with the height of its roof.
        point = FloorPoint(
            grid,
            from
        ) + (new Vector3(
            to.X - from.X,
            0f,
            to.Y - from.Y
        ) * way);
        return true;
    }

    /// <summary>
    /// Returns the IDs of the actors in a cell.
    /// </summary>
    /// <param name="cell">The cell.</param>
    public static List<int> ActorsAt(Cell cell)
    {
        var result = new List<int>();
        var coordinates = new Vector2Int(
            cell.X,
            cell.Y
        );
        if (!TryGetGrid(
            cell.Level,
            out GridManager.Grid grid
        ) || !grid.GetIndexForCoordinates(
            coordinates,
            out int _
        ))
        {
            return result;
        }

        Il2CppSystem.Collections.Generic.HashSet<int> actors =
            GridManager.Instance.GetActorsAtPos(
                grid.GetWorldPositionForCoordinates(coordinates),
                grid
            );
        if (actors == null)
        {
            return result;
        }

        foreach (int actorId in actors)
        {
            result.Add(actorId);
        }

        return result;
    }

    /// <summary>
    /// Sets the sides of its cell on which an actor stops people. The game keeps this list as it is when the actor
    /// turns, so the sides are directions in the world. Returns false while the actor is not there.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    /// <param name="level">The game's number for the level it is on.</param>
    /// <param name="sides">The sides.</param>
    public static bool SetWalls(
        int actorId,
        int level,
        FootprintModule.FootprintColliderFlag sides
    )
    {
        if (!FootprintModule.Components.Has(actorId) || !TryGetGrid(
            level,
            out GridManager.Grid grid
        ))
        {
            return false;
        }

        FootprintModule.Component footprint = FootprintModule.Components.Get(actorId);
        if (sides == FootprintModule.FootprintColliderFlag.NONE && !footprint.HasCustomColliders)
        {
            return true;
        }

        var walls = new Il2CppSystem.Collections.Generic.List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>>();
        if (sides != FootprintModule.FootprintColliderFlag.NONE)
        {
            walls.Add(new FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>
            {
                Coordinate = Vector2Int.zero,
                Data = sides,
            });
        }

        // The component is a copy, so it has to be written back. The other two calls update where people can walk.
        footprint.SetCustomColliders(walls);
        footprint.Commit(false);
        GridManager.Instance.RefreshColliderDefinitions(actorId);
        GridManager.Instance.DirtyActorCells(
            grid,
            actorId
        );
        return true;
    }

    /// <summary>
    /// Finds the game's grid for a level, or returns false while the level is not loaded.
    /// </summary>
    /// <param name="level">The game's number for the level in this session.</param>
    /// <param name="grid">The grid.</param>
    private static bool TryGetGrid(
        int level,
        out GridManager.Grid grid
    )
    {
        grid = null;
        GridManager grids = GridManager.Instance;
        return grids != null
            && grids.TryGetLevelGrid(
                new LevelData.Level { LevelIndex = level },
                out grid
            )
            && grid != null;
    }

    /// <summary>
    /// Returns the middle of a cell on the floor, in the grid's own coordinates.
    /// </summary>
    /// <param name="grid">The grid of the cell's level.</param>
    /// <param name="cell">The cell.</param>
    private static Vector3 FloorPoint(
        GridManager.Grid grid,
        Cell cell
    )
    {
        Vector3 point = grid.GetWorldPositionForCoordinates(new Vector2Int(
            cell.X,
            cell.Y
        )) + MiddleOfCell;
        point.y = GridManager.Instance.SampleFloorHeight(
            grid.Level,
            point
        );
        return point;
    }
}
