<p align="center">
<img width="800px" src="./media/conveyor-belts-banner.jpg" />
</p>

ConveyorBelts adds belts that carry items between your producers, shops, and storage buildings, inspired by PlateUp!

Grabbers take items out of buildings, sorters send them where you want, and teleporters move them across town. The belts are kept by [SaveData](../andyruwruw.SaveData) in a separate file next to the save, so the town still loads if the mod is removed.

- [Installation](#installation)
- [Features](#features)
    - [Conveyor](#conveyor)
    - [Grabber](#grabber)
    - [Rotating Grabber](#rotating-grabber)
    - [3-way Sorter](#3-way-sorter)
    - [Round Robin](#round-robin)
    - [Stacker](#stacker)
    - [Splitter](#splitter)
    - [Smart Grabber](#smart-grabber)
    - [Teleporter](#teleporter)
- [Game Mechanics](#game-mechanics)
    - [Unlocking](#unlocking)
    - [Prices](#prices)
    - [Walking on belts](#walking-on-belts)
    - [Online co-op](#online-co-op)
- [Usage](#usage)

# Installation

Install the following first:

- [BepInEx 6 Mod Loader for GGT](https://www.nexusmods.com/gogotown/mods/2)
- [LaernuTrades.GGTModMenu](https://www.nexusmods.com/gogotown/mods/3)
- [andyruwruw.SaveData](https://www.nexusmods.com/gogotown/mods/11) 1.1.0 or newer
- [andyruwruw.CustomPlaceablesApi](https://www.nexusmods.com/gogotown/mods/12) 1.1.0 or newer

Then download andyruwruw.ConveyorBelts. Close the game, then extract the BepInEx folder from the zip into the Go-Go Town! game folder and let Windows merge the folders.

# Features

### Conveyor

Moves items forward, onto the next belt or into the building in front of it. If pointing into a structure, storage, or another conveyor of any kind, it will deposit there.

Belts with no valid output stall, and keep their current item. Walk up to a belt and pick up an item like one from the ground.

<p align="center">
<img width="800px" src="./media/example-conveyor.jpg" />
</p>

### Grabber

A conveyor that pulls items out of a structure or storage.

<p align="center">
<img width="800px" src="./media/example-grabber.jpg" />
</p>

### Rotating Grabber

A grabber that makes a 90deg turn in one tile. The variant control changes the side a rotating grabber delivers before and after placing it.

<p align="center">
<img width="800px" src="./media/example-rotating-grabber.jpg" />
</p>

### 3-way Sorter

Splits items evenly in 3-directions, or allows you to set a filter per direction, which will only allow 1 type of item.

Walk up to a placed piece and use it, like when you manage a shop. You choose the item for each side of a 3-way sorter. To go back to any item, pick the empty entry in the list.

<p align="center">
<img width="800px" src="./media/example-3-way-sorter.jpg" />
</p>

### Round Robin

Merges belts strictly in turn, one item from each. It waits for the belt whose turn it is, even if others are ready. The arrow of that belt lights up.

<p align="center">
<img width="800px" src="./media/example-round-robin.jpg" />
</p>

### Stacker

A basket that collects items of one kind and stacks them, tipping them out when the stack maxes out.

Walk up to a placed piece and use it, like when you manage a shop. You choose how many items a stacker or splitter handles.

<p align="center">
<img width="800px" src="./media/example-stacker.jpg" />
</p>

### Splitter

A little crane that takes apart stacks into individual items.

Walk up to a placed piece and use it, like when you manage a shop. You choose how many items a stacker or splitter handles.

<p align="center">
<img width="800px" src="./media/example-splitter.jpg" />
</p>

### Smart Grabber

A grabber that allows you to set a filter, such that it will only grab 1 type of item. With nothing set as filter it acts as a normal grabber.

Walk up to a placed piece and use it, like when you manage a shop. You choose the item for a smart grabber. To go back to any item, pick the empty entry in the list.

<p align="center">
<img width="800px" src="./media/example-smart-grabber.jpg" />
</p>

### Teleporter

Sends items from one teleporter, to another same colored teleporter, anywhere in town. The variant control changes the color of the teleporter before and after placing it.

Place two teleporters of the same color and they become a pair. Both light up. One that has no partner yet stays dark. 

What you or a belt puts on one is on the other right away, with a flash of light on both ends. It stays there until a grabber or a player takes it off, and nothing else comes through until then.

It works both ways, and belts can lead in from every side. If you turn the belts and grabbers around, items that are still on the teleporters go back to the end that has the grabber.

<p align="center">
<img width="800px" src="./media/example-teleporter.jpg" />
</p>

# Game Mechanics

## Unlocking

You buy the pieces in packages with EGO. Each package opens up once you can make the materials for what's in it. Teleporters come after Challenge 8 of the Top Town Tournament, together with the Advanced Materials Factory.

| Tier | Package | Price | Pieces you get |
|---|---|---|---|
| 2 | CONVEYOR BELTS | 70 EGO | 4 conveyors and 2 grabbers |
| 3 | BELT SORTING | 100 EGO | 2 each of rotating grabbers, 3-way sorters, and round robins |
| 4 | BELT STACKING | 120 EGO | 2 stackers and 2 splitters |
| 4 | SMART GRABBERS | 120 EGO | 2 smart grabbers |
| 9 | TELEPORTERS | 300 EGO | 2 teleporters |

To get more, buy them with EGO in the Rebuy tab of the Tech app, or right in the build menu when you run out. There's no limit to how many you can get. The price stops going up once it has doubled.

| Piece | You get | First time | Each time after |
|---|---|---|---|
| Conveyor | 4 | 70 EGO | +10 |
| Grabber | 2 | 70 EGO | +10 |
| Rotating grabber, 3-way sorter, or round robin | 2 | 100 EGO | +10 |
| Stacker, splitter, or smart grabber | 2 | 120 EGO | +10 |
| Teleporter | 2 | 300 EGO | +30 |

## Prices

Placing a piece costs coins and puts up a construction site. The materials get delivered first, and then it's built.

| Piece | Coins | Materials |
|---|---|---|
| Conveyor | 50 | 4 Paper Ream, 1 Metal Ingots |
| Grabber | 150 | 4 Paper Ream, 2 Metal Ingots, 1 Yum Grease |
| Rotating grabber | 200 | 4 Paper Ream, 4 Metal Ingots, 1 Yum Grease |
| Smart grabber | 250 | 4 Paper Ream, 2 Metal Ingots, 1 Yum Grease, 1 Refined Mana |
| 3-way sorter | 400 | 4 Paper Ream, 3 Fiber Boards, 1 Metal Ingots |
| Round robin | 300 | 4 Paper Ream, 2 Metal Beams, 1 Yum Grease |
| Stacker | 300 | 4 Paper Ream, 1 Wood Frame, 4 Bolt of Cloth, 1 Yum Grease |
| Splitter | 300 | 4 Paper Ream, 2 Metal Beams, 1 Wood Frame, 1 Yum Grease |
| Teleporter | 750 | 4 Refined Mana, 1 Reinforced Brackets, 1 Encabulator Cube |

Brackets and cubes only come from an Advanced Materials Factory. If you'd rather not craft them, turn on `RAW INGREDIENTS FOR TELEPORTERS` in the settings. A teleporter then costs 2 Raw Mana, 8 Gem, and 16 Wood.

## Walking on belts

Belts carry you along if you step on them, and gates stop you.

Residents walk around the pieces, and cars don't drive over them. Leave a way through, and keep doors and roads free. To get items past a path or a road, put a teleporter on each side of it.

Will be adding pathing or catapult to handle this later!

## Online co-op

Guests see the structures if they have the same mods, and can build them if they're allowed to build in the town. Guests without them can still join, but don't see the structures.

Guests with the mods see the items on the belts, can pick them up, place their own, and get carried along. They also see how many pieces are left, and can buy more if the host lets them spend EGO.

The belts run on the host's computer, so guests see everything a moment later. Speeds and prices come from the host's settings.

# Usage

Buy the `CONVEYOR BELTS` package in the Tech app. Then open the build menu and pick Storage, then Conveyor Belts. You place, turn, move, and delete the pieces like anything else you build. If you delete one, the item on it drops to the ground.

Before you remove the mod, delete your pieces to get part of their price back. Then turn off `CONVEYOR BELTS` and save, so you don't lose the items on belts that are left.

Settings are in the pause menu under `MODS` > `CONVEYOR BELTS`

| Setting | Default | What it does |
|---|---|---|
| CONVEYOR BELTS | On | Runs the belts. Off drops the items on them to the ground and stops them. The pieces stay, but you can't build new ones. |
| SPEED OF ALL PIECES IN % | 100 | From 25 to 500. At 100 an item moves one tile a second. |
| SPEED OF EACH PIECE IN % | 100 | One slider for each piece, from 25 to 300, on top of the speed of all pieces. |
| COINS PER PIECE | See [Prices](#prices) | One slider for each piece. |
| BUILDING MATERIALS PER PIECE IN % | 100 | One slider for each piece, from 0 to 300 percent of its [materials](#prices). At 0 it only costs coins and is built at once. |
| RAW INGREDIENTS FOR TELEPORTERS | Off | Teleporters cost what their [materials](#prices) are made of. |
| EGO PER PACKAGE IN % | 100 | One slider for each package, from 10 to 300 percent of its [price](#unlocking). It also changes what more of its pieces cost. |
