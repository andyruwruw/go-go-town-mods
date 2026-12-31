# SaveData API

SaveData (`andyruwruw.SaveData/`, GUID `andyruwruw.gogotown.savedata`) keeps per-save data for your mod: you describe your data as a class or an interface, and `SaveData` creates it, stores it with every save, and hands it back when that save loads.

It never goes into the game's own save data, so a player can remove your mod (or `SaveData`) and every save still loads in vanilla. The data lives in a small file next to each save that Steam Cloud syncs with it. It also lets your mod add new props to the game.

See `andyruwruw.SaveData/Adapters/Api/` and `andyruwruw.SaveData/Core/Api/`.

| You want to | Read |
|---|---|
| Remember something per save | [Quick start](#quick-start), [Defining your data](#defining-your-data) |
| Know when your data is there, and when it is stored | [When things happen](#when-things-happen) |
| Add to, rename, or restructure stored data | [Changing your data later](#changing-your-data-later) |
| React when loading or saving goes wrong | [Handling errors in your mod](#handling-errors-in-your-mod) |
| Change game objects in a way vanilla can't handle | [Keeping the game's save vanilla](#keeping-the-games-save-vanilla) |
| Add a statue, a bench, or a structure to the build menu | [CustomPlaceablesApi](../../andyruwruw.CustomPlaceablesApi/documentation/CUSTOM_PLACEABLES_API.md) |
| Add a prop to the game without CustomPlaceablesApi | [Adding props to the game](#adding-props-to-the-game) |
| Know what guests get | [Online co-op](#online-co-op) |
| Send something to guests, or to the host | [Messages between host and guests](#messages-between-host-and-guests) |
| Understand a line in the log | [Troubleshooting](#troubleshooting) |

## Quick start

1. Reference the DLL without shipping it. In this repo: `<UsesSaveData>true</UsesSaveData>` in your csproj. Elsewhere: reference `BepInEx/plugins/andyruwruw.SaveData/andyruwruw.SaveData.dll` with `<Private>false</Private>`.
2. Declare the dependency so SaveData loads first:

```csharp
[BepInPlugin(Guid, Name, Version)]
[BepInDependency(SaveDataApi.Guid, ">=1.0.0")]
public sealed class Plugin : BasePlugin
```

3. Describe your data:

```csharp
public sealed class FarmData
{
    public int Harvests { get; set; }
    public string FavoriteCrop { get; set; } = "carrot";
    public List<int> PlantedPlotIds { get; set; } = new();
    public Dictionary<string, int> SeedsByType { get; set; } = new();
}
```

4. Open it once while your plugin loads, and use `Value`:

```csharp
private SaveDataEntry<FarmData> _farm;

public override void Load()
{
    _farm = SaveDataApi.Open<FarmData>(Guid);
    _farm.Loaded += OnFarmLoaded;
}

private void OnFarmLoaded(FarmData farm)
{
    Log.LogInfo($"This town has {farm.Harvests} harvests.");
}

// Anywhere later, on the main thread:
_farm.Value.Harvests++;
```

That's all. `Value` is stored with every manual save, autosave, and save on exit, and comes back when that save loads. A new game, a multiplayer join, or a save made before your mod was installed gives a fresh `new FarmData()`.

## How it fits together

`Open` returns a `SaveDataEntry<T>`, which is your mod's typed saved data. Keep it in a field and work with these parts:

| Part | What you do with it |
|---|---|
| `Value` | Read and change your data. It always belongs to the town being played. |
| `Loaded` | React when a town starts: apply your data to the game. |
| `Saving` | Get ready for a save: copy what you track into `Value`, and take out changes vanilla can't handle. |
| `HoldOut` | Take those changes out, inside `Saving`. SaveData puts them back after the save. |
| `LoadFailed`, `SaveFailed` | Optional: find out that something went wrong with your data. |

```
Town starts:  the game loads the .sav  ->  SaveData reads your data  ->  Loaded  ->  you use Value
Game saves:   Saving (you update Value)  ->  the game writes the .sav  ->  held-out changes come back  ->  Saved
```

You never call anything to save or load. Each mod only sees its own saved data, and an error in one mod doesn't affect another's.

## Fetch and write by mod ID

The same data is reachable by your mod's ID from anywhere, without keeping what `Open` returned:

```csharp
// The current world's value, never null.
FarmData farm = SaveDataApi.Fetch<FarmData>(Guid);

// False: no stored data, the value is the default.
bool fromSave = SaveDataApi.TryFetch(
    Guid,
    out FarmData same
);

// Replace the value.
SaveDataApi.Write(
    Guid,
    new FarmData { Harvests = 3 }
);
```

`Fetch` and `Write` open your saved data on first use. If you need options (versions, a custom default), call `Open` with them first, from `Load`.

Don't keep the `Value` object across worlds: loading another save replaces it. Read `Value` again (or `Fetch`) when you need it, or update your references in `Loaded`.

## More than one piece of saved data

Pass a key to store independent pieces, each with its own type, version, and default:

```csharp
SaveDataEntry<FarmData> farm = SaveDataApi.Open<FarmData>(Guid);
SaveDataEntry<List<string>> notes = SaveDataApi.Open<List<string>>(
    Guid,
    "notes"
);
int visits = SaveDataApi.Fetch<int>(
    Guid,
    "visits"
);
```

Each piece is stored under the ID `modId/key`. Opening the same ID with a different type throws. The key `actors` is taken when your mod registers types.

## Defining your data

### Classes and structs

Public properties with a public setter and public fields are stored. Property initializers are your defaults for new worlds.

On .NET 6 (the game's runtime) a property without a public setter is written but **not read back**. Give collection and class properties one too: `public List<int> Ids { get; set; } = new();`. To keep a setter private, mark the property `[JsonInclude]`. SaveData logs a warning when it sees a property that won't come back.

A class needs a public parameterless constructor, exactly one public constructor, or one marked `[JsonConstructor]`. If the constructor has parameters, each needs a public property or field with the same name, in any case, and the same type. A struct is always created empty and then filled in, so give its properties setters or mark its constructor `[JsonConstructor]`.

System.Text.Json attributes work: `[JsonIgnore]` to skip a member, `[JsonPropertyName("old_name")]` to keep reading data stored under another name.

### Interfaces

Declare only properties and SaveData supplies the implementation:

```csharp
public interface IShopStats
{
    int CustomersServed { get; set; }

    [DefaultValue(10)]
    int Shelves { get; set; }

    List<string> BestSellers { get; }       // created empty on first use, then stored
    IShopOwner Owner { get; }               // nested interfaces work too
}

SaveDataEntry<IShopStats> stats = SaveDataApi.Open<IShopStats>(
    Guid,
    "shop"
);
stats.Value.BestSellers.Add("honey");
```

Unset properties return defaults: `0`/`false`/`null` for simple values (or `[DefaultValue]`), an empty collection, a new instance of a class with a parameterless constructor, or a new implementation of a nested interface. Get-only properties are fine here because the collection or object is created once and kept. Any class can also implement the interface and be assigned to `Value`; it is written through the interface's properties and comes back as the generated implementation.

A data interface can't have code in it, not even a property with a body, because the generated implementation never runs it. Use an extension method, or a class. Two members whose names only differ in upper and lower case can't both be stored, in interfaces and in classes.

### Supported types

| Family | Types |
|---|---|
| Simple values | `bool`, every integer type, `float`, `double`, `decimal`, `char`, `string`, enums (stored by name, `[Flags]` too), `DateTime`, `DateTimeOffset`, `TimeSpan`, `Guid`, `byte[]` |
| Nullable | `int?`, `MyEnum?`, any nullable struct |
| Collections | arrays (also jagged), `List<T>`, `IList<T>`, `ICollection<T>`, `IEnumerable<T>`, `IReadOnlyList<T>`, `IReadOnlyCollection<T>`, `HashSet<T>`, `ISet<T>`, `SortedSet<T>`, `LinkedList<T>`, `Queue<T>`, `Stack<T>`, `ImmutableList<T>`, and your own classes that extend one of these classes, except `Stack<T>` |
| Dictionaries | `Dictionary<K,V>`, `IDictionary<K,V>`, `IReadOnlyDictionary<K,V>`, `SortedDictionary<K,V>` with `string`, integer, enum, or `Guid` keys |
| Your types | classes, structs, `ValueTuple`, properties-only interfaces, nested up to 128 levels deep |
| Unity values | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt` |
| `object` | Written as whatever it holds; read back as `null`, `bool`, `string`, `long` or `double`, `List<object>`, or `Dictionary<string, object>` |

Floats keep `NaN` and infinities. Unknown members in stored data are ignored, and members missing from it keep their defaults, so adding members to your type never breaks old saves. An object that contains itself, directly or through others, is stored as `null` in the inner place instead of throwing.

### What can't be stored

`Open` checks your type once and throws an `ArgumentException` that names each bad member, so you find out while your mod loads, not at the first save:

- **Game objects.** Anything from the game or Il2CppInterop (`Actor`, a module `Component`, `ActorType`, `Il2CppSystem.*` collections) and any `UnityEngine.Object` (`GameObject`, `ScriptableObject`). Store what identifies them instead: an actor id (`int`), a GUID, or an asset name. Game objects don't survive a reload anyway.
- Delegates, events, pointers, `IntPtr`, `System.Type`, reflection members, tasks, and `DateOnly`/`TimeOnly` (the game's .NET 6 can't serialize them; use `DateTime` or `TimeSpan`).
- Abstract classes and interfaces with methods (nothing to create when loading). Use a concrete class or a properties-only interface.
- Dictionary keys other than `string`, integers, enums, or `Guid`. Nullable keys don't work either.
- Collections that .NET 6 writes but can't read back, such as `ReadOnlyCollection<T>`, `IReadOnlySet<T>`, `ConcurrentBag<T>`, `BitArray`, and `ArraySegment<T>`, and stacks that would come back upside down (`ConcurrentStack<T>`, `ImmutableStack<T>`, classes that extend `Stack<T>`). Use `List<T>`, `HashSet<T>`, `Dictionary<K,V>`, or `Stack<T>`.
- .NET types that would lose their value, such as `BigInteger`, `Half`, `Lazy<T>`, and `Memory<T>`, and `JsonElement` and `ImmutableArray<T>`, which can't be stored until they are set. Use a number, a string, `JsonNode`, or `ImmutableList<T>`.
- Members you add to a class that extends a collection. Only its items are stored, and the log warns about the rest. Put the collection in a property of a class instead.

Keep data small. It is written at every autosave and synced to the cloud; SaveData warns in the log when one mod stores more than 256 KB per save (adjustable by players).

## When things happen

| Moment | What SaveData does |
|---|---|
| `Open` (from `Load`) | Checks the type and creates your saved data. `Value` is a default until a world starts. |
| Another town starts loading | `Value` goes back to a default, and `World` is null until the town is ready. |
| A save is loaded | Reads the stored data of all mods into their new `Value`s, then raises `Loaded` for one mod after the other. `HasSavedData` is true, `World` is `SaveFile`. |
| New game, multiplayer join, or a save without data | `Value` becomes a fresh default, then `Loaded` is raised. `HasSavedData` is false. |
| Subscribing to `Loaded` while a world is running | The handler runs immediately with the current value, so late subscribers never miss a world. |
| The game saves (manual, auto, on exit) | Raises `Saving` (last chance to change `Value`), serializes `Value`, then raises `Saved` after the game has serialized its own data. |
| The game saves before you got `Loaded` | Raises `Saving` with a throwaway default, so you can take changes out, and keeps the data the town was loaded with. |
| The game refuses a save (another one still queued) | Nothing; the game writes nothing either. |
| A save while your mod is missing | Your data is kept unchanged and is there when the mod is back. |

`Loaded` runs on the main thread on the first frame after the world finished loading, after the game's own load-time repairs. Everything else runs on the main thread inside the game's save call, while the simulation is paused. Your handlers find the [props other mods placed](#adding-props-to-the-game) in the town: at load, mods that add props get `Loaded` first, then their props are created, then all other mods get `Loaded`. `Fetch` for another mod's data already gives this town's data then, whichever mod gets `Loaded` first. In a save, placed props leave the town after the last `Saving` handler and are back before the first `Saved`. All handlers are guarded: an exception is logged and the other handlers, the other mods, and the save carry on. Opening or closing saved data inside a handler is fine.

## Changing your data later

**To add something, only change your class.** Give the new member a default, and data from older versions of your mod loads with that default in it:

```csharp
public sealed class FarmData
{
    public int Harvests { get; set; }
    public string Season { get; set; } = "spring";   // new: "spring" for towns saved before it existed
}
```

Removing a member needs nothing either. What was stored under it is ignored, and gone after the next save.

To only rename one, keep reading the old name with `[JsonPropertyName("old_name")]`.

`Upgrade` is optional, for the rare change a default can't cover because old data has to be turned into something else, such as one number that becomes a list. Raise `Version` and convert old data in it. It receives the stored version and the stored JSON as a `JsonNode`, and returns JSON in the current shape:

```csharp
_farm = SaveDataApi.Open(
    Guid,
    options: new SaveDataOptions<FarmData>
    {
        Version = 2,
        Upgrade = UpgradeFarm,
    }
);

private static JsonNode UpgradeFarm(
    int fromVersion,
    JsonNode stored
)
{
    JsonObject farm = stored.AsObject();
    if (fromVersion < 2 && farm.ContainsKey("PlantedPlotId"))
    {
        JsonNode plot = farm["PlantedPlotId"];
        farm.Remove("PlantedPlotId");
        farm["PlantedPlotIds"] = new JsonArray(plot);   // one plot in version 1, a list since version 2
    }

    return farm;
}
```

Remove a node before you add it somewhere else, as above: it can only have one parent, and `DeepClone` doesn't exist in the game's .NET 6.

A save holding data from a **newer** version of your mod (the player downgraded) is read as far as possible, with a warning, and the original is kept as described below.

`CreateDefault` replaces `new T()` for worlds without data:

```csharp
new SaveDataOptions<FarmData> { CreateDefault = () => new FarmData { FavoriteCrop = "pumpkin" } }
```

## When something goes wrong

- **Stored data can't be read** (damaged, edited badly, or the type changed incompatibly): `Value` starts from its default, `LoadFailed` is raised, the log says where the original went, and the original is kept under `BepInEx/config/andyruwruw.gogotown.savedata/unreadable/<id>/` (the newest 20 per ID). Nothing is ever dropped silently.
- **`Value` can't be serialized** at a save (for example an `object` holding something unsupported): the save keeps the data from the last time it worked, `SaveFailed` is raised, and the log says why.
- **A `Loaded` handler throws:** your mod did not take over its data, so saves keep what the town was loaded with, and changes to `Value` are not stored until a town loads cleanly. That also goes for data that could not be read. Let the exception out if applying the data failed; catch it if you handled it.
- **A `Saving` handler throws:** `Value` is still stored, and the log warns that the save may contain your mod's changes. Everything that handler took out with `HoldOut` is put back before the game saves. `Saved` still runs.
- **A `Saved` handler throws:** logged with the ID of your saved data; everything else continues.
- **The save can't be identified** (unreadable, or its load failed): `Value` starts from its default with `HasSavedData` false, and nothing is stored for that town, so existing data is not overwritten.
- **The mod data file itself is damaged or locked** and there is no backup: a damaged file is copied to `unreadable/mod-data-file_<town>_<save>/`, and every mod starts from its default. A file that gets damaged while the town is running is also copied there before the next save replaces it. If it can't be copied, it is not replaced. A locked file is tried again before `Loaded` is raised; if it stays locked, nothing is stored for that town. Every mod gets `LoadFailed`.
- **The mod data file can't be written:** SaveData keeps a copy under `BepInEx/config` and tries again every second. If the copy can't be written either, `SaveFailed` is raised.

### Handling errors in your mod

SaveData logs every error and keeps the data by itself, so you don't have to do anything. To react anyway, for example to tell the player or to turn a feature off, subscribe to `LoadFailed` and `SaveFailed`:

```csharp
_farm = SaveDataApi.Open<FarmData>(Guid);
_farm.LoadFailed += OnLoadFailed;
_farm.SaveFailed += OnSaveFailed;
_farm.Loaded += OnFarmLoaded;

private void OnLoadFailed(SaveDataError error)
{
    if (error.Problem == SaveDataProblem.DataUnreadable)
    {
        _farm.Value.FavoriteCrop = "pumpkin";   // Value is the default now; Loaded comes next
    }
}

private void OnSaveFailed(SaveDataError error)
{
    ShowMessage($"Farm Stand could not save: {error.Message}");
}
```

| `error.Problem` | Event | What happened | `Value` |
|---|---|---|---|
| `DataUnreadable` | `LoadFailed`, before `Loaded` | Your stored data doesn't fit your type, or `Upgrade` threw. | The default |
| `FileUnreadable` | `LoadFailed`, before `Loaded` | The mod data file is damaged or locked, for all mods. | The default |
| `HandlerFailed` | `LoadFailed` or `SaveFailed` | Your own `Loaded` or `Saving` handler threw. | Unchanged |
| `NotSerializable` | `SaveFailed` | `Value` holds something that can't be stored. The save keeps what was stored last. | Unchanged |
| `HoldOutFailed` | `SaveFailed` | A change could not be taken out of this save, or not put back. | Unchanged |
| `FileNotWritten` | `SaveFailed`, right after `Saved` | This save has no mod data for now: neither the file nor a copy could be written, or SaveData doesn't know which save the town belongs to. | Unchanged |

`error.Message` is a sentence for the log or the player. `error.Exception` is the exception behind it, or null. `LastError` is the last of these errors, and null again once a load or save works, so you can also check it instead of subscribing.

You only get errors of your own data. When another mod's data fails, that mod gets the event.

## Keeping the game's save vanilla

Your saved data is separate from the game's, so most mods only ever touch `Value` and can skip this section. You need it if your mod changes game objects in a way vanilla can't handle once your mod is gone: extra slots, added components, unknown IDs. Take those changes out while the game saves, with `HoldOut`:

```csharp
_entry.Saving += OnSaving;

private void OnSaving(MyData data)
{
    foreach (ExtraSlot slot in _slots)
    {
        _entry.HoldOut.TryTakeOutTogether(
            $"extra slot {slot.Id}",
            () =>
            {
                _entry.HoldOut.TakeOut(
                    () => RemoveWorker(slot),
                    () => PutWorkerBack(slot)
                );
                _entry.HoldOut.TakeOut(
                    () => RemovePermission(slot),
                    () => PutPermissionBack(slot)
                );
            }
        );
    }
}
```

- **You never put anything back yourself.** SaveData does, newest change first, right after the game serialized and before `Saved`, also when your handler, another mod, or the save fails.
- `TakeOut(takeOut, putBack)` makes one change. If `takeOut` throws, `putBack` runs at once, so write it to cope with a change that only came out partly.
- `TryTakeOutTogether(what, takeOuts)` is for changes that only make sense together: they come out completely or not at all. On false, the save still contains `what`; the player gets a warning that names it and a copy of the town from before. To take it out another way instead, call `PutBack()` first and start over.
- `HoldOut` only works inside `Saving` and throws elsewhere. Everything runs inside the game's save call with the simulation paused, so change data only and don't run game logic.
- **Check `SaveDataApi.CanHoldOut` before you add such changes to a town.** It is false when a game update broke the save hook. `Saving` never runs then, so whatever you add ends up in the save. It is set before your plugin loads and doesn't change.

Leftovers that are ordinary game data, like an overfull crate, may stay in the save; tell players in your README. Anything vanilla can't load has to come out, such as an unknown ID or a worker in a slot it doesn't have.

## Adding props to the game

A **prop** is a kind of thing players can build. The game's class for it is `PropActorType`, and one that stands in the town is an `Actor`. `RegisterProp` adds a prop of your own to the same lists as the game's benches, lamps, and belts. The game then does the rest. It offers the prop in the build menu, places, moves, turns, and deletes it, and takes the money, all as for its own.

SaveData does the two things the game can't do for a prop it didn't ship with:

- **Saves.** Placed ones are taken out while the game saves and stored next to the save. They are created again when the town loads.
- **Online co-op.** Host and guests agree on the props both have. Guests without your mod never hear of them, because the game can't load an actor of a type it doesn't know.

Most mods should use [CustomPlaceablesApi](../../andyruwruw.CustomPlaceablesApi/documentation/CUSTOM_PLACEABLES_API.md) instead. It has everything you need to fill in a `PropActorType`: pictures, models, menus, materials, and unlocks. It calls `RegisterProp` itself, so don't call it as well.

Without it, change a copy of one of the game's props:

```csharp
private ModdedProp _statue;

public override void Load()
{
    _statue = SaveDataApi.RegisterProp(
        Guid,
        "statue",
        CreateStatue
    );
}

private static PropActorType CreateStatue()
{
    PropActorType bench = Resources.FindObjectsOfTypeAll(Il2CppType.Of<PropActorType>())
        .Select(found => found.Cast<PropActorType>())
        .First(prop => prop.name == "NameOfTheBench");
    PropActorType statue = UnityEngine.Object.Instantiate(bench);
    statue.m_placementCost = 500;
    return statue;
}
```

`CreateStatue` runs once, when the game has loaded its assets. If it throws, or returns one of the game's own props instead of a copy, your prop is missing until the game restarts, and the ones players placed stay stored.

The prop doesn't exist yet in `Load`, so `RegisterProp` returns a `ModdedProp` that leads you to it:

| Member | Meaning |
|---|---|
| `Type` | Your `PropActorType`. Use it wherever the game takes one. Null until the game has loaded its assets. |
| `CanBePlaced` | True when it works in the running town. For a guest that needs a host who has it too. |
| `IsUnlocked` | Whether the build menu of the running town offers it. The game's save has a list of these, and SaveData keeps your prop out of it, so set it in every town, also as a guest. True has no limit. |
| `UnlockUpTo(quantity)` | Offers it with a limit on how many can stand in the town at once. The game counts them and shows how many are left. Set it in every town too, and again to change the number. Needs SaveData 1.1.0. |
| `ActorIdChanged` | Raised with the old and the new ID when a placed one could not keep its [actor ID](#storing-something-about-an-actor). |
| `ModId`, `Id` | What you registered it with. Never change them, or placed ones stop showing. |

### Working with placed props

Use the game's own methods and events, the same ones you would use for a vanilla prop:

| You want to | Use |
|---|---|
| Find all placed ones | `ActorManager.Instance.GetActorsOfType(_statue.Type, ref found)` |
| Know when one is placed, moved to another parent, or deleted | `ActorManager.Instance.OnActorCreated`, `OnParentChanged`, `OnActorDestroying`, `OnActorDestroyed`, with `AddListener` |
| Know where one stands | `PositionModule.Component.TryGetGridPosition(actor.Id, out cell, out level)` |
| Place one from code | `ActorManager.Instance.CreateActorWithPosition(_statue.Type, ...)`, on the host |
| Check what an actor is | `actor.ActorType == _statue.Type` |

When a town loads, your props are created right after your `Loaded` handler, not before it. Each one raises `OnActorCreated`, so listening to that event covers both loaded and newly placed ones. Mods that add no props get `Loaded` after that and find yours in the town. Two mods that both add props can't rely on finding each other's in `Loaded`, and props on a level that isn't loaded yet come later, so listen to the event for those.

### Storing something about an actor

Use the actor ID as the key in your own saved data:

```csharp
public sealed class LampData
{
    public Dictionary<int, string> ColorById { get; set; } = new();
}
```

An actor keeps its ID when it is moved, turned, or loaded, like the game's own. There is one exception: a town that was played without SaveData for a while may have given the ID to something else. The actor then gets a new ID, and `ActorIdChanged` tells you:

```csharp
private void OnActorIdChanged(
    int before,
    int after
)
{
    if (_lamps.Value.ColorById.Remove(
        before,
        out string color
    ))
    {
        _lamps.Value.ColorById[after] = color;
    }
}
```

Remove the key when the actor is deleted.

What the game itself stores about an actor is kept for you: the items in its storage or docked on it, the decor players put on it, its paint, a half-finished construction site with its delivered materials, its look, and the actors that are part of it. Items and decor keep their own actor IDs by the same rule. A part that a new version of your prop no longer has is not created again, and the log says so. Residents and vehicles that happen to be on it are not part of it. They stay in the game's save.

### Good to know

- Register in `Load`. Once the game has loaded its assets, `RegisterProp` throws.
- `RegisterProp` also throws for a missing ID or one you already used. When a game update broke this part, it only logs a warning, and `Type` stays null.
- If your mod is missing, its props are not in the town. They stay stored and return with your mod.
- A save made without `CanHoldOut` would contain your props, and vanilla could not load it. SaveData therefore adds none at all when it is false.
- Parts of a placed prop (actors with yours as their parent) and the items in it normally keep their IDs too, but `ActorIdChanged` is only for the prop itself. Find parts through `actor.Children` instead of storing their IDs.

## Online co-op

The town belongs to the host's save, so only the host's game stores mod data. Your mod runs on guests too, where it gets:

| | Host | Guest |
|---|---|---|
| `World` | `SaveFile` or `NewGame` | `MultiplayerJoin` |
| `Value` | The town's data | A fresh default. Changes are never stored. |
| `Loaded` | Raised with the town's data | Raised with the default |
| `Saving`, `HoldOut`, `Saved` | At every save | The same if the game saves there, but nothing is stored |
| Your props | As the game's own | As the game's own, when they have SaveData and your mod. Guests with the game's permission to build can place, move, and delete them. |

- **A guest's default is not the town's data.** Check that `World` is `WorldLoadKind.MultiplayerJoin` before you act on it or show it.
- **SaveData doesn't send your data to guests,** only the placed props themselves. If guests need more, [send it through a channel](#messages-between-host-and-guests).
- **Guests without the mods can still join.** They get one chat message. They don't see props of mods, and can walk through them. They don't see items in or on those props either, until somebody takes them out.
- **Only props that both have are shared.** A guest can't see one they don't have, and can't place one the host doesn't have. Register the same props on every computer, whatever your settings say.
- Host and guest should have the same version of your mod. If a prop has another size there, it covers other cells than on the host.

A guest who may manage the town can press IMPORT THIS TOWN in the pause menu and gets the host's town, as last saved, as a new town of their own. Your mod's data comes along, so on that machine:

- The next `Loaded` for that town has the host's data, with `World` = `SaveFile`. Don't keep anything in it that only makes sense on one machine or for one account, such as a Steam ID to recognise the owner.
- The new owner may not have your mod. That is the same as removing it: the data is kept, and what you held out of the save is not in the town.

Online co-op has not been tested in the game yet.

### Messages between host and guests

`SaveDataApi.OpenChannel` gives your mod a channel to the other computers in an online game that have it too. It needs version 1.1.0 on every computer, so ask for `">=1.1.0"` in your `BepInDependency`.

```csharp
private CoopChannel _channel;

public override void Load()
{
    _channel = SaveDataApi.OpenChannel(Guid);
    _channel.GuestJoined += OnGuestJoined;
    _channel.ReceivedFromGuest += OnAsked;
    _channel.ReceivedFromHost += OnTold;
    _channel.Disconnected += OnDisconnected;
}

private void OnHarvest()
{
    _farm.Value.Harvests++;
    _channel.SendToGuests(BitConverter.GetBytes(_farm.Value.Harvests));
}
```

| On the host | |
|---|---|
| `GuestJoined` (`Action<CoopGuest>`) | A guest who has your mod is in the town. Send them everything they need to know. |
| `GuestLeft` (`Action<CoopGuest>`) | They are gone. |
| `ReceivedFromGuest` (`Action<CoopGuest, byte[]>`) | A guest has sent you a message. |
| `Guests` | The guests who have your mod. One is a computer, and can have several players on it. |
| `Send(guest, data)`, `SendToGuests(data)` | Sends a message to one of them, or to all. |

| On a guest | |
|---|---|
| `Connected`, `Disconnected` (`Action`) | The host has your mod too, and the online game is over. |
| `ReceivedFromHost` (`Action<byte[]>`) | The host has sent you a message. |
| `IsConnected` | True in between. |
| `SendToHost(data)` | Sends the host a message. Does nothing while `IsConnected` is false. |

- Messages arrive complete and in the order you sent them, on the main thread. One has at most `CoopChannel.MaxLength` bytes (32 KB). `Send` throws for a longer one, so split it.
- Put a version number at the start of your messages. Host and guest can have different versions of your mod.
- **Don't believe a guest.** Check on the host that they may do what they ask for. When a message names a player, `guest.HasPlayer(playerId)` tells whether that player is on their computer, and `PlayerPermissionSO.HasPermission` what the host lets them do.
- A guest can connect again without leaving the town. You get `GuestLeft` and `GuestJoined` then, or `Disconnected` and `Connected` on the guest, so start over there.
- The channel is there while `SHARE OBJECTS ONLINE` is on for both, and any mod has added a prop to the host's game. Without one, SaveData has nothing to tell guests about and stays silent.
- An error in one of your handlers is logged with your mod's ID and stops nothing else.

## Settings players see

Pause menu > MODS > SAVEDATA MOD (stored in `BepInEx/config/andyruwruw.gogotown.savedata.cfg`):

| Setting | Default | Effect |
|---|---|---|
| SAVE BACKUPS PER TOWN | 10 | Copies each save you load, with its mod data, to `ModSaveBackups/<Town>/`. 0 to 50 per town, 0 = off. |
| READABLE FILES | off | Writes the files indented for reading or editing by hand. |
| CLEAN UP LEFTOVER FILES | on | At startup, deletes companion files whose save is gone and leftovers from interrupted writes. |
| DETAILED LOGGING | off | Logs each mod's data size at every save and load, upgrades, backup writes, and what is sent to guests. |
| `WarnAboveKilobytes`, only in the config file | 256 | For mod authors: warns once per session when one mod stores more per save. 0 = off. |
| SHARE OBJECTS ONLINE | on | Host: guests with the same mods see and can build objects from mods. Guest: the same for the host's. |
| LET GUESTS IMPORT TOWN | on | Host: guests who may manage the town can save it as their own. |

## Where the data lives

```
Saves/<Town>/DWC_Save_3.sav          the game's save, untouched
Saves/<Town>/DWC_Save_3.mods.dsv     every mod's data for that save (Steam Cloud syncs *.dsv)
BepInEx/config/andyruwruw.gogotown.savedata/backups/<Town>/DWC_Save_3.json    the same contents, only while the companion file can't be written
ModSaveBackups/<Town>/<time>_DWC_Save_3_<id>.sav.bak           copy of a whole save (next to Saves), with its .mods.dsv.bak
BepInEx/config/andyruwruw.gogotown.savedata/unreadable/<id>/...              data a mod could not read
BepInEx/config/andyruwruw.gogotown.savedata/unreadable/mod-data-file_...     mod data files that are damaged or lost their save
```

Every save has one companion file. It names the SaveData version that wrote it and has one block per mod, with your plugin GUID, the version of your mod that saved the data, and the data by key (`""` is your main data, opened without a key):

```json
{ "ModId": "you.gogotown.farmstand", "ModVersion": "1.2.0", "Data": { "": { "SaveDataEntry": 1, "Version": 2, "Value": { } } } }
```

`ModVersion` comes from your `[BepInPlugin]` attribute, so open your saved data with your plugin GUID. `Version` next to the data is your data version from `SaveDataOptions`. The file holds the newest save of its slot, plus the one still on disk in case the game's write fails, matched by a hash of the save's header. Deleting a save in game deletes its companion file. Saves from SaveData builds that appended data to the `.sav` file still load.

## Troubleshooting

| Log line | Meaning |
|---|---|
| `Saved data opened: <id>` | `Open` worked. |
| `Loading DWC_Save_3.sav: mod data for N mods (from companion file)` | What was found for the save being loaded. |
| `Stored mod data for N mods in DWC_Save_3.mods.dsv.` | A save wrote the companion file. |
| `This town has data from mods that are not loaded: <id> <version>` | Those mods are missing or failed to start. Their data is kept. |
| `<id> is not the GUID of a loaded plugin, ...` | Open your saved data with your plugin GUID, or the file can't name your mod's version. |
| `DWC_Save_3.sav may contain changes from <id> (<what>) that could not be taken out` | That mod's `Saving` handler threw, or `TryTakeOutTogether` returned false. Keep the mod installed while using this save. The line says where a copy from before is. |
| `<id>: could not take <what> out of this save: ...` | Why the line above appears. |
| `<id>: could not put a change back after saving: ...` | A `putBack` action threw. The save is fine; the running town is missing that change. |
| `Save hook unavailable: ...` | This version of the game broke the save hook. `CanHoldOut` is false and no mod data is stored. |
| `Backed up DWC_Save_3.sav to ...` | The copy made when a town loads. |
| `<id>/<prop> could not be added to the game: ...` | Your function threw, or returned no copy. The line says which. Placed ones stay stored. |
| `<id>/<prop> at (4, 5) could not be created. ...` | The game refused or failed. It stays stored and is tried again the next time the town loads. |
| `<id>/<prop> could not be turned the way it stood. ...`, `... could not get its look back. ...`, `... could not get back what it held. ...` | It is in the town, but without that. |
| `<id> failed to take in the new ID of <prop>. ...` | Your `ActorIdChanged` handler threw. |
| `<id>: <prop> (812) could not be stored, ...` | Reading its state failed. It is still kept out of the game's save, so it is missing when that save is loaded. |
| `<prop>: <component> could not be restored, ...` | It is in the town, but that part of its state starts fresh. |
| `<prop>: it no longer has a part of type <type>, ...` | A new version of your prop has fewer parts. |
| `<prop>: decor of type <type> could not be put back in its place, ...`, `An item or decor of type <type> could not be created, ...` | The prop has no place for it any more, or the game refused. |
| `Mods can't add props to this version of the game. ...`, `<id>/<prop> can't be placed with this version of the game. ...` | A game update broke that part. Placed props stay in the mod data. |
| `<id> has data that can't be stored; ...` | Only that mod's data stays at what it stored last; every other mod's data is saved. |
| `DWC_Save_3.mods.dsv is damaged or from a newer SaveData version, ...` | No backup matched. The line says where the file was copied. |
| `DWC_Save_3.mods.dsv still can't be opened ...` | Another program holds the file. Close it and load the save again before saving. |
| `Could not write DWC_Save_3.mods.dsv (...); trying again every second. ...` | Another program holds the file. The line says whether the data is kept under `BepInEx/config` meanwhile; `Stored mod data ...` follows once it works. |
| `Mod data is not stored with DWC_Save_3.sav: ...` | The running town's stored data is unknown, so nothing was overwritten, or it is another player's town. The line says which. |
| `<id>: Stored data could not be read as T: ...` | `Value` started from its default; the original is kept (path in the line). |
| `<id> stores N KB per save, more than the ... warning size.` | Your data is large; trim it. |
| `<id>: ... is already open; the options passed now are ignored.` | `Fetch`/`Write` ran before `Open` with options; open first. |

In online co-op:

| Log line | Meaning |
|---|---|
| `Connected to the host's SaveData. Both have 3 of the host's 5 props from mods.` | Guest: the connection works. If the numbers differ, a mod is missing here or has another version. |
| `The host did not answer, ...` | Guest: the host greeted but sent nothing. Objects from mods are not shown until the next join. |
| `The host has another version of SaveData ...`, `A guest has another version of SaveData ...` | Update SaveData on both sides. |
| `Chat is not available, ...` | Host: guests are told about objects and importing through one chat message. They are told as soon as chat works. |
| `Sharing objects from mods and towns with other players failed and is off for this session. ...` | The line says why, for example a message number another mod uses. Nothing else is affected. |
| `Sharing objects from mods and towns in online co-op does not work with this version of the game. ...`, `In online co-op, objects in another player's town are not shown, and it can't be imported.`, `The IMPORT THIS TOWN button is not available. ...` | A game update broke that part. |
| `Importing the host's town.`, `A guest imports this town (N KB).` | Guest and host: an import started. |
| `The host's town is now yours too, in the folder <name>.` | Guest: done. It is a new folder under `Saves`. |
| `The new town <name> shows up after restarting the game. ...` | Guest: the town is there, but it could not be added to the game's list. |
| `This town can't be imported. ...` | Guest: the host has no SaveData, turned the setting off, or did not let you manage the town. |
| `The host did not send its town: <why>.`, `A guest wanted to import this town and could not: <why>.` | `NotAllowed`: the setting or the permission. `NotSaved`: there is no complete save yet. `Failed`: the host's log says why. |
| `The host stopped sending its town. Nothing was saved.`, `The host's town arrived damaged. Nothing was saved.` | Press the button again. |
| `Could not add the IMPORT THIS TOWN button: ...` | A game update changed the pause menu. Nothing else is affected. |

## API reference

`SaveDataApi` (static):

| Member | Use |
|---|---|
| `Guid` | SaveData's plugin GUID, for `[BepInDependency]`. |
| `IsAvailable` | True once SaveData loaded. |
| `CanHoldOut` | True when `HoldOut` works in this version of the game. |
| `Open<T>(modId, key = null, options = null)` | Opens your mod's typed saved data, or returns it when it is already open. Throws for an empty ID, a type clash, `Version < 1`, or a type that can't be stored. |
| `Fetch<T>(modId, key = null)` | The current value, never null. |
| `TryFetch<T>(modId, out T value, key = null)` | The current value; false when the save had no data for it. |
| `Write<T>(modId, value, key = null)` | Replaces the current value. |
| `Close(modId, key = null)` | Closes your saved data; saves drop it, also in towns loaded later, until you open it again or the game restarts. Don't call it from `Unload` if the data should stay. |
| `RegisterProp(modId, id, create)` | Adds a `PropActorType` to the game and returns its [`ModdedProp`](#adding-props-to-the-game). Throws for a missing or used ID, and once the game has loaded its assets. |

`SaveDataEntry<T>`, your mod's typed saved data:

| Member | Use |
|---|---|
| `Value` | The current world's data. Never null; setting null resets it. |
| `HasSavedData` | True when `Value` came from the loaded save. |
| `World` | `SaveFile`, `NewGame`, `MultiplayerJoin`, or null before the first world and while another one is loading. |
| `LastError` | The newest `SaveDataError` of the last load or save, or null when it worked. |
| `ModId`, `Key`, `Id` | Who owns it and the ID it is stored under. |
| `Reset()` | Replaces `Value` with a default. |
| `Loaded` (`Action<T>`) | A world started; replays for late subscribers. |
| `Saving` (`Action<T>`) | The game is about to save. |
| `Saved` (`Action`) | The game finished serializing, and held-out changes are back. |
| `LoadFailed`, `SaveFailed` (`Action<SaveDataError>`) | Something went wrong with your data ([list](#handling-errors-in-your-mod)). |
| `HoldOut` (`SaveHoldOut`) | Inside `Saving`: `TakeOut(takeOut, putBack)`, `TryTakeOutTogether(what, takeOuts)`, `PutBack()`, `Count`. |

`SaveDataError`: `Problem` (`SaveDataProblem`), `Message`, `Exception`.

`SaveDataOptions<T>`, all optional: `Version` (default 1), `Upgrade` (`Func<int, JsonNode, JsonNode>`), `CreateDefault` (`Func<T>`).

`CoopChannel`, from `SaveDataApi.OpenChannel(modId)`: [Messages between host and guests](#messages-between-host-and-guests). Opening it again returns the same one.

All members are main thread only. On guests in online co-op: [Online co-op](#online-co-op).
