using System;
using Core.GameData;
using Core.Networking;
using Core.Serialization;
using GoGoTownMods.SaveData.Props;
using HarmonyLib;

namespace GoGoTownMods.SaveData.Patches;

/// <summary>
/// Asks <see cref="Props.GuestFilter"/> before the host's game tells a guest about an actor.
/// </summary>
internal static class GuestPatches
{
    /// <summary>
    /// Every patch here. Without one of them, a guest without the mods could get objects their game doesn't know.
    /// </summary>
    public static readonly Type[] All =
    {
        typeof(GuestActorPatch),
        typeof(GuestNewComponentPatch),
        typeof(GuestAddedComponentPatch),
        typeof(GuestUpdatedComponentPatch),
        typeof(GuestRemovedComponentPatch),
        typeof(GuestDestroyedPatch),
        typeof(GuestMenuPatch),
        typeof(GuestStatsPatch),
    };
}

/// <summary>
/// The game is about to tell a guest about an actor.
/// </summary>
[HarmonyPatch(typeof(NetworkComponents), nameof(NetworkComponents.AddActor))]
internal static class GuestActorPatch
{
    /// <summary>
    /// Holds back actors of types the guest doesn't have.
    /// </summary>
    /// <param name="__instance">The game's sender for one guest.</param>
    /// <param name="a_actorId">The actor's ID.</param>
    /// <param name="a_isLocalPlayer">Whether it is the guest's own player.</param>
    /// <param name="a_isInterp">Whether its movement is smoothed.</param>
    private static bool Prefix(
        NetworkComponents __instance,
        int a_actorId,
        bool a_isLocalPlayer,
        bool a_isInterp
    )
    {
        return Plugin.Props?.Guests.MaySend(
            __instance,
            a_actorId,
            a_isLocalPlayer,
            a_isInterp
        ) != false;
    }
}

/// <summary>
/// The game is about to tell a guest about a component of a new actor.
/// </summary>
[HarmonyPatch(typeof(NetworkComponents), nameof(NetworkComponents.AddNewComponent))]
internal static class GuestNewComponentPatch
{
    /// <summary>
    /// Holds it back with its actor.
    /// </summary>
    /// <param name="__instance">The game's sender for one guest.</param>
    /// <param name="a_actorId">The actor's ID.</param>
    /// <param name="a_compId">The component's number.</param>
    private static bool Prefix(
        NetworkComponents __instance,
        int a_actorId,
        SerializedComponentId a_compId
    )
    {
        return Plugin.Props?.Guests.MaySendComponent(
            __instance,
            a_actorId,
            a_compId
        ) != false;
    }
}

/// <summary>
/// The game is about to tell a guest that an actor they know got another component.
/// </summary>
[HarmonyPatch(typeof(NetworkComponents), nameof(NetworkComponents.AddComponent))]
internal static class GuestAddedComponentPatch
{
    /// <summary>
    /// Holds it back with its actor.
    /// </summary>
    /// <param name="__instance">The game's sender for one guest.</param>
    /// <param name="a_actorId">The actor's ID.</param>
    /// <param name="a_compId">The component's number.</param>
    private static bool Prefix(
        NetworkComponents __instance,
        int a_actorId,
        SerializedComponentId a_compId
    )
    {
        return Plugin.Props?.Guests.MaySendComponent(
            __instance,
            a_actorId,
            a_compId
        ) != false;
    }
}

/// <summary>
/// The game is about to tell a guest that a component changed.
/// </summary>
[HarmonyPatch(typeof(NetworkComponents), nameof(NetworkComponents.AddUpdatedComponent))]
internal static class GuestUpdatedComponentPatch
{
    /// <summary>
    /// Drops the change when the actor is held back, because the guest gets its latest state later.
    /// </summary>
    /// <param name="__instance">The game's sender for one guest.</param>
    /// <param name="a_actorId">The actor's ID.</param>
    private static bool Prefix(
        NetworkComponents __instance,
        int a_actorId
    )
    {
        return Plugin.Props?.Guests.MaySendChange(
            __instance,
            a_actorId
        ) != false;
    }
}

/// <summary>
/// The game is about to tell a guest that a component is gone.
/// </summary>
[HarmonyPatch(typeof(NetworkComponents), nameof(NetworkComponents.AddRemovedComponent))]
internal static class GuestRemovedComponentPatch
{
    /// <summary>
    /// Forgets the component when the actor is held back.
    /// </summary>
    /// <param name="__instance">The game's sender for one guest.</param>
    /// <param name="a_actorId">The actor's ID.</param>
    /// <param name="a_componentId">The component's number.</param>
    private static bool Prefix(
        NetworkComponents __instance,
        int a_actorId,
        SerializedComponentId a_componentId
    )
    {
        return Plugin.Props?.Guests.MaySendRemoval(
            __instance,
            a_actorId,
            a_componentId
        ) != false;
    }
}

/// <summary>
/// The game is about to tell a guest which actors are gone.
/// </summary>
[HarmonyPatch(typeof(ServerManager), nameof(ServerManager.SendDestroyedActors))]
internal static class GuestDestroyedPatch
{
    /// <summary>
    /// Leaves out the ones the guest never heard of.
    /// </summary>
    /// <param name="a_connectionInfo">The guest's connection.</param>
    private static void Prefix(ServerManager.ConnectionInfo a_connectionInfo)
    {
        Plugin.Props?.Guests.DropDestroyed(a_connectionInfo);
    }
}

/// <summary>
/// The game writes everything about the town that isn't an actor, for a save or for a guest who joins.
/// </summary>
[HarmonyPatch(typeof(GameDataManager), nameof(GameDataManager.Serialize))]
internal static class GuestMenuPatch
{
    /// <summary>
    /// Takes props of mods out of the build menu's list, because the guest may not have them. For a save,
    /// <see cref="ActorKeeper"/> does the same.
    /// </summary>
    /// <param name="a_serializer">What the game writes to.</param>
    /// <param name="__state">Puts them back.</param>
    private static void Prefix(
        Serializer a_serializer,
        out Action __state
    )
    {
        __state = Plugin.Props != null && a_serializer?.TryCast<SerializerNetworkWrite>() != null
            ? PropInventory.TakeOut(Plugin.Props.Modded.All)
            : null;
    }

    /// <summary>
    /// Puts them back, also when writing failed.
    /// </summary>
    /// <param name="__state">Puts them back.</param>
    private static void Finalizer(Action __state)
    {
        __state?.Invoke();
    }
}

/// <summary>
/// The game writes its counts for achievements, for a save or for a guest who joins.
/// </summary>
[HarmonyPatch(typeof(AchievementStats), nameof(AchievementStats.Serialize))]
internal static class GuestStatsPatch
{
    /// <summary>
    /// Takes counts of props of mods out, because the guest may not have them. For a save, <see cref="ActorKeeper"/>
    /// does the same.
    /// </summary>
    /// <param name="a_serializer">What the game writes to.</param>
    /// <param name="__state">Puts them back.</param>
    private static void Prefix(
        Serializer a_serializer,
        out Action __state
    )
    {
        __state = Plugin.Props != null && a_serializer?.TryCast<SerializerNetworkWrite>() != null
            ? PropStats.TakeOut(Plugin.Props.Modded.All)
            : null;
    }

    /// <summary>
    /// Puts them back, also when writing failed.
    /// </summary>
    /// <param name="__state">Puts them back.</param>
    private static void Finalizer(Action __state)
    {
        __state?.Invoke();
    }
}
