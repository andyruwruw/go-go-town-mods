# CustomPlaceablesApi

CustomPlaceablesApi (`andyruwruw.CustomPlaceablesApi/`, GUID `andyruwruw.gogotown.customplaceablesapi`) adds things players can build, as if the game had shipped with them.

You make them from the same classes as the game does, and they go into the same lists. From then on everything is the game's own code: the build menu, placing, moving, turning, looks, prices, refunds, and construction sites.

There are no classes to learn besides the game's:

| The game's class | What it is |
|---|---|
| `PropActorType` | A **prop**: a kind of thing players can build, such as a bench. |
| `Actor` | One that stands in the town. Its `ActorType` is the prop. |
| `InventoryCategorySO` | A menu in the build menu. A prop names its menu in `m_inventoryCategory`. |
| `ActorCategoryCollection_Props.Data` | A group in a menu. A prop names its group in `PropCategory`. |
| `Recipe.Ingredient` | A material and how many of it, for `m_constructionCost`. |
| `TechTreeSO.Package` | Something the Tech app sells for EGO. Its `Contents` are `PackageContents_Prop`s. |

Anything you know about the game's props also works for yours, and code you write for both needs no special case. [SaveData](../../andyruwruw.SaveData/documentation/SAVEDATA_API.md#adding-props-to-the-game) keeps the placed ones out of the game's save and brings them to guests in online co-op.

See `andyruwruw.CustomPlaceablesApi/Adapters/Api/CustomPlaceablesApi.cs`.

## Quick start

1. Reference both DLLs without shipping them. In this repo: `<UsesSaveData>true</UsesSaveData>` and `<UsesCustomPlaceablesApi>true</UsesCustomPlaceablesApi>` in your csproj. Elsewhere: reference `andyruwruw.SaveData.dll` and `andyruwruw.CustomPlaceablesApi.dll` with `<Private>false</Private>`. Either way also reference `Unity.Addressables.dll` from the game's `BepInEx/interop` folder, because `Icon` and `Model` return classes from it: `<Reference Include="$(BepInExDir)\interop\Unity.Addressables.dll" Private="false" />`.
2. Declare the dependency, so both load first:

```csharp
[BepInPlugin(Guid, Name, Version)]
[BepInDependency(CustomPlaceablesApi.Guid, ">=1.0.0")]
public sealed class Plugin : BasePlugin
```

3. Import the namespaces. The API is in `GoGoTownMods.CustomPlaceables`, `ModdedProp` in `GoGoTownMods.SaveData`, and the rest is the game's. These cover every example in this guide:

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Categories;
using Core.Recipes;
using Core.TechTree;
using Core.TechTree.Package;
using GoGoTownMods.CustomPlaceables;
using GoGoTownMods.SaveData;
using UnityEngine;
using UnityEngine.AddressableAssets;
```

4. Register the prop in `Load`, with a function that makes it:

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
    statue.m_displayDescription = CustomPlaceablesApi.Text("Looks good on a plaza.");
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

The function runs once, when the game has loaded its assets. The game's classes can't be used before that, so `Load` is too early for everything except registering.

`CreateProp` gives you a copy of a simple prop of the game, so everything you leave alone has a value that works. Only the model is required.

| Field of `PropActorType` | Meaning | When you leave it |
|---|---|---|
| `m_displayName`, `m_displayDescription` | The texts in the build menu and the Tech app. | The ID, `Added by a mod.` |
| `m_inventoryCategory`, `PropCategory` | The [menu and group](#menus-and-groups) it is in. | Only in the MODDED OBJECTS tab |
| `m_placementCost` | The price in coins. You can change it while the game runs. | 0, free |
| `m_constructionCost`, `m_constructionDuration` | [Materials](#materials) and how long building takes. | None: it stands at once |
| `m_CanDelete`, `m_canMove`, `m_canRotate` | What players can do with it. | True |
| `CanBeReplacedBy` | [Props that can be placed right over it](#props-that-need-each-other). | None |
| `IconModule.m_iconSprite` | Its [picture](#pictures-and-models). | The picture of its menu |
| `VisualModule.VisualModeType` | Its [model](#pictures-and-models), or several. | Required |
| `FootprintModule` | The cells it covers and blocks. `SetFootprint` fills it in. | One cell that doesn't block the way |

Every other field works as well, such as `TerrainRules` or `m_canOnlyPlaceInStartingLevel`, and `AddModule` adds what else the game's props can do.

To start from a certain prop instead, copy it. It then keeps everything it has, such as its storage:

```csharp
private static PropActorType CreateBigCrate()
{
    PropActorType crate = UnityEngine.Object.Instantiate(CustomPlaceablesApi.Find<PropActorType>("ActorType_Prop_StorageLarge"));
    crate.m_displayName = CustomPlaceablesApi.Text("BIG CRATE");
    return crate;
}
```

`RegisterProp` returns SaveData's [`ModdedProp`](../../andyruwruw.SaveData/documentation/SAVEDATA_API.md#adding-props-to-the-game). Its `Type` is your `PropActorType`, null until the game has loaded its assets.

## Menus and groups

The game has one menu for props, `InventoryCategorySO_Build_Props`, with a tree of groups in it. To put a prop there, use `FindInventoryCategory` with that name, and `FindPropCategory` for the group. For a menu or group of your own, use `CreateInventoryCategory` and `AddPropCategory`:

```csharp
private static PropActorType CreateGrabber()
{
    InventoryCategorySO belts = CustomPlaceablesApi.CreateInventoryCategory(
        Guid,
        "belts"
    );
    belts.Title = CustomPlaceablesApi.Text("CONVEYOR BELTS");
    belts.Description = CustomPlaceablesApi.Text("Move things without a courier.");

    PropActorType grabber = CustomPlaceablesApi.CreateProp();
    grabber.m_inventoryCategory = belts;
    grabber.PropCategory = CustomPlaceablesApi.AddPropCategory(
        Guid,
        "grabbers",
        new ActorCategoryCollection_Props.Data
        {
            DisplayName = CustomPlaceablesApi.Text("Grabbers"),
            CustomIcon = CustomPlaceablesApi.Icon(LoadGrabbersIcon()),
        }
    );
    return grabber;
}
```

- The same ID always gives the same menu or group, so each prop can ask for it. It is enough if the function of one of them fills in the title and the icon.
- For a group in a group, set `Parent` to what `AddPropCategory` or `FindPropCategory` returned. There is no limit to how deep they go.
- The game's names are those of its assets, not the titles players see. The log lists them when the game starts: `Menus for FindInventoryCategory: ...` and `Groups for FindPropCategory: ...`.
- The game's other menus, such as `InventoryCategorySO_Cosmetic`, are leftovers that it never shows. A prop in one of them is in the menu for props as well.
- A prop in your own menu is only there, not also in the game's.
- Your props come after the game's, in the order you register them. Your menus come after the game's menus, and are hidden while they have nothing to offer.
- Without an `Icon`, a menu shows the picture of its first prop.
- Players can turn on `MODDED OBJECTS TAB`, a menu with the props of all mods. It is off by default.

## Pictures and models

The game's fields hold references to its own files. `Icon` and `Model` make references to yours:

- **`Icon(sprite)`** is for every picture: `m_iconSprite` of a prop, `Icon` of a menu, `CustomIcon` of a group, `m_icon` of a look.
- **`Model(create)`** takes a function that returns a new `GameObject` every time, such as a copy of a prefab from your asset bundle. One unit is one cell, the origin is the middle of cell (0, 0) on the floor, and the front faces +Z. The game moves, turns, and removes it. For a model that moves, put your own injected component on it.

This makes the icon from a PNG file in your plugin's folder, and the model from `_mesh`, a `Mesh` of yours. It also needs `Unity.ResourceManager.dll` and `UnityEngine.ImageConversionModule.dll` from `BepInEx/interop`:

```csharp
private static Mesh _mesh;

private static Material _stone;

private static Sprite LoadStatueIcon()
{
    string file = Path.Combine(
        Paths.PluginPath,
        "you.Garden",
        "statue.png"
    );
    var picture = new Texture2D(
        2,
        2
    );
    ImageConversion.LoadImage(
        picture,
        File.ReadAllBytes(file)
    );
    return Sprite.Create(
        picture,
        new Rect(
            0f,
            0f,
            picture.width,
            picture.height
        ),
        new Vector2(
            0.5f,
            0.5f
        )
    );
}

private static GameObject MakeStatue()
{
    if (_stone == null)
    {
        Material lit = Addressables.LoadAssetAsync<Material>((Il2CppSystem.String)"Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat").WaitForCompletion();
        _stone = new Material(lit)
        {
            color = Color.gray,
            hideFlags = HideFlags.DontUnloadUnusedAsset,
        };
    }

    var statue = new GameObject("Statue");
    statue.AddComponent<MeshFilter>().sharedMesh = _mesh;
    statue.AddComponent<MeshRenderer>().sharedMaterial = _stone;
    return statue;
}
```

- **Material:** start with the game's `Lit.mat`, as above. `Shader.Find("Universal Render Pipeline/Lit")` finds nothing, because the game has that shader in its asset files, not in its program. `Sprites/Default` is found, but models with it are black.
- **What the shader can do:** a color and a texture (`mainTexture`). It was built without any extra options, so normal maps, emission, and transparency don't work with it.
- **Keeping things loaded:** loading a town unloads assets that only a mod uses. For a prefab, material, texture, or mesh you keep, set `hideFlags = HideFlags.DontUnloadUnusedAsset`. `Icon` does that for its sprite, and so does `RegisterPackage` for the `Icon` of a package.

For several looks, use the mode the game has for that. Players switch between them with the game's variant control:

```csharp
private static void AddLooks(PropActorType lamp)
{
    lamp.GetModule<VisualModule>().VisualModeType = new VisualModule.VisualModeSelectable
    {
        Visuals = new[]
        {
            new VisualModule.VisualModeSelectable.Data
            {
                Visual = CustomPlaceablesApi.Model(MakeRedLamp),
                m_icon = CustomPlaceablesApi.Icon(LoadRedIcon()),
            },
            new VisualModule.VisualModeSelectable.Data
            {
                Visual = CustomPlaceablesApi.Model(MakeBlueLamp),
                m_icon = CustomPlaceablesApi.Icon(LoadBlueIcon()),
            },
        },
    };
}
```

Never remove or reorder them later, because towns remember which one a placed prop has.

## Materials

With an `m_constructionCost`, placing the prop puts up a construction site, as for the game's own buildings. The materials are delivered, and then it is built:

```csharp
private static void AddMaterials(PropActorType fountain)
{
    fountain.m_constructionCost = new[]
    {
        new Recipe.Ingredient
        {
            Item = CustomPlaceablesApi.Find<ItemActorType>("ActorType_Item_Stone"),
            Quantity = 10,
        },
    };
}
```

`Find` takes the name of the game's asset. If there is none of that name, the log lists all names, and your prop is left out until you fix it. The construction site and, if you don't set `m_constructionDuration`, the time come from one of the game's props, if possible one of the same size.

## Unlocks

Players can build a prop from the start, unless it is in a package. The Tech app sells packages for EGO:

```csharp
public override void Load()
{
    _statue = CustomPlaceablesApi.RegisterProp(
        Guid,
        "statue",
        CreateStatue
    );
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
        Description = CustomPlaceablesApi.Text("Ponds and statues for your parks."),
        Contents = contents,
    };
}
```

- The number is the tier, from 1. The town has to reach it first. Past the last tier means the last one.
- An `EGOCost` of 0 becomes the median price of the game's packages in that tier. Without an `Icon`, it gets one of the game's.
- `Contents` can only be `PackageContents_Prop`s with props from `RegisterProp`.
- The function runs once, after all props are made.
- A sandbox town has no tech tree, and everything in a package is unlocked there. Test your packages in a normal town.

### Limits and rebuys

`m_quantity` of the `PackageContents_Prop` is how many of the prop the town may have. Leave it alone, or set it to -1, for no limit. If a prop is in several packages, their numbers add up, and one without a limit is enough for no limit.

`SetRebuy` sells more of it for EGO, the way the game sells its own again: in the Rebuy tab of the Tech app, and in the build menu once players have placed all they may have. This needs version 1.1.0, so ask for `">=1.1.0"` in your `BepInDependency`.

```csharp
public override void Load()
{
    _statue = CustomPlaceablesApi.RegisterProp(
        Guid,
        "statue",
        CreateStatue
    );
    CustomPlaceablesApi.RegisterPackage(
        Guid,
        "garden",
        2,
        CreateGardenPackage
    );
    CustomPlaceablesApi.SetRebuy(
        _statue,
        2,
        20,
        10,
        120
    );
}

private PackageContents_Prop CreateStatueContents()
{
    return new PackageContents_Prop
    {
        m_item = _statue.Type,
        m_quantity = 4,
    };
}
```

The package gives 4 statues. Each purchase after that adds 2, for 20 EGO the first time, 10 more each time, and never over 120.

- The limit is how many can stand in the town at once. Deleting one gives its place back. If more stand than the limit allows, because your mod lowered it, they stay.
- Coins and materials are still paid for each one that is placed.
- Call `SetRebuy` again any time to change the numbers, for example from a setting. The town remembers how often it bought, not how many it got, so a new amount also counts for earlier purchases.
- A prop that is in no package has no limit, so `SetRebuy` does nothing for it. The same goes for sandbox towns.
- With an `m_quantity` but no `SetRebuy`, nobody can get more.
- The game's save never contains these purchases.

For any other way of unlocking, give `RegisterProp` a function that says whether it is unlocked. It can check a quest, a town level, or your own saved data, and is asked again all the time. A prop that is also in a package needs both:

```csharp
private void AddFountain()
{
    CustomPlaceablesApi.RegisterProp(
        Guid,
        "fountain",
        CreateFountain,
        () => _town.Value.HasMetTheGardener
    );
}
```

The game's save never contains your packages. If a mod is removed, the EGO is spent, and the package is still bought when the mod comes back.

## Props that need each other

`PropsAdded` is raised once, when the props of all mods are in the game. Use it for what one prop needs another for, such as swapping one for a better one by building over it:

```csharp
private void LinkBelts()
{
    CustomPlaceablesApi.PropsAdded += () => _slowBelt.Type.CanBeReplacedBy = new[] { _fastBelt.Type };
}
```

`Type` is null for a prop that could not be added. The log says why.

## Reacting to placed props

Use the game's own events and methods. A placed prop is an `Actor` like any other:

```csharp
public sealed class BeltNetwork
{
    private readonly ModdedProp _belt;

    private readonly HashSet<int> _belts = new();

    public BeltNetwork(ModdedProp belt)
    {
        _belt = belt;
    }

    public void Listen(ActorManager actors)
    {
        actors.OnActorCreated.AddListener((Action<Actor>)OnCreated);
        actors.OnActorDestroying.AddListener((Action<int>)OnDestroying);
    }

    private void OnCreated(Actor actor)
    {
        if (actor.ActorType == _belt.Type)
        {
            _belts.Add(actor.Id);
        }
    }

    private void OnDestroying(int actorId)
    {
        _belts.Remove(actorId);
    }
}
```

- `OnActorCreated` is also raised for each actor when a town loads, right after your saved data's `Loaded` and before mods that add no props get theirs.
- While a prop is being built, the actor is a construction site of another type. Yours is created when it is done.
- Moving and turning keep the actor ID. Read the new place from `PositionModule` and `FootprintModule`.
- Store what is yours, such as the items on a belt, in your own saved data under the actor ID, and follow `ActorIdChanged`: [Storing something about an actor](../../andyruwruw.SaveData/documentation/SAVEDATA_API.md#storing-something-about-an-actor).

## Online co-op

Guests who have your mod see its props. If the game lets them build in the town, they can also place, move, and delete them, with the same messages as for the game's own. Guests without your mod don't see them and can walk through them.

- Register the same props on every computer. Only what both sides have can be used.
- What you do beyond the game's own code, such as moving items along a belt, you have to send to guests yourself. SaveData has [a channel](../../andyruwruw.SaveData/documentation/SAVEDATA_API.md#messages-between-host-and-guests) for that.
- The function that says whether a prop is unlocked is asked on each computer. A package counts as bought for everyone.
- Limits and `SetRebuy` offers work for guests too. They see the host's numbers and prices, whatever you set on theirs. The host's game checks each purchase, and that the host lets them spend EGO.

## API reference

| Member of `CustomPlaceablesApi` | Meaning |
|---|---|
| `RegisterProp(modId, id, create, isUnlocked = null)` | Adds a prop, and returns its `ModdedProp`. In `Load`. Saves refer to the ID, so never change it. |
| `RegisterPackage(modId, id, tier, create)` | Adds a package to the Tech app. In `Load`. Towns remember the ID, so never change it. |
| `SetRebuy(prop, amount, cost, increase = 0, maxCost = 0)` | Sells more of a prop with an `m_quantity` for EGO. In `Load`, and again to change the numbers. Needs 1.1.0. |
| `PropsAdded` | Raised once, when the props of all mods are in the game. |
| `IsReady` | True once the game has loaded its assets. For mods without props, which can wait for it before they use `Text`, `Icon`, and the rest. |
| `CreateProp()` | A plain `PropActorType` for you to fill in. |
| `SetFootprint(prop, width, depth, isSolid)`, `SetFootprint(prop, cells, isSolid)` | The cells a prop covers, and whether it blocks the way. Nothing else can be built on them either way. |
| `FindInventoryCategory(name)`, `FindPropCategory(name)` | One of the game's menus or groups. For a wrong name: a line in the log, and the MODDED OBJECTS tab or no group. |
| `CreateInventoryCategory(modId, id)`, `AddPropCategory(modId, id, category)` | A menu or group of your own. |
| `Find<T>(name)` | Any other asset of the game. Throws for a wrong name, and logs the right ones. |
| `Text(text)`, `Icon(sprite)`, `Model(create)` | Your texts, pictures, and models as the game's fields take them. |

- Everything except the two `Register` methods, `PropsAdded`, and `IsReady` throws until the game has loaded its assets.
- An error in your prop is logged with your mod's ID and doesn't stop other mods' props.
- Players use the game's own controls, with their own key bindings.

## Troubleshooting

| Log line | Meaning |
|---|---|
| `Menus for FindInventoryCategory: ...`, `Groups for FindPropCategory: ...` | The names of the game's menus and groups. |
| `The game has no menu '<name>'. ...`, `The game has no group '<name>' ...` | The name is wrong. |
| `The names for Find<ItemActorType>: ...` | The right names. Logged when one is wrong. |
| `<id>/<prop> could not be added to the game: ...` | The prop is missing until the game restarts. The line says why. |
| `<id>/<prop>: its pictures could not be filled in. ...` | A look in `Visuals` or `m_displayTag` is null. The rest of the prop works. |
| `A mod's function for a model failed. ...` | The function you gave `Model` threw. |
| `<id>/<prop>: the mod's isUnlocked failed, so it is locked. ...` | Your function threw. |
| `<id>/<package> is in tier 2 of 5 of the tech tree for 40 EGO.` | Where a package went and what it costs. |
| `The tech package <id>/<package> could not be made, ...` | Its function threw, or it has something else in its `Contents`. |
| `A mod's PropsAdded handler failed. ...` | Your handler threw. |
| `This is a sandbox town, so everything from mods is unlocked.` | Packages don't have to be bought here. Your own `isUnlocked` still counts. |
| `Mods' packages are not in the Tech app, ...` | They couldn't be kept out of saves with this version of the game. What a town has bought stays unlocked. |
| `Props of mods don't work with this version of the game. ...` | A game update broke this mod. Placed props stay in the mod data. |
| `Menus of mods are not in the build menu. ...` | A game update broke that part. Props in the game's own menus still work. |

Placing props, buying a package in the Tech app, and loading the town without the mods have been tested in the game. Online co-op has not.
