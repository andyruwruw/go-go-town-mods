using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Assets;
using Core.Grids;
using Core.Level;
using UnityEngine;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Finds the levels of a town by their GUID, and the positions of their cells.
/// </summary>
internal sealed class LevelMap
{
    /// <summary>
    /// The GUIDs that were already looked up.
    /// </summary>
    private readonly Dictionary<int, string> _ids = new();

    /// <summary>
    /// Returns the GUID of a level, or null when the game has no such level.
    /// </summary>
    /// <param name="level">The level's number.</param>
    public string IdOf(int level)
    {
        if (!_ids.TryGetValue(
            level,
            out string id
        ))
        {
            id = AssetManager.Instance?.GetLevelSOByLevelIndex(level)?.GUID?.ToString();
            if (id != null)
            {
                _ids[level] = id;
            }
        }

        return id;
    }

    /// <summary>
    /// Finds the middle of a cell, or returns false while its level is not loaded.
    /// </summary>
    /// <param name="levelId">The level's GUID.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="position">The position on the floor.</param>
    public bool TryGetPosition(
        string levelId,
        Vector2Int cell,
        out PositionModule.Component.LevelPosition position
    )
    {
        position = default;
        GridManager grids = GridManager.Instance;
        if (grids == null || !TryFind(
            levelId,
            out int level
        ) || !grids.TryGetLevelGrid(
            new LevelData.Level { LevelIndex = level },
            out GridManager.Grid grid
        ) || grid == null)
        {
            return false;
        }

        Vector3 point = grid.GetWorldPositionForCoordinates(cell);
        point.y = grids.SampleFloorHeight(
            grid.Level,
            point
        );
        position = new PositionModule.Component.LevelPosition(
            point,
            grid.Level
        );
        return true;
    }

    /// <summary>
    /// Finds a level's number by its GUID.
    /// </summary>
    /// <param name="id">The GUID, or null.</param>
    /// <param name="level">The number.</param>
    private bool TryFind(
        string id,
        out int level
    )
    {
        int count = AssetManager.Instance?.m_indexToLevelSO?.Count ?? 0;
        for (level = 0; level <= count; level++)
        {
            if (id != null && IdOf(level) == id)
            {
                return true;
            }
        }

        return false;
    }
}
