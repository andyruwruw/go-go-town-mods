using System;
using System.Collections.Concurrent;
using System.Linq;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Networking;
using Core.Player;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.Shared;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Lets players pick up items off the belts and put items on them, with the actions the game has for items on the
/// ground and for storages. The items on belts are no actors, so the pieces have the actions, and this class answers
/// for them.
///
/// The game asks what a player can do on another thread, while the belts may be moving. So the questions are answered
/// from copies, and what players do waits for the next <see cref="Tick"/>.
/// </summary>
public sealed class PlayerItems
{
    /// <summary>
    /// Raised when a player has put an item on a piece, with where it was before, in Unity's world.
    /// </summary>
    public event Action<BeltItem, Vector3> Placed;

    /// <summary>
    /// The pieces with their items.
    /// </summary>
    private readonly BeltNetwork _network;

    /// <summary>
    /// The game's item types.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The pieces as props of the game.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// The heights of the pieces.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The item to pick up at each piece that has one on it or next to it, by actor ID.
    /// </summary>
    private readonly ConcurrentDictionary<int, (string Name, ItemActorType Type)> _offers = new();

    /// <summary>
    /// The actor IDs of the pieces with room for an item. The values don't matter.
    /// </summary>
    private readonly ConcurrentDictionary<int, bool> _free = new();

    /// <summary>
    /// The actor IDs of the players who carry something. The values don't matter.
    /// </summary>
    private readonly ConcurrentDictionary<int, bool> _carried = new();

    /// <summary>
    /// The actions players did since the last <see cref="Tick"/>.
    /// </summary>
    private readonly ConcurrentQueue<(int ActionId, int PlayerId, int PieceId)> _done = new();

    /// <summary>
    /// The <see cref="BeltNetwork.Revision"/> that the copies are from.
    /// </summary>
    private int _revision = -1;

    /// <summary>
    /// Creates it with nothing to pick up.
    /// </summary>
    /// <param name="network">The pieces with their items.</param>
    /// <param name="items">The game's item types.</param>
    /// <param name="pieces">The pieces as props of the game.</param>
    /// <param name="models">Where the pieces are.</param>
    public PlayerItems(
        BeltNetwork network,
        ItemCatalog items,
        ConveyorPieces pieces,
        PieceModels models
    )
    {
        _network = network;
        _items = items;
        _pieces = pieces;
        _models = models;
    }

    /// <summary>
    /// Returns the item on top of what a player carries, or null.
    /// </summary>
    /// <param name="playerId">The actor ID of the player.</param>
    private static ItemActorType TopItemOf(int playerId)
    {
        return StorageModule.Components.Has(playerId) && StorageModule.Components.Get(playerId) is { ItemCount: > 0 } storage
            ? storage.TopActorType
            : null;
    }

    /// <summary>
    /// Does what players did, and copies what lies on the pieces now. The simulation must not be running.
    /// </summary>
    public void Tick()
    {
        while (_done.TryDequeue(out (int ActionId, int PlayerId, int PieceId) action))
        {
            Do(
                action.ActionId,
                action.PlayerId,
                action.PieceId
            );
        }

        if (_revision != _network.Revision)
        {
            _offers.Clear();
            _free.Clear();
            _revision = _network.Revision;
        }

        foreach (Belt belt in _network.Belts)
        {
            CopyOffer(belt);
            if (BeltNetwork.CanPlace(belt))
            {
                _free.TryAdd(
                    belt.Id,
                    true
                );
            }
            else
            {
                _free.TryRemove(
                    belt.Id,
                    out _
                );
            }
        }

        // Without pieces, the simulation may be running now.
        if (_network.Belts.Count > 0)
        {
            CopyCarried();
        }
    }

    /// <summary>
    /// Offers nothing until the next <see cref="Tick"/>.
    /// </summary>
    public void Clear()
    {
        _offers.Clear();
        _free.Clear();
        _carried.Clear();
        _done.Clear();
        _revision = -1;
    }

    /// <summary>
    /// Returns true when an actor is a piece.
    /// </summary>
    /// <param name="actorId">Its actor ID.</param>
    public bool IsPiece(int actorId)
    {
        return _pieces.TryGetKind(
            actorId,
            out BeltKind _
        );
    }

    /// <summary>
    /// Returns true when an action is to pick up an item from a piece or to put one on it.
    /// </summary>
    /// <param name="actionId">The number the game knows the action by.</param>
    /// <param name="ownerId">The actor ID of what the action is for.</param>
    public bool IsFor(
        int actionId,
        int ownerId
    )
    {
        return (actionId == _pieces.PickUpId || actionId == _pieces.PlaceId) && IsPiece(ownerId);
    }

    /// <summary>
    /// Returns true when somebody is a player and there is something to do for them.
    /// </summary>
    /// <param name="actionId">The action.</param>
    /// <param name="agentId">The actor ID of the player, or of somebody else.</param>
    /// <param name="pieceId">The actor ID of the piece.</param>
    public bool IsOffered(
        int actionId,
        int agentId,
        int pieceId
    )
    {
        if (!PlayerManager.IsPlayer(agentId))
        {
            return false;
        }

        return actionId == _pieces.PickUpId
            ? _offers.ContainsKey(pieceId)
            : _free.ContainsKey(pieceId) && _carried.ContainsKey(agentId);
    }

    /// <summary>
    /// Returns true when a player can do an action now. To pick up an item, they need room for it.
    /// </summary>
    /// <param name="actionId">The action.</param>
    /// <param name="agentId">The actor ID of the player, or of somebody else.</param>
    /// <param name="pieceId">The actor ID of the piece.</param>
    public bool CanDo(
        int actionId,
        int agentId,
        int pieceId
    )
    {
        return IsOffered(
            actionId,
            agentId,
            pieceId
        ) && (actionId == _pieces.PlaceId || (_offers.TryGetValue(
            pieceId,
            out (string Name, ItemActorType Type) offer
        )
            && offer.Type != null
            && StorageModule.Component.CanAdd(
                agentId,
                offer.Type,
                out StorageModule.Component.EAddStatus _
            )));
    }

    /// <summary>
    /// Notes that a player did an action, for the next <see cref="Tick"/>.
    /// </summary>
    /// <param name="actionId">The action.</param>
    /// <param name="playerId">The actor ID of the player.</param>
    /// <param name="pieceId">The actor ID of the piece.</param>
    public void Add(
        int actionId,
        int playerId,
        int pieceId
    )
    {
        if (!NetworkState.IsOnlineCoopClient && PlayerManager.IsPlayer(playerId))
        {
            _done.Enqueue((actionId, playerId, pieceId));
        }
    }

    /// <summary>
    /// Copies which item there is to pick up at a piece.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private void CopyOffer(Belt belt)
    {
        // Items keep moving, so one next to the piece counts too. Otherwise the prompt would come and go.
        string name = _network.CarriedAround(belt).FirstOrDefault().Item?.Name;
        if (name == null)
        {
            _offers.TryRemove(
                belt.Id,
                out _
            );
        }
        else if (!_offers.TryGetValue(
            belt.Id,
            out (string Name, ItemActorType Type) offer
        ) || offer.Name != name)
        {
            _offers[belt.Id] = (name, _items.Find(name));
        }
    }

    /// <summary>
    /// Copies which players carry something.
    /// </summary>
    private void CopyCarried()
    {
        Il2CppSystem.Collections.Generic.List<int> players = PlayerManager.Instance?.ActiveActorIds;
        for (int i = 0; players != null && i < players.Count; i++)
        {
            if (TopItemOf(players[i]) == null)
            {
                _carried.TryRemove(
                    players[i],
                    out _
                );
            }
            else
            {
                _carried[players[i]] = true;
            }
        }
    }

    /// <summary>
    /// Does an action of a player.
    /// </summary>
    /// <param name="actionId">The action.</param>
    /// <param name="playerId">The actor ID of the player.</param>
    /// <param name="pieceId">The actor ID of the piece.</param>
    private void Do(
        int actionId,
        int playerId,
        int pieceId
    )
    {
        Belt belt = _network.Find(pieceId);
        if (belt == null)
        {
            return;
        }

        if (actionId == _pieces.PlaceId)
        {
            Place(
                playerId,
                belt
            );
        }
        else
        {
            PickUp(
                playerId,
                belt
            );
        }
    }

    /// <summary>
    /// Gives a player one item from a piece or from the ones next to it.
    /// </summary>
    /// <param name="playerId">The actor ID of the player.</param>
    /// <param name="belt">The piece.</param>
    private void PickUp(
        int playerId,
        Belt belt
    )
    {
        foreach ((Belt on, BeltItem item) in _network.CarriedAround(belt).ToList())
        {
            ItemActorType type = _items.Find(item.Name);
            if (type != null && StorageActors.TryGive(
                playerId,
                type,
                PlaceOf(
                    on,
                    item,
                    type
                )
            ))
            {
                _network.TakeOne(
                    on,
                    item
                );
                ModPlugin.Logger.LogInfo($"Player {playerId} picked up {item.Name} at {belt.Cell}.");
                return;
            }
        }

        ModPlugin.Logger.LogInfo($"Player {playerId} could not pick up anything at {belt.Cell}.");
    }

    /// <summary>
    /// Puts the item that a player has on top on a piece.
    /// </summary>
    /// <param name="playerId">The actor ID of the player.</param>
    /// <param name="belt">The piece.</param>
    private void Place(
        int playerId,
        Belt belt
    )
    {
        ItemActorType type = TopItemOf(playerId);
        string name = type == null ? null : _items.NameOf(type);
        if (name == null || !BeltNetwork.CanPlace(belt) || !StorageActors.TryTake(
            StorageModule.Components.Get(playerId),
            type,
            out Vector3? place
        ))
        {
            ModPlugin.Logger.LogInfo($"Player {playerId} could not place {name ?? "anything"} at {belt.Cell}.");
            return;
        }

        BeltItem item = BeltNetwork.Place(
            belt,
            name
        );
        ModPlugin.Logger.LogInfo($"Player {playerId} placed {name} at {belt.Cell}.");
        if (place is Vector3 middle)
        {
            Placed?.Invoke(
                item,
                middle - (Vector3.up * (ItemCatalog.HeightOf(type) / 2f))
            );
        }
    }

    /// <summary>
    /// Returns where the middle of an item on a belt is, in the grid's own coordinates.
    /// </summary>
    /// <param name="belt">The piece it is on.</param>
    /// <param name="item">The item.</param>
    /// <param name="type">Its type.</param>
    private Vector3 PlaceOf(
        Belt belt,
        BeltItem item,
        ItemActorType type
    )
    {
        bool isLeaving = item == belt.Leaving;
        bool isOnTop = item == belt.OnTop;
        TownGrid.TryGetPointBetween(
            belt.Cell,
            belt.Cell.Step(isLeaving ? item.Heading : item.Heading.Opposite()),
            isLeaving ? item.Travel : isOnTop ? 0f : 1f - item.Travel,
            out Vector3 floor
        );
        float height = ItemPath.RestAt(belt.Kind) + (ItemCatalog.HeightOf(type) / 2f);
        if (isOnTop && belt.Item != null && _items.Find(belt.Item.Name) is ItemActorType below)
        {
            height += ItemCatalog.HeightOf(below);
        }

        return floor + (Vector3.up * (_models.LiftAt(belt.Cell) + height));
    }
}
