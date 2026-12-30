using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Types;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Tells the actors an object consists of from those that are only visiting it, such as someone sitting on it.
/// </summary>
internal static class ActorParts
{
    /// <summary>
    /// Whether an actor has a life of its own, wherever it is at the moment.
    /// </summary>
    /// <param name="actor">Any actor.</param>
    public static bool IsVisitor(Actor actor)
    {
        ActorType type = actor.ActorType;
        return type?.TryCast<AgentActorType>() != null
            || type?.TryCast<PlayerActorType>() != null
            || type?.TryCast<VehicleActorType>() != null;
    }

    /// <summary>
    /// Whether an actor is an item, which players and workers put into or onto an object.
    /// </summary>
    /// <param name="actor">The actor.</param>
    public static bool IsItem(Actor actor)
    {
        return actor.ActorType?.TryCast<ItemActorType>() != null;
    }

    /// <summary>
    /// Whether an actor is decor, which players dock on an object.
    /// </summary>
    /// <param name="actor">The actor.</param>
    public static bool IsDecor(Actor actor)
    {
        return actor.ActorType?.TryCast<DockableActorType>() != null;
    }

    /// <summary>
    /// Finds the actors the game attached to another one.
    /// </summary>
    /// <param name="actor">The actor.</param>
    /// <param name="visitors">True for its visitors, false for its parts.</param>
    public static List<Actor> Of(
        Actor actor,
        bool visitors
    )
    {
        var found = new List<Actor>();
        Il2CppSystem.Collections.Generic.List<int> ids = actor.Children;
        for (int i = 0; i < ids.Count; i++)
        {
            if (ActorManager.Instance.TryGetActor(
                ids[i],
                out Actor child
            ) && child != null && IsVisitor(child) == visitors)
            {
                found.Add(child);
            }
        }

        return found;
    }
}
