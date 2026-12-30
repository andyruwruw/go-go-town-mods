using System;
using Core.TechTree;
using HarmonyLib;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// Connects mods' packages to the game's tech tree.
/// </summary>
internal static class TechPatches
{
    /// <summary>
    /// All patches in the order they are applied. When one fails, no packages are offered.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(TechApplyPatch),
    };
}

/// <summary>
/// Stops the game from applying packages of mods, because it would tell guests who don't have the props about them.
/// <see cref="Tech.TechPackages"/> unlocks the props instead, on each computer.
/// </summary>
[HarmonyPatch(typeof(TechTreeSO.Package), nameof(TechTreeSO.Package.Apply))]
internal static class TechApplyPatch
{
    /// <summary>
    /// Returns false for a mod's package to skip the game's method.
    /// </summary>
    /// <param name="__instance">The package the game is about to apply.</param>
    private static bool Prefix(TechTreeSO.Package __instance)
    {
        return !Plugin.Service.Tech.IsOurs(__instance);
    }
}
