using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.CustomPlaceables.Props;

/// <summary>
/// The plain props of the game. New ones are copies of the simplest, so everything a mod doesn't say has a value that
/// works.
/// </summary>
internal sealed class PlainProps
{
    /// <summary>
    /// The plain props, the simplest first.
    /// </summary>
    private List<PropActorType> _plain;

    /// <summary>
    /// Returns a type's module of one kind, or null.
    /// </summary>
    /// <typeparam name="T">The kind of module.</typeparam>
    /// <param name="type">The type.</param>
    public static T Module<T>(ActorType type)
        where T : ActorModule
    {
        return type.Modules?.Select(module => module?.TryCast<T>()).FirstOrDefault(module => module != null);
    }

    /// <summary>
    /// Returns the cells a prop covers.
    /// </summary>
    /// <param name="prop">The prop.</param>
    private static List<(int X, int Y)> CellsOf(PropActorType prop)
    {
        Il2CppSystem.Collections.Generic.List<Vector2Int> footprint = Module<FootprintModule>(prop).GridFootprint;
        var cells = new List<(int X, int Y)>();
        for (int i = 0; footprint != null && i < footprint.Count; i++)
        {
            cells.Add((footprint[i].x, footprint[i].y));
        }

        return cells;
    }

    /// <summary>
    /// Whether the game puts up a construction site for a prop.
    /// </summary>
    /// <param name="prop">The prop.</param>
    private static bool IsBuilt(PropActorType prop)
    {
        return prop.m_constructionCost?.Length > 0 && prop.m_constructionZones?.Length > 0 && Module<FootprintModule>(prop) != null;
    }

    /// <summary>
    /// Whether a prop is in the build menu and does nothing special.
    /// </summary>
    /// <param name="prop">The prop.</param>
    private static bool IsPlain(PropActorType prop)
    {
        return prop.TryCast<BuildingShellActorType>() == null
            && prop.TryCast<BuildingFitoutActorType>() == null
            && prop.TryCast<ZonedPropActorType>() == null
            && prop.TryCast<StoredPlayerActorType>() == null
            && !prop.StartDisabled
            && !prop.m_isHiddenContent
            && prop.m_appearsInInventory
            && !prop.m_canOnlyPlaceInStartingLevel
            && !(prop.SubActors?.Length > 0)
            && Module<FootprintModule>(prop) != null
            && Module<VisualModule>(prop) != null
            && Module<IconModule>(prop) != null;
    }

    /// <summary>
    /// All props of the game.
    /// </summary>
    public IReadOnlyList<PropActorType> All { get; private set; }

    /// <summary>
    /// The simplest prop.
    /// </summary>
    public PropActorType Simplest => _plain.FirstOrDefault() ?? throw new InvalidOperationException("The game has no simple prop to copy.");

    /// <summary>
    /// Returns a prop that is built from materials, if possible one with the same cells, because a construction site is
    /// laid out for them. It can be any kind of prop, because only its construction site is used.
    /// </summary>
    /// <param name="prop">The prop to find one for.</param>
    public PropActorType FindBuilt(PropActorType prop)
    {
        var wanted = new HashSet<(int X, int Y)>(CellsOf(prop));
        return All.Where(IsBuilt).OrderBy(other => !wanted.SetEquals(CellsOf(other))).ThenBy(other => Math.Abs(CellsOf(other).Count - wanted.Count)).ThenBy(
            other => other.name,
            StringComparer.Ordinal
        ).FirstOrDefault() ?? throw new InvalidOperationException("The game has no prop that is built from materials, to copy the construction site from.");
    }

    /// <summary>
    /// Looks through the game's props, before the first one of a mod is made.
    /// </summary>
    public void Read()
    {
        All = Resources.FindObjectsOfTypeAll(Il2CppType.Of<PropActorType>()).Select(asset => asset.Cast<PropActorType>()).ToList();
        _plain = All.Where(IsPlain).OrderBy(prop => prop.Modules.Length).ThenBy(
            prop => prop.name,
            StringComparer.Ordinal
        ).ToList();
    }
}
