using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Common;
using Core.Items;
using Core.Level;
using Core.Utils;
using GoGoTownMods.SaveData;
using GoGoTownMods.SaveData.Core;
using GoGoTownMods.SaveData.Props;
using GoGoTownMods.Tests.SaveData;
using GoGoTownMods.Tests.SaveData.Api;
using UnityEngine;

namespace GoGoTownMods.Tests.SaveDataProps;

/// <summary>
/// A player with a mod that adds a crate, a building, and a shelf. Plays, saves, and loads with SaveData's real classes
/// and files.
/// </summary>
internal sealed class PropSession : IDisposable
{
    public const string ModId = "crates.mod";

    private const string FileName = "DWC_Save_0.sav";

    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "ggt-props-" + Guid.NewGuid().ToString("N")
    );

    /// <summary>What the game wrote into its own save.</summary>
    private List<(int Id, string Type)> _saved = new();

    private int _date;

    public PropSession()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
        StartGame();
        Lifecycle.StartWithoutSave(WorldLoadKind.NewGame);
        Frame();
    }

    private static ActorManager Actors => FakeTown.Now.Actors;

    private static Vector3Int Unit(int size)
    {
        return new Vector3Int(
            size,
            1,
            1
        );
    }

    private static StorageModule Room(
        int size,
        int limit = 0
    )
    {
        return new StorageModule
        {
            m_storageSize = Unit(size),
            m_maxQuantity = limit,
        };
    }

    private static T Vanilla<T>(
        string name,
        params ActorModule[] modules
    )
        where T : ActorType, new()
    {
        var type = new T
        {
            name = name,
            GUID = UID.Create("guid-" + name),
            Modules = new(modules),
        };
        FakeTown.Now.Assets.Add(type);
        return type;
    }

    public FakeLog Log { get; private set; }

    public SaveLifecycle Lifecycle { get; private set; }

    public EntryRegistry Entries { get; private set; }

    public PropService Props { get; private set; }

    /// <summary>What the game had counted for achievements when it wrote its own save, by type.</summary>
    public Dictionary<string, int> SavedCounts { get; private set; } = new();

    /// <summary>The parts of the mod's building, which a new version of the mod may change.</summary>
    public string[] BuildingParts { get; set; } = { "corner", "corner" };

    /// <summary>Called right after the game has started, before a town is loaded.</summary>
    public Action Started { get; set; }

    public ItemActorType Apple => Asset<ItemActorType>("apple");

    public PropActorType Crate => Props.Modded.Find($"{ModId}/crate").Type;

    public PropActorType Building => Props.Modded.Find($"{ModId}/building").Type;

    public PropActorType Shelf => Props.Modded.Find($"{ModId}/shelf").Type;

    public void Dispose()
    {
        Directory.Delete(
            _root,
            true
        );
    }

    public T Asset<T>(string name)
        where T : ScriptableObjectWithGUID
    {
        return FakeTown.Now.Assets.All.OfType<T>().Single(asset => asset.name == name);
    }

    public Actor Place(
        ActorType type,
        int x
    )
    {
        return Actors.CreateActorWithPosition(
            type,
            new PositionModule.Component.LevelPosition(
                new Vector3 { x = x },
                default
            )
        );
    }

    /// <summary>Puts new items into a storage, even when it is full.</summary>
    public int[] Fill(
        int storageId,
        int count
    )
    {
        return Enumerable.Range(
            0,
            count
        ).Select(_ =>
        {
            Actor item = Place(
                Apple,
                0
            );
            ActorItemStorage storage = StorageOf(storageId);
            storage.Count(item.Id);
            storage.m_items.Add(new ItemStorage<ItemActorType>.Item
            {
                Value = item.Id,
                Size = Unit(1),
            });
            storage.RecalculateAvailableStorage();
            Actor.AddChild(
                storageId,
                item.Id
            );
            return item.Id;
        }).ToArray();
    }

    public ActorItemStorage StorageOf(int actorId)
    {
        return FakeTown.Now.Get<StorageModule.Component>(actorId).StoredItems;
    }

    public int[] ItemsIn(int actorId)
    {
        return StorageOf(actorId).m_items.Select(item => item.Value).ToArray();
    }

    /// <summary>Saves, and returns the actors that were in the town while the game wrote its own save.</summary>
    public int[] Save()
    {
        string meta = "{\"Date\":" + ++_date + "}";
        SaveSession session = Lifecycle.BeginSave(FileName);
        _saved = Actors.m_actors.Values.Select(actor => (actor.Id, actor.ActorType.name)).ToList();
        SavedCounts = FakeTown.Now.Stats.m_actorTypeStats.Values.SelectMany(counts => counts).ToDictionary(
            count => count.Key.name,
            count => count.Value
        );
        Lifecycle.PutBack(session);
        Lifecycle.Store(
            session,
            new SaveLocation(
                FileName,
                "Town",
                SavePath
            ),
            Encoding.UTF8.GetBytes(meta),
            true
        );
        File.WriteAllBytes(
            SavePath,
            FakeSave.Build(meta: meta)
        );
        return _saved.Select(actor => actor.Id).ToArray();
    }

    /// <summary>Restarts the game and loads the last save.</summary>
    /// <param name="taken">IDs the game gave to residents while it was played without SaveData.</param>
    public void Reload(params int[] taken)
    {
        StartGame();
        Started?.Invoke();
        Frame();
        foreach ((int id, string type) in _saved.Concat(taken.Select(id => (id, "resident"))))
        {
            Actors.CreateActorWithPosition(
                Asset<ActorType>(type),
                default,
                a_specificId: id
            );
        }

        Actors.NextId = Actors.m_actors.Keys.DefaultIfEmpty().Max() + 1;
        Lifecycle.BeginLoad(new SaveLocation(
            FileName,
            "Town",
            SavePath
        ));
        Lifecycle.EndLoad(true);
        Frame();
    }

    /// <summary>One frame, in the order of SaveData's own component.</summary>
    public void Frame()
    {
        Lifecycle.Tick(
            true,
            0
        );
        Props.Tick();
    }

    private string SavePath => Path.Combine(
        _root,
        "Town",
        FileName
    );

    private void StartGame()
    {
        FakeTown.Now = new FakeTown();
        FakeTown.Now.Assets.m_indexToLevelSO[0] = new LevelData { GUID = UID.Create("guid-level") };
        Vanilla<PropActorType>("bench");
        Vanilla<AgentActorType>("resident");
        Vanilla<DockableActorType>("vase");
        Vanilla<ItemActorType>(
            "apple",
            new ItemSizeModule { m_itemSize = new ItemSize { m_itemSize = Unit(1) } },
            new ItemModule()
        );
        ActorType corner = Vanilla<ActorType>(
            "corner",
            Room(4)
        );
        Vanilla<ConstructionActorType>("site").Parts = new[] { corner };

        Log = new FakeLog();
        Lifecycle = new SaveLifecycle(
            Log,
            new SaveDataSettings(),
            "1.0.0",
            _ => "1.0.0",
            new BackupStore(Path.Combine(
                _root,
                "backups"
            )),
            new UnreadableDataStore(Path.Combine(
                _root,
                "unreadable"
            )),
            new SaveArchive(() => Path.Combine(
                _root,
                SaveArchive.FolderName
            ))
        );
        Entries = new EntryRegistry(Lifecycle);
        Props = new PropService(
            Lifecycle,
            Entries
        );
        Plugin.Props = Props;
        Props.Register(
            ModId,
            "crate",
            () => new PropActorType
            {
                Modules = new(Room(
                    3,
                    2
                )),
            }
        );
        Props.Register(
            ModId,
            "building",
            () => new PropActorType { Parts = BuildingParts.Select(Asset<ActorType>).ToArray() }
        );
        Props.Register(
            ModId,
            "shelf",
            () => new PropActorType { Modules = new(new DockModule()) }
        );
        Frame();
    }
}
