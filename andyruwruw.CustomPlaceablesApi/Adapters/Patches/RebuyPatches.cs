using System;
using Core.Commands;
using Core.TechTree;
using HarmonyLib;

namespace GoGoTownMods.CustomPlaceables.Patches;

/// <summary>
/// Lets players buy more of mods' props with EGO, without the game knowing about it.
/// </summary>
internal static class RebuyPatches
{
    /// <summary>
    /// All patches in the order they are applied. When one fails, nothing is sold again and there is no limit.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(RebuyRunPatch),
        typeof(RebuyCostPatch),
        typeof(RebuyIncreasePatch),
        typeof(RebuyMaxCostPatch),
    };
}

/// <summary>
/// Buys mods' props through <see cref="PlaceablesService"/>. The game would save their IDs and send them to guests.
/// </summary>
[HarmonyPatch(typeof(CMD_TechMode_Rebuy), nameof(CMD_TechMode_Rebuy.Run))]
internal static class RebuyRunPatch
{
    /// <summary>
    /// Returns false for a mod's prop to skip the game's method.
    /// </summary>
    /// <param name="a_playerId">The actor ID of the player who buys it.</param>
    /// <param name="a_data">The offer the player chose.</param>
    private static bool Prefix(
        int a_playerId,
        TechTreeRebuySO.Entry a_data
    )
    {
        return !Plugin.Service.TryRebuy(
            a_playerId,
            a_data
        );
    }
}

/// <summary>
/// Shows the current price for mods' props.
/// </summary>
[HarmonyPatch(typeof(TechTreeRebuySO.Entry), nameof(TechTreeRebuySO.Entry.Cost), MethodType.Getter)]
internal static class RebuyCostPatch
{
    /// <summary>
    /// Returns false for a mod's prop to skip the game's method.
    /// </summary>
    /// <param name="__instance">The offer.</param>
    /// <param name="__result">The price in EGO.</param>
    private static bool Prefix(
        TechTreeRebuySO.Entry __instance,
        ref int __result
    )
    {
        if (!Plugin.Service.Rebuys.TryGetPrice(
            __instance,
            out int price
        ))
        {
            return true;
        }

        __result = price;
        return false;
    }
}

/// <summary>
/// Keeps the game from adding to the price of mods' props, because <see cref="RebuyCostPatch"/> did that already.
/// </summary>
[HarmonyPatch(typeof(TechTreeRebuySO.Entry), nameof(TechTreeRebuySO.Entry.IncreasedCostPerPurchase), MethodType.Getter)]
internal static class RebuyIncreasePatch
{
    /// <summary>
    /// Returns false for a mod's prop to skip the game's method.
    /// </summary>
    /// <param name="__instance">The offer.</param>
    /// <param name="__result">The EGO each purchase adds to the price.</param>
    private static bool Prefix(
        TechTreeRebuySO.Entry __instance,
        ref int __result
    )
    {
        if (!Plugin.Service.Rebuys.IsOurs(__instance))
        {
            return true;
        }

        __result = 0;
        return false;
    }
}

/// <summary>
/// Keeps the game from capping the price of mods' props at that of another prop.
/// </summary>
[HarmonyPatch(typeof(TechTreeRebuySO.Entry), nameof(TechTreeRebuySO.Entry.MaxCost), MethodType.Getter)]
internal static class RebuyMaxCostPatch
{
    /// <summary>
    /// Returns false for a mod's prop to skip the game's method.
    /// </summary>
    /// <param name="__instance">The offer.</param>
    /// <param name="__result">The highest price in EGO.</param>
    private static bool Prefix(
        TechTreeRebuySO.Entry __instance,
        ref int __result
    )
    {
        if (!Plugin.Service.Rebuys.TryGetPrice(
            __instance,
            out int price
        ))
        {
            return true;
        }

        __result = price;
        return false;
    }
}
