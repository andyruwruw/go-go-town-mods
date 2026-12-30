using System;
using System.Collections.Generic;
using System.Linq;

namespace GoGoTownMods.SaveData.Core.Props;

/// <summary>
/// Remembers for one guest which props of mods they have, and which actors are held back from them because of that.
/// </summary>
internal sealed class GuestActors
{
    /// <summary>
    /// The keys of the types the guest has.
    /// </summary>
    private readonly HashSet<string> _known = new(StringComparer.Ordinal);

    /// <summary>
    /// The actors that are held back, by ID.
    /// </summary>
    private readonly Dictionary<int, WithheldActor> _withheld = new();

    /// <summary>
    /// The number of actors held back so far.
    /// </summary>
    private int _count;

    /// <summary>
    /// The IDs of the actors that are held back.
    /// </summary>
    public IReadOnlyCollection<int> Withheld => _withheld.Keys;

    /// <summary>
    /// Whether an actor is held back.
    /// </summary>
    /// <param name="actor">The actor's ID.</param>
    public bool IsWithheld(int actor)
    {
        return _withheld.ContainsKey(actor);
    }

    /// <summary>
    /// Holds an actor back, or returns false when the guest has its type.
    /// </summary>
    /// <param name="actor">The actor the game wants to send.</param>
    public bool TryWithhold(WithheldActor actor)
    {
        if (_known.Contains(actor.Type))
        {
            return false;
        }

        actor.Order = _count++;
        _withheld[actor.Id] = actor;
        return true;
    }

    /// <summary>
    /// Holds a component back with its actor, or returns false when the actor is not held back.
    /// </summary>
    /// <param name="actor">The actor's ID.</param>
    /// <param name="component">The component's number.</param>
    public bool TryWithholdComponent(
        int actor,
        int component
    )
    {
        if (!_withheld.TryGetValue(
            actor,
            out WithheldActor withheld
        ))
        {
            return false;
        }

        withheld.Components.Add(component);
        return true;
    }

    /// <summary>
    /// Forgets a component the actor no longer has, or returns false when the actor is not held back.
    /// </summary>
    /// <param name="actor">The actor's ID.</param>
    /// <param name="component">The component's number.</param>
    public bool TryForgetComponent(
        int actor,
        int component
    )
    {
        if (!_withheld.TryGetValue(
            actor,
            out WithheldActor withheld
        ))
        {
            return false;
        }

        withheld.Components.Remove(component);
        return true;
    }

    /// <summary>
    /// Forgets an actor that is gone.
    /// </summary>
    /// <param name="actor">The actor's ID.</param>
    public void Forget(int actor)
    {
        _withheld.Remove(actor);
    }

    /// <summary>
    /// Learns which types the guest has, and returns the actors to send them now, in the game's order.
    /// </summary>
    /// <param name="types">The keys of the types.</param>
    public List<WithheldActor> Release(IEnumerable<string> types)
    {
        _known.UnionWith(types);
        return Release();
    }

    /// <summary>
    /// Checks again where the held back parts are, and returns those to send now because they were moved to something
    /// the guest knows, in the game's order.
    /// </summary>
    /// <param name="exists">Tells whether an actor is still there.</param>
    /// <param name="ownerOf">Returns the key of the mod's type an actor belongs to, or null.</param>
    public List<WithheldActor> ReleaseMoved(
        Func<int, bool> exists,
        Func<int, string> ownerOf
    )
    {
        foreach (WithheldActor part in _withheld.Values.Where(actor => actor.IsPart && exists(actor.Id)))
        {
            part.Type = ownerOf(part.Id);
        }

        return Release();
    }

    /// <summary>
    /// Stops holding back everything the guest can know, and returns it in the game's order.
    /// </summary>
    private List<WithheldActor> Release()
    {
        List<WithheldActor> released = _withheld.Values
            .Where(actor => actor.Type == null || _known.Contains(actor.Type))
            .OrderBy(actor => actor.Order)
            .ToList();
        released.ForEach(actor => _withheld.Remove(actor.Id));
        return released;
    }
}
