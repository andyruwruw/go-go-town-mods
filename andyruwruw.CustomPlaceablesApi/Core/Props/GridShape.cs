using System;
using System.Collections.Generic;

namespace GoGoTownMods.CustomPlaceables.Core.Props;

/// <summary>
/// Lists the cells a prop covers.
/// </summary>
internal static class GridShape
{
    /// <summary>
    /// Returns the cells of a rectangle that starts at (0, 0).
    /// </summary>
    /// <param name="width">The number of cells to the right.</param>
    /// <param name="depth">The number of cells to the front.</param>
    public static List<(int X, int Y)> Rectangle(
        int width,
        int depth
    )
    {
        if (width < 1 || depth < 1)
        {
            throw new ArgumentException($"A footprint of {width} x {depth} cells has no cells.");
        }

        var cells = new List<(int X, int Y)>();
        for (int y = 0; y < depth; y++)
        {
            for (int x = 0; x < width; x++)
            {
                cells.Add((x, y));
            }
        }

        return cells;
    }
}
