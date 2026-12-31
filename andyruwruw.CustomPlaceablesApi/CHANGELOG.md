# CustomPlaceablesApi Changelog

Record of all versions and changes.

## v1.1.0 EGO Rebuys

Requires [SaveData 1.1.0](../andyruwruw.SaveData/CHANGELOG.md)

Limits and rebuys
- A package can give you a certain number of buildables, same as other unlocks like street lights. The build menu shows how many are left, and deleting one gives its spot back
- Mods can offer more of an object for EGO, in the Rebuy tab of the Tech app and in the build menu, like the game does. What you bought is kept out of the game's own save

Online co-op
- Guests see how many buildable items are left as well, and can buy more if the host lets them spend EGO. Host and guests both need this version for that.

For mod authors
- `PackageContents_Prop.m_quantity` counts. Leave it alone for no limit, so packages of older mods work like before
- `CustomPlaceablesApi.SetRebuy` sets how many more a purchase gives, and its price

## v1.0.0

Base features
- Modded objects in the build menu
- Menus and groups for mods
- Prices and construction materials
- Unlocks in the Tech app
