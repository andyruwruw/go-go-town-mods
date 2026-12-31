<p align="center">
<img width="800px" src="https://raw.githubusercontent.com/andyruwruw/go-go-town-mods/refs/heads/main/andyruwruw.SaveData/media/save-data-banner.jpg" />
</p>

SaveData is a shared helper that other Go-Go Town mods can use to store data and add custom placeable objects to a town.

Everything is kept in a separate file next to the save, so the town still loads if a mod breaks or is removed. It handles saving, loading, and showing custom objects to other players in online co-op. 

- [Installation](#installation)
- [Features](#features)
    - [Per-save mod data](#per-save-mod-data)
    - [Modded placed objects](#modded-placed-objects)
    - [Taking changes out of vanilla saves](#taking-changes-out-of-vanilla-saves)
    - [Importing a town](#importing-a-town)
- [Usage](#usage)
- [Mod Authors](#mod-authors)

# Installation

Install [BepInEx 6 Mod Loader for GGT](https://www.nexusmods.com/gogotown/mods/2) and [Mod Menu for GGT](https://www.nexusmods.com/gogotown/mods/3), following their instructions.

Download the `SaveData` from Nexus Mods, and place the folder in your BepInEx.

# Features

### Per-save mod data

Mods use `SaveDataApi.Open<T>` to say what they want to store. SaveData loads it with the town and writes it whenever the game saves.

The data goes in a file next to the save, called `<save>.mods.dsv`. All mods share that file, but each one has its own section with its ID and version. The game ignores the file, and Steam Cloud should sync it along with the save.

If a mod is removed, its data stays in the file and gets used again if the mod comes back. If one mod fails to save its data, the others still save theirs.

The game's own save only remembers which modded objects you've already looked at, so they aren't marked as new every time you load. The game ignores that when the mod is gone.

### Modded placed objects

Mods use `SaveDataApi.RegisterProp` to add new kinds of objects to the game. To the game they are the same as its own, so building, moving, and deleting them works as usual.

SaveData remembers where each object stands and puts it back when the town loads. The objects are kept out of the game's own save.

It doesn't make the objects or put them in a menu. Mods can do that on their own, or use [CustomPlaceablesApi](../andyruwruw.CustomPlaceablesApi/README.md), which adds objects to the build menu with icons, prices, materials, and unlocks.

In online co-op, guests see and can build them if they have SaveData and the mod the object comes from. Guests without the mod can still join, but don't see them.

### Taking changes out of vanilla saves

Some mods change the game in ways it can't load without them, such as extra worker slots. If those changes ended up in the save, removing the mod could break the town.

Those mods use `HoldOut` to take their changes out right before the game saves. SaveData puts them back right after.

### Importing a town

In online co-op, a guest can save the host's town as a new town of their own, using a button in the pause menu. It works for guests who are allowed to manage the town, such as a Vice-Mayor.

The guest gets a copy of the town as the host last saved it, including mod data. The host's town and the guest's other towns don't change.

# Usage

To import a town, host and guest both need SaveData. The host makes the guest a Vice-Mayor and saves. The guest joins, opens the pause menu, and presses IMPORT THIS TOWN.

Settings are in the pause menu under `MODS` > `SAVEDATA MOD`

| Setting | Default | What it does |
|---|---|---|
| SAVE BACKUPS PER TOWN | 10 | How many backups to keep for each town. One is made each time the town loads. 0 turns them off. |
| READABLE FILES | Off | Formats the mod data files so they're easier to read. |
| CLEAN UP LEFTOVER FILES | On | Deletes mod data files when their save no longer exists. Runs when the game starts. |
| DETAILED LOGGING | Off | Writes more to `BepInEx\LogOutput.log`, which helps with finding problems. |
| SHARE OBJECTS ONLINE | On | Lets guests with the same mods see and build objects from mods. |
| LET GUESTS IMPORT TOWN | On | Lets guests who can manage your town save a copy of it. |

# Mod Authors

## 1. Reference SaveData

Reference `andyruwruw.SaveData.dll` with `<Private>false</Private>`. Then declare the dependency, so `SaveData` loads first:

```csharp
[BepInDependency(SaveDataApi.Guid, ">=1.0.0")]
```

## 2. Store data

```csharp
public sealed class FarmData
{
    public int Harvests { get; set; }
    public List<int> PlotIds { get; set; } = new();
}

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

private void OnHarvest()
{
    _farm.Value.Harvests++;
}
```

## 3. Add an object players can build

You provide the `PropActorType`, the game's class for things you can build, and the game does the rest. `SaveData` saves what players place and puts it back when the town loads.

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
```

`CreateStatue` returns a `PropActorType`, usually a changed copy of one of the game's. What players place is an ordinary `Actor`, so you find it and follow it with the game's own `ActorManager`.

Filling in a `PropActorType` yourself is a lot of work. [CustomPlaceablesApi](../andyruwruw.CustomPlaceablesApi/documentation/CUSTOM_PLACEABLES_API.md) helps with the icon, the model, the menu, and the price.

## 4. Take out what vanilla can't load.

Subscribe to `Saving`, and give `TakeOut` one method that removes your change and one that puts it back.

```csharp
private void OnSaving(FarmData farm)
{
    _farm.HoldOut.TakeOut(
        RemoveExtraPlots,
        PutExtraPlotsBack
    );
}
```

Check `SaveDataApi.CanHoldOut` before you make changes like this. If it's false, SaveData can't take them out, and they would end up in the save.

## 5. Tell guests what happens

In online co-op, your mod runs on the computers of host and guests, but only the host has the town's data. A channel carries your own messages between the two.

```csharp
private CoopChannel _channel;

public override void Load()
{
    _channel = SaveDataApi.OpenChannel(Guid);
    _channel.GuestJoined += OnGuestJoined;
    _channel.ReceivedFromHost += OnReceived;
}

private void OnGuestJoined(CoopGuest guest)
{
    _channel.Send(
        guest,
        JsonSerializer.SerializeToUtf8Bytes(_farm.Value)
    );
}
```

Players without your mod never get any of it. `OpenChannel` needs version 1.1.0, so ask for `">=1.1.0"` in your `BepInDependency`. More in the [API guide](documentation/SAVEDATA_API.md#messages-between-host-and-guests).
