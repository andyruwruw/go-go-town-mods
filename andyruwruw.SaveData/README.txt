-- andyruwruw.SaveData Mod -- 

SaveData is a shared helper that other Go-Go Town mods can use to store data and add custom placeable objects to a town.

Everything is kept in a separate file next to the save, so the town still loads if a mod breaks or is removed. It handles saving, loading, and showing custom objects to other players in online co-op. 

-- Installation --

Install the following first:
- BepInEx 6 Mod Loader for GGT - https://www.nexusmods.com/gogotown/mods/2
- LaernuTrades.GGTModMenu - https://www.nexusmods.com/gogotown/mods/3

Then download andyruwruw.SaveData. Close the game, then extract the BepInEx folder from the zip into the Go-Go Town! game folder and let Windows merge the folders.

-- Settings --

Pause menu > MODS > SAVEDATA MOD:

- SAVE BACKUPS PER TOWN (10): how many copies of whole saves to keep for each town. 0 turns them off.
- READABLE FILES (off): write the files spread over lines, easier to read or edit by hand.
- CLEAN UP LEFTOVER FILES (on): when the game starts, delete mod data files whose save no longer exists.
- DETAILED LOGGING (off): write more detail to BepInEx\LogOutput.log, for troubleshooting.
- SHARE OBJECTS ONLINE (on): in online co-op, let guests with the same mods see and build things from mods in the host's town. If joining players have trouble, the host can turn it off. A guest can turn it off too, for themselves.
- LET GUESTS IMPORT TOWN (on): in online co-op, let guests who may manage your town save a copy of it as their own.

-- Uninstall -- 

Remove the mods that need it first, then delete
- BepInEx\plugins\andyruwruw.SaveData

Your saves keep working without it. The leftover .mods.dsv files next to your saves are ignored by the game and can be deleted, and so can the ModSaveBackups folder.

-- Support --

Attach BepInEx\LogOutput.log when reporting a problem.
