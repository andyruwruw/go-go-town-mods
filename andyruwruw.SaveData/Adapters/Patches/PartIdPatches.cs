using System;
using Core.Actors;
using HarmonyLib;

namespace GoGoTownMods.SaveData.Patches;

/// <summary>
/// Gives the parts of an object SaveData is creating again the IDs they had before.
/// </summary>
internal static class PartIdPatches
{
    /// <summary>
    /// Every patch here. The game makes parts through both methods, and neither calls the other or CreateActor.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(PartPatch),
        typeof(ChildPartPatch),
    };

    /// <summary>
    /// Returns the ID a new actor gets: the one the game asks for, else the one it had before, else -1 for a new one.
    /// </summary>
    /// <param name="type">The type of the new actor.</param>
    /// <param name="specificId">The ID the game asks for, or -1.</param>
    public static int IdFor(
        ActorType type,
        int specificId
    )
    {
        return specificId < 0 && Plugin.Props != null ? Plugin.Props.Actors.OldIdOf(type) : specificId;
    }
}

/// <summary>
/// The game is about to create an actor at a place in the town, perhaps as a part.
/// </summary>
[HarmonyPatch(typeof(ActorManager), nameof(ActorManager.CreateActorWithPosition))]
internal static class PartPatch
{
    /// <summary>
    /// Gives a part the ID it had before.
    /// </summary>
    /// <param name="a_type">The type of the new actor.</param>
    /// <param name="a_specificId">The ID it gets, or -1 for a new one.</param>
    private static void Prefix(
        ActorType a_type,
        ref int a_specificId
    )
    {
        a_specificId = PartIdPatches.IdFor(
            a_type,
            a_specificId
        );
    }
}

/// <summary>
/// The game is about to create an actor at a place on its parent, perhaps as a part.
/// </summary>
[HarmonyPatch(typeof(ActorManager), nameof(ActorManager.CreateChildActorWithPosition))]
internal static class ChildPartPatch
{
    /// <summary>
    /// Gives a part the ID it had before.
    /// </summary>
    /// <param name="a_type">The type of the new actor.</param>
    /// <param name="a_specificId">The ID it gets, or -1 for a new one.</param>
    private static void Prefix(
        ActorType a_type,
        ref int a_specificId
    )
    {
        a_specificId = PartIdPatches.IdFor(
            a_type,
            a_specificId
        );
    }
}
