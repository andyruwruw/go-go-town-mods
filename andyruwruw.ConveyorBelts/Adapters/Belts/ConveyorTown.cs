using System;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Sim;
using GoGoTownMods.ConveyorBelts.Core;
using GoGoTownMods.SaveData;
using GoGoTownMods.Shared;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// The belts of the current town: follows the pieces the game places, moves, and deletes, and moves the items on them.
/// </summary>
public sealed class ConveyorTown
{
    /// <summary>
    /// How many placed pieces are checked for changes in each frame.
    ///
    /// The game tells when a piece is created or deleted, but not reliably when it is moved, turned, or gets other
    /// settings.
    /// </summary>
    private const int ChecksPerFrame = 20;

    /// <summary>
    /// The current settings.
    /// </summary>
    private readonly ConveyorSettings _settings;

    /// <summary>
    /// The game's item types.
    /// </summary>
    private readonly ItemCatalog _items;

    /// <summary>
    /// The pieces as props of the game.
    /// </summary>
    private readonly ConveyorPieces _pieces;

    /// <summary>
    /// The models of the pieces, which contain the moving surfaces.
    /// </summary>
    private readonly BeltLook _look;

    /// <summary>
    /// The pieces the game has created and deleted.
    /// </summary>
    private readonly PieceTracker _tracker = new();

    /// <summary>
    /// The flow that moves the items.
    /// </summary>
    private readonly BeltFlow _flow;

    /// <summary>
    /// The buildings next to the belts.
    /// </summary>
    private readonly MachineAccess _machines;

    /// <summary>
    /// How far the buildings are from the pieces.
    /// </summary>
    private readonly BuildingWalls _walls = new();

    /// <summary>
    /// The places and shapes of the pieces.
    /// </summary>
    private readonly PieceModels _models;

    /// <summary>
    /// The walls that keep people from walking through gates.
    /// </summary>
    private readonly GateWalls _gateWalls;

    /// <summary>
    /// The renderer for the items.
    /// </summary>
    private readonly BeltRenderer _renderer;

    /// <summary>
    /// Tells guests about the belts.
    /// </summary>
    private readonly HostSharing _host;

    /// <summary>
    /// Shows the belts of a host.
    /// </summary>
    private readonly GuestSharing _guest;

    /// <summary>
    /// The game's list of actors that this class listens to, or null before the first town.
    /// </summary>
    private ActorManager _actors;

    /// <summary>
    /// Creates it without a town. <see cref="Start"/> loads one.
    /// </summary>
    /// <param name="settings">The current settings.</param>
    /// <param name="items">The game's item types.</param>
    /// <param name="pieces">The pieces as props of the game.</param>
    /// <param name="look">The models of the pieces.</param>
    /// <param name="channel">Carries messages between host and guests.</param>
    public ConveyorTown(
        ConveyorSettings settings,
        ItemCatalog items,
        ConveyorPieces pieces,
        BeltLook look,
        CoopChannel channel
    )
    {
        _settings = settings;
        _items = items;
        _pieces = pieces;
        _look = look;
        _flow = new BeltFlow(
            Network,
            settings.Speed
        );
        _models = new PieceModels(
            Network,
            _walls,
            look
        );
        _gateWalls = new GateWalls(
            Network,
            pieces,
            _models
        );
        _machines = new MachineAccess(
            items,
            pieces,
            _walls,
            _models
        );
        _renderer = new BeltRenderer(
            Network,
            items,
            look,
            _models,
            _machines
        );
        PlayerItems = new PlayerItems(
            Network,
            items,
            pieces,
            _models
        );
        _host = new HostSharing(
            channel,
            settings,
            Network,
            _machines
        );
        _guest = new GuestSharing(
            channel,
            settings,
            Network,
            _renderer,
            _machines
        );
        PlayerItems.Placed += _renderer.Hop;
        PlayerItems.Placed += _host.NotePlaced;
        Walkers = new BeltWalkers(
            Network,
            settings,
            _models
        );
        foreach (ModdedProp prop in pieces.Props)
        {
            prop.ActorIdChanged += Network.ChangeId;
        }
    }

    /// <summary>
    /// Returns true while the game shows an actor as a preview.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    private static bool IsPreview(int actorId)
    {
        return GhostingModule.Components.Has(actorId) && GhostingModule.Components.Get(actorId).IsGhostingActive;
    }

    /// <summary>
    /// All placed pieces.
    /// </summary>
    public BeltNetwork Network { get; } = new();

    /// <summary>
    /// Lets players pick up items from the pieces and put items on them.
    /// </summary>
    public PlayerItems PlayerItems { get; }

    /// <summary>
    /// Moves people along with the belts.
    /// </summary>
    public BeltWalkers Walkers { get; }

    /// <summary>
    /// True while a town's belts are loaded. False again as soon as another town starts loading.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// True while the player is a guest, and the belts run on the host's computer.
    /// </summary>
    public bool IsGuest => Network.IsCopy;

    /// <summary>
    /// Starts the belts of a town. SaveData creates the pieces right after this, and they get their items back in
    /// <see cref="Follow"/>.
    /// </summary>
    /// <param name="data">The town's mod saved data.</param>
    public void Start(ConveyorData data)
    {
        Stop();
        Hide();
        Network.Load(data.Pieces);
        Listen();
        IsRunning = true;
    }

    /// <summary>
    /// Starts to show the belts of another player's town. The pieces and items come from the host.
    /// </summary>
    public void StartAsGuest()
    {
        Stop();
        Hide();
        Network.IsCopy = true;
        IsRunning = true;
    }

    /// <summary>
    /// Copies the current state into the mod saved data.
    /// </summary>
    /// <param name="data">The mod saved data to update.</param>
    public void Save(ConveyorData data)
    {
        Follow();
        data.Pieces = Network.Save();
    }

    /// <summary>
    /// Stops the belts and forgets the town.
    ///
    /// The game calls this while it loads another world, so it must not touch any game objects. Use
    /// <see cref="Hide"/> to remove those.
    /// </summary>
    public void Stop()
    {
        IsRunning = false;
        _guest.Clear();
        Network.IsCopy = false;
        _tracker.Clear();
        _walls.Clear();
        _gateWalls.Clear();
        PlayerItems.Clear();
        Walkers.Clear();
        _items.Clear();
    }

    /// <summary>
    /// Removes the models of the items until the next <see cref="Tick"/>.
    /// </summary>
    public void Hide()
    {
        _renderer.Clear();
        _models.Clear();
        PlayerItems.Clear();
        Walkers.Clear();
    }

    /// <summary>
    /// Updates <see cref="Network"/> with what the game has done to the pieces since the last call. Items of deleted
    /// pieces drop to the ground.
    /// </summary>
    public void Follow()
    {
        if (_tracker.IsEmpty)
        {
            return;
        }

        SimManager.WaitForSimWindow();
        foreach (int id in _tracker.TakeGone())
        {
            Belt belt = Network.Remove(id);
            if (belt != null)
            {
                Drop(belt);
            }
        }

        foreach (int id in _tracker.TakeNext(ChecksPerFrame))
        {
            Read(id);
        }
    }

    /// <summary>
    /// Moves the items and draws them.
    /// </summary>
    /// <param name="seconds">Time since the last call, or 0 while the game is paused.</param>
    public void Tick(float seconds)
    {
        if (Network.Belts.Count > 0 || _guest.IsConnected)
        {
            SimManager.WaitForSimWindow();
        }

        float cells = IsGuest ? _guest.Play(seconds) : seconds * _settings.CellsPerSecond;
        _walls.Tick(
            Network,
            _machines
        );
        if (!IsGuest)
        {
            _flow.Step(
                cells,
                seconds,
                _machines
            );
        }

        foreach (BeltKind kind in Enum.GetValues<BeltKind>())
        {
            _look.Scroll(
                kind,
                cells * _settings.Speed(kind)
            );
        }

        _models.Tick();
        _gateWalls.Tick();
        _renderer.Tick();
        _models.Move(
            _renderer,
            seconds
        );
        PlayerItems.Tick();
        Walkers.Tick();
        if (!IsGuest)
        {
            _host.Tick(cells);
        }
    }

    /// <summary>
    /// Keeps the belts empty and still while the mod is turned off. Items on them drop to the ground.
    /// </summary>
    public void Rest()
    {
        if (IsGuest)
        {
            _guest.Skip();
        }
        else
        {
            DropAllItems();
            _host.Tick(0f);
        }

        Hide();
    }

    /// <summary>
    /// Listens to the game's list of actors, once for each list the game makes.
    /// </summary>
    private void Listen()
    {
        ActorManager actors = ActorManager.Instance;
        if (_actors == null || _actors.Pointer != actors.Pointer)
        {
            _actors = actors;
            actors.OnActorCreated.AddListener((Action<Actor>)OnActorCreated);
            actors.OnActorDestroying.AddListener((Action<int>)OnActorDestroying);
        }
    }

    /// <summary>
    /// Takes note of a new piece. It has no place, direction, or settings yet, so it is read later.
    /// </summary>
    /// <param name="actor">The new actor.</param>
    private void OnActorCreated(Actor actor)
    {
        if (IsRunning && !IsGuest && _pieces.TryGetKind(
            actor.ActorType,
            out BeltKind _
        ))
        {
            _tracker.Add(actor.Id);
        }
    }

    /// <summary>
    /// Takes note of a deleted piece. Its item is dropped later, because the game also calls this while the player
    /// leaves the town.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    private void OnActorDestroying(int actorId)
    {
        if (IsRunning && !IsGuest)
        {
            _tracker.Remove(actorId);
        }
    }

    /// <summary>
    /// Copies the cell, direction, and settings of a piece from the game. One that the player is about to place or
    /// carries around is left alone until it stands.
    /// </summary>
    /// <param name="actorId">The actor ID.</param>
    private void Read(int actorId)
    {
        if (IsPreview(actorId) || !_pieces.TryGetKind(
            actorId,
            out BeltKind kind
        ) || !TownGrid.TryFindActor(
            actorId,
            out Cell cell,
            out Direction facing
        ))
        {
            return;
        }

        Network.Put(
            actorId,
            kind,
            cell,
            facing,
            _pieces.Read(
                actorId,
                kind
            )
        );
    }

    /// <summary>
    /// Drops all items on the belts to the ground.
    /// </summary>
    private void DropAllItems()
    {
        if (!Network.Belts.SelectMany(BeltNetwork.CarriedBy).Any())
        {
            return;
        }

        SimManager.WaitForSimWindow();
        foreach (Belt belt in Network.Belts)
        {
            Drop(belt);
        }
    }

    /// <summary>
    /// Takes all items off a piece and drops them to the ground. What the game refuses is lost, which is logged.
    /// </summary>
    /// <param name="belt">The piece.</param>
    private void Drop(Belt belt)
    {
        while (Network.TakeItem(belt) is BeltItem item)
        {
            Drop(
                belt.Cell,
                item
            );
        }
    }

    /// <summary>
    /// Drops an item or stack to the ground.
    /// </summary>
    /// <param name="cell">The cell to drop it in.</param>
    /// <param name="item">The item or stack.</param>
    private void Drop(
        Cell cell,
        BeltItem item
    )
    {
        for (int i = 0; i < item.Count; i++)
        {
            if (!_items.TryDropAt(
                cell,
                item.Name
            ))
            {
                ModPlugin.Logger.LogWarning($"Could not drop {item.Count - i} {item.Name} at {cell}; lost.");
                return;
            }
        }
    }
}
