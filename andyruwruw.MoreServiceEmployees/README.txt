-- andyruwruw.MoreServiceEmployees Mod --

MoreServiceEmployees adds extra worker slots to maintenance and courier buildings, so you can hire more people per building.

Who works in them is kept by SaveData in a separate file next to the save, so the town still loads if the mod is removed.

-- Installation --

Install the following first:
- BepInEx 6 Mod Loader for GGT - https://www.nexusmods.com/gogotown/mods/2
- LaernuTrades.GGTModMenu - https://www.nexusmods.com/gogotown/mods/3
- andyruwruw.SaveData - https://www.nexusmods.com/gogotown/mods/11

Then download andyruwruw.MoreServiceEmployees. Close the game, then extract the BepInEx folder from the zip into the Go-Go Town! game folder and let Windows merge the folders.

-- Settings --

Pause menu > MODS > MORE SERVICE EMPLOYEES:

- EXTRA SLOTS PER BUILDING (2): how many slots each building gets on top of its own, from 0 to 5. It changes right away.

-- Uninstall --

Set EXTRA SLOTS PER BUILDING to 0 first and let the game save once. Otherwise a courier who was driving during the last save could stay in their vehicle. Then close the game and delete
- BepInEx\plugins\andyruwruw.MoreServiceEmployees

Your saves keep working without it. The workers from the extra slots are simply unemployed.

-- Support --

Attach BepInEx\LogOutput.log when reporting a problem.
