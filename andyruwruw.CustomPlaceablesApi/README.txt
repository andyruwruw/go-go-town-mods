-- andyruwruw.CustomPlaceablesApi Mod -- 

CustomPlaceablesApi is a shared helper that other Go-Go Town mods can use to add their own objects to the build menu.

It handles menus, icons, models, prices, materials, and unlocks. On its own it adds nothing. Placed objects are kept by SaveData mod in a separate file next to the save, so the town still loads if a mod breaks or is removed.

-- Installation --

Install the following first:
- BepInEx 6 Mod Loader for GGT - https://www.nexusmods.com/gogotown/mods/2
- LaernuTrades.GGTModMenu - https://www.nexusmods.com/gogotown/mods/3
- andyruwruw.SaveData 1.1.0 or newer - https://www.nexusmods.com/gogotown/mods/11

Then download andyruwruw.CustomPlaceablesApi. Close the game, then extract the BepInEx folder from the zip into the Go-Go Town! game folder and let Windows merge the folders.

-- Settings --

Pause menu > MODS > CUSTOM PLACEABLES API:

- MODDED OBJECTS TAB (off): adds a menu with the objects from all your mods. It appears once you've unlocked something in it. Turn it on if you can't find an object.

-- Uninstall --

Remove the mods that need it first, then delete
- BepInEx\plugins\andyruwruw.CustomPlaceablesApi

Your saves keep working without it. SaveData remembers what you placed and unlocked, and it's there again when you put the mods back.

-- Support --

Attach BepInEx\LogOutput.log when reporting a problem.
