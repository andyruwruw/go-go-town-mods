# Shared

Shared code for other mods, stored here to avoid pasting by hand. Never compiled to its own DLL. When you build a mod, the build compiles these files into that mod's DLL as if they were in its folder.

The upside is that players never have to install a "shared" DLL. The downside is any edits here mean each mod needs a rebuild.

## ModPlugin

`ModPlugin.cs` is the startup code for a mod. Any mod with `class Plugin : ModPlugin` uses it. When the game loads one, it:

1. Reads the config
2. Adds the mod's settings page to the Mod Menu
3. Warns if the game version is untested
4. Applies the Harmony patches one at a time, so a game update that breaks one patch doesn't kill the whole mod
5. Runs the mod's own startup code (`OnLoaded`)

Each mod only fills in its own parts, such as its name and settings.

## SettingsSections

`SettingsSections.cs` adds headings to a mod's settings page, because the Mod Menu doesn't have any.

## Rules

- **No `MonoBehaviour` classes.** The game registers these by name, so two mods with the same one would clash. Each mod defines its own.
- **No `[HarmonyPatch]` classes.** Every mod would apply its own copy, so with five mods installed the patch would run five times.
