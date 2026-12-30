using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Core.Actors;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Utils;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace GoGoTownMods.SaveData.Props;

/// <summary>
/// Adds the props of mods to the lists in which the game keeps its own, so everything in the game can use them.
/// </summary>
internal sealed class ModdedProps
{
    /// <summary>
    /// Gets a line for each prop that can't be added.
    /// </summary>
    private readonly ISaveDataLog _log;

    /// <summary>
    /// Every prop mods registered, by key, in the same order on every computer.
    /// </summary>
    private readonly SortedDictionary<string, ModdedProp> _props = new(StringComparer.Ordinal);

    /// <summary>
    /// The same props by the address of their type in the game.
    /// </summary>
    private readonly Dictionary<IntPtr, ModdedProp> _byPointer = new();

    /// <summary>
    /// Starts without props.
    /// </summary>
    /// <param name="log">Gets a line for each type that can't be added.</param>
    public ModdedProps(ISaveDataLog log)
    {
        _log = log;
    }

    /// <summary>
    /// Returns the type that is being built at a construction site, or null for any other actor.
    /// </summary>
    /// <param name="actor">Any actor.</param>
    public static PropActorType TargetOf(Actor actor)
    {
        return actor.ActorType?.TryCast<ConstructionActorType>() == null ? null : ConstructionActorType.Components.Get(actor.Id)?.Target;
    }

    /// <summary>
    /// Makes the GUID of a type, the same on every computer.
    /// </summary>
    /// <param name="key">The type's key.</param>
    private static UID IdFor(string key)
    {
        return UID.Create(Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant());
    }

    /// <summary>
    /// Whether the game already has a type.
    /// </summary>
    /// <param name="props">The game's list of props.</param>
    /// <param name="type">The type.</param>
    private static bool Contains(
        Il2CppSystem.Collections.Generic.List<ScriptableObjectWithGUID> props,
        PropActorType type
    )
    {
        for (int i = 0; i < props.Count; i++)
        {
            if (props[i]?.Pointer == type.Pointer)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gives a type its number for messages between players.
    /// </summary>
    /// <param name="assets">The game's lists.</param>
    /// <param name="modded">The type.</param>
    /// <param name="number">A number nothing else has.</param>
    private static void SetNumber(
        AssetManager assets,
        ModdedProp modded,
        int number
    )
    {
        modded.Number = number;
        assets.m_indexToSO[number] = modded.Type;
        assets.m_soToIndex[modded.Type] = number;
    }

    /// <summary>
    /// Whether the game has loaded its assets and got the props.
    /// </summary>
    public bool IsListed { get; private set; }

    /// <summary>
    /// The props the game has by now.
    /// </summary>
    public IReadOnlyCollection<ModdedProp> All => _byPointer.Values;

    /// <summary>
    /// The numbers that stand for the props in messages to guests, by key.
    /// </summary>
    public Dictionary<string, int> Numbers => All.Where(modded => modded.CanBePlaced).ToDictionary(
        modded => modded.Key,
        modded => modded.Number
    );

    /// <summary>
    /// Registers a prop, to be added once the game has loaded its assets.
    /// </summary>
    /// <param name="modded">The type.</param>
    public void Add(ModdedProp modded)
    {
        if (IsListed)
        {
            throw new InvalidOperationException($"{modded.Key}: register it in your plugin's Load, before the game lists its props.");
        }

        if (!_props.TryAdd(
            modded.Key,
            modded
        ))
        {
            throw new ArgumentException($"{modded.Key} is already registered.");
        }
    }

    /// <summary>
    /// Finds what a type of the game was made for, or returns null when it is one of the game's own.
    /// </summary>
    /// <param name="type">Any type of the game, or null.</param>
    public ModdedProp Of(ActorType type)
    {
        return type != null && _byPointer.TryGetValue(
            type.Pointer,
            out ModdedProp modded
        ) ? modded : null;
    }

    /// <summary>
    /// Finds the mod's type an actor belongs to: its own, the one being built there, or the one it is a part of.
    /// </summary>
    /// <param name="actorId">Any actor's ID.</param>
    public ModdedProp OwnerOf(int actorId)
    {
        ActorManager actors = ActorManager.Instance;
        while (actors.TryGetActor(
            actorId,
            out Actor actor
        ) && actor != null)
        {
            ModdedProp modded = MadeFor(actor);
            if (modded != null || ActorParts.IsVisitor(actor))
            {
                return modded;
            }

            actorId = actor.ParentId;
        }

        return null;
    }

    /// <summary>
    /// Finds the mod's type an actor is or is being built as, or returns null when it is neither.
    /// </summary>
    /// <param name="actor">Any actor.</param>
    public ModdedProp MadeFor(Actor actor)
    {
        return Of(actor.ActorType) ?? Of(TargetOf(actor));
    }

    /// <summary>
    /// Finds a type by its key, or returns null when no mod has it any more.
    /// </summary>
    /// <param name="key">The mod's GUID, a slash, and the type's ID.</param>
    public ModdedProp Find(string key)
    {
        return _props.TryGetValue(
            key,
            out ModdedProp modded
        ) && modded.Type != null ? modded : null;
    }

    /// <summary>
    /// Adds the registered props as soon as the game has loaded its own.
    /// </summary>
    public void Tick()
    {
        AssetManager assets = IsListed ? null : AssetManager.Instance;
        if (assets == null || !assets.IsDone || assets.m_soToIndex == null || assets.m_soToIndex.Count == 0)
        {
            return;
        }

        IsListed = true;
        foreach (ModdedProp modded in _props.Values)
        {
            try
            {
                List(
                    assets,
                    modded
                );
            }
            catch (Exception ex)
            {
                modded.Type = null;
                _log.Error($"{modded.Key} could not be added to the game: {ex}");
            }
        }

        UseOwnNumbers();
    }

    /// <summary>
    /// Numbers the props behind the game's own, whose numbers players without the mods use too.
    /// </summary>
    public void UseOwnNumbers()
    {
        TakeNumbersAway();
        AssetManager assets = AssetManager.Instance;
        int number = assets.m_indexToSO.Count;
        foreach (ModdedProp modded in _props.Values.Where(modded => modded.Type != null))
        {
            while (assets.m_indexToSO.ContainsKey(number))
            {
                number++;
            }

            SetNumber(
                assets,
                modded,
                number
            );
        }
    }

    /// <summary>
    /// Takes over the host's numbers, and returns the keys of the props that both have. The others can't be used.
    /// </summary>
    /// <param name="numbers">The host's numbers by key.</param>
    public List<string> UseNumbers(IReadOnlyDictionary<string, int> numbers)
    {
        TakeNumbersAway();
        AssetManager assets = AssetManager.Instance;
        var both = new List<string>();
        foreach (ModdedProp modded in All)
        {
            if (numbers.TryGetValue(
                modded.Key,
                out int number
            ) && number >= 0 && !assets.m_indexToSO.ContainsKey(number))
            {
                SetNumber(
                    assets,
                    modded,
                    number
                );
                both.Add(modded.Key);
            }
        }

        return both;
    }

    /// <summary>
    /// Takes the numbers of all props away.
    /// </summary>
    private void TakeNumbersAway()
    {
        AssetManager assets = AssetManager.Instance;
        foreach (ModdedProp modded in All.Where(modded => modded.Number >= 0))
        {
            assets.m_indexToSO.Remove(modded.Number);
            assets.m_soToIndex.Remove(modded.Type);
            modded.Number = -1;
        }
    }

    /// <summary>
    /// Makes a type and adds it to the game's lists.
    /// </summary>
    /// <param name="assets">The game's lists.</param>
    /// <param name="modded">The type.</param>
    private void List(
        AssetManager assets,
        ModdedProp modded
    )
    {
        PropActorType type = modded.Create() ?? throw new InvalidOperationException("its function returned nothing");
        Il2CppSystem.Collections.Generic.List<ScriptableObjectWithGUID> props = assets.m_scriptableObjects[Il2CppType.Of<PropActorType>()];
        if (Contains(
            props,
            type
        ))
        {
            // Going on would rename a prop of the game, and with it everything of that kind in the player's towns.
            throw new InvalidOperationException("its function returned one of the game's own props instead of a copy");
        }

        type.name = modded.Key;
        type.GUID = IdFor(modded.Key);
        type.m_hashCached = false;
        type.UpdateName();

        // Loading a town unloads every asset that only a mod still refers to.
        type.hideFlags = HideFlags.DontUnloadUnusedAsset;
        props.Add(type);
        UidLookup.Set(
            assets.m_uidToSO,
            type.GUID,
            type
        );
        modded.Type = type;
        _byPointer[type.Pointer] = modded;
    }
}
