<p align="center">
<img width="800px" src="https://raw.githubusercontent.com/andyruwruw/go-go-town-mods/refs/heads/main/andyruwruw.CustomPlaceablesApi/media/custom-placeables-api-banner.jpg" />
</p>

CustomPlaceablesApi is a shared helper that other Go-Go Town mods can use to add their own objects to the build menu.

It handles menus, icons, models, prices, materials, and unlocks. On its own it adds nothing. Placed objects are kept by [SaveData](../andyruwruw.SaveData) in a separate file next to the save, so the town still loads if a mod breaks or is removed.

- [Installation](#installation)
- [Features](#features)
    - [Objects in the build menu](#objects-in-the-build-menu)
    - [Prices and materials](#prices-and-materials)
    - [Unlocks](#unlocks)
    - [Online co-op](#online-co-op)
- [Usage](#usage)
- [Mod Authors](#mod-authors)

# Installation

Install the following first:

- [BepInEx 6 Mod Loader for GGT](https://www.nexusmods.com/gogotown/mods/2)
- [LaernuTrades.GGTModMenu](https://www.nexusmods.com/gogotown/mods/3)
- [andyruwruw.SaveData](https://www.nexusmods.com/gogotown/mods/11) 1.1.0 or newer

Then download andyruwruw.CustomPlaceablesApi. Close the game, then extract the BepInEx folder from the zip into the Go-Go Town! game folder and let Windows merge the folders.

# Features

### Objects in the build menu

Mods use `CustomPlaceablesApi.RegisterProp` to add an object players can build. To the game it's the same as its own, so placing, moving, turning, and deleting it works as usual.

Each mod decides where its objects go. They can be in one of the game's menus, or in a menu or group the mod makes. An object can also come in several looks, which players switch between with the game's own controls.

If one mod's object fails to load, the objects of other mods still work.

### Prices and materials

Objects can cost coins, materials, or both. Deleting one gives back the same share as deleting one of the game's own buildings.

If an object needs materials, placing it puts up a construction site. The materials get delivered first, and then it's built.

### Unlocks

Players can build an object from the start, or unlock it with a package they buy for EGO in the Tech app. Mods can also use their own rule, such as finishing a quest or reaching a town level. In a sandbox town, everything in a package is already unlocked.

A package can give you a number of an object, such as 4 benches. The build menu shows how many you have left, and deleting one gives you its spot back. If the mod offers more, you buy them with EGO in the Rebuy tab of the Tech app, or right in the build menu when you run out.

Packages and rebuys are kept out of the game's own save. If a mod is removed, `SaveData` remembers what the town bought, and it's still unlocked if the mod comes back.

### Online co-op

Guests see and can build the objects if they have the same mods. Guests without them can still join, but don't see the objects and can walk through them. Guests also see how many of an object are left, and can buy more if the host lets them spend EGO.

# Usage

Objects from your mods show up in the build menu, and you build them like anything else.

Settings are in the pause menu under `MODS` > `CUSTOM PLACEABLES API`

| Setting | Default | What it does |
|---|---|---|
| MODDED OBJECTS TAB | Off | Adds a menu with the objects from all your mods. It appears once you've unlocked something in it. |

Turn it on if you can't find an object. If its mod didn't pick a menu, it's only in there.

# Mod Authors

These are the basics. [CUSTOM_PLACEABLES_API.md](documentation/CUSTOM_PLACEABLES_API.md) has everything else, such as menus of your own, several looks, and what the log lines mean.

## 1. Reference CustomPlaceablesApi

Reference `andyruwruw.CustomPlaceablesApi.dll` and `andyruwruw.SaveData.dll` with `<Private>false</Private>`. You also need `Unity.Addressables.dll` from the game's `BepInEx\interop` folder. Then declare the dependency, so both mods load first:

```csharp
[BepInDependency(CustomPlaceablesApi.Guid, ">=1.0.0")]
```

The examples below use these:

```csharp
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Recipes;
using Core.TechTree;
using Core.TechTree.Package;
using GoGoTownMods.CustomPlaceables;
using GoGoTownMods.SaveData;
using UnityEngine;
```

## 2. Add an object

Register it in `Load`, with a function that makes it. The function runs once, after the game has loaded its assets.

```csharp
private ModdedProp _statue;

public override void Load()
{
    _statue = CustomPlaceablesApi.RegisterProp(
        Guid,
        "statue",
        CreateStatue
    );
}

private static PropActorType CreateStatue()
{
    PropActorType statue = CustomPlaceablesApi.CreateProp();
    statue.m_displayName = CustomPlaceablesApi.Text("STATUE");
    statue.m_inventoryCategory = CustomPlaceablesApi.FindInventoryCategory("InventoryCategorySO_Build_Props");
    statue.PropCategory = CustomPlaceablesApi.FindPropCategory("Statues");
    statue.m_placementCost = 500;
    statue.GetModule<IconModule>().m_iconSprite = CustomPlaceablesApi.Icon(LoadStatueIcon());
    statue.GetModule<VisualModule>().VisualModeType = new VisualModule.VisualModeSingle
    {
        Visual = CustomPlaceablesApi.Model(MakeStatue),
    };
    CustomPlaceablesApi.SetFootprint(
        statue,
        2,
        1,
        true
    );
    return statue;
}
```

`LoadStatueIcon` and `MakeStatue` are yours. One returns a `Sprite`, the other a new `GameObject` each time it's called. The guide has [an example of both](documentation/CUSTOM_PLACEABLES_API.md#pictures-and-models).

`CreateProp` gives you a copy of a simple object from the game, so only the model is required. Saves refer to the ID, `"statue"` here, so never change it.

## 3. Ask for materials

Use the names of the game's own items. If a name is wrong, the log lists all of them.

```csharp
private static void AddMaterials(PropActorType statue)
{
    statue.m_constructionCost = new[]
    {
        new Recipe.Ingredient
        {
            Item = CustomPlaceablesApi.Find<ItemActorType>("ActorType_Item_Stone"),
            Quantity = 10,
        },
    };
}
```

## 4. Sell it in the Tech app

Call this in `Load`, after `RegisterProp`. The number is the tier of the tech tree it's in, starting from 1.

```csharp
private void AddPackage()
{
    CustomPlaceablesApi.RegisterPackage(
        Guid,
        "garden",
        2,
        CreateGardenPackage
    );
}

private TechTreeSO.Package CreateGardenPackage()
{
    var contents = new Il2CppSystem.Collections.Generic.List<PackageContents>();
    contents.Add(new PackageContents_Prop { m_item = _statue.Type });
    return new TechTreeSO.Package
    {
        Name = CustomPlaceablesApi.Text("Garden Decorations"),
        Description = CustomPlaceablesApi.Text("Statues for your parks."),
        Contents = contents,
    };
}
```

If you don't set an `EGOCost`, it gets the usual price for its tier.

Players can place as many statues as they like. For a limit, set `m_quantity` next to `m_item`, and use `SetRebuy` in `Load` to sell more. This gives 2 per purchase, for 20 EGO at first, 10 more each time, and never over 120:

```csharp
CustomPlaceablesApi.SetRebuy(
    _statue,
    2,
    20,
    10,
    120
);
```

`SetRebuy` needs version 1.1.0, so ask for `">=1.1.0"` in your `BepInDependency`.
