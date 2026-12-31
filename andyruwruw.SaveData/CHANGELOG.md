# SaveData Changelog

Record of all versions and changes.

## v1.1.0 EGO Rebuys

For mod authors
- `ModdedProp.UnlockUpTo` lets players place an object only a number of times. The build menu shows how many are left

For players
- Nothing changes. You only need this version if another mod asks for it, such as [CustomPlaceablesApi 1.1.0](../andyruwruw.CustomPlaceablesApi/CHANGELOG.md)

## v1.0.1 Fix Achievements

Fixes
- The game's achievement counts in your save no longer include modded objects. In 1.0.0 they did. Towns still loaded without the mods, and saving again with 1.0.1 cleans it up.
- Players who join your town in online co-op no longer get those counts either

## v1.0.0

Base features
- Per-save mod data
- Modded placed objects
- Taking changes out of vanilla saves
- Importing a town
