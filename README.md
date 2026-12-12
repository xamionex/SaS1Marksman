# SaS1Marksman

Note: AI was used for writing some of the code in this mod

Draws the upgrade rank on the open inventory and equipment icons, and the owned count on
items in the shop buy list and the transmutation and upgrade page 0. HUD consumables, pickup
messages and upgrade previews are left alone. Settings live in Mod Options under the Marksman
tab, split into Rank Markers and Owned Markers tabs, or in the BepInEx config file.

The mage and door markers from the Sacrifice mod are not ported. Salt and Sanctuary has none
of those systems. The crafted markers are ported as Owned Markers, which count how many copies
of each item the player owns.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Settings

### Rank Markers

- `Enabled`: draw rank numbers.
- `ShowZero`: draw a rank for unupgraded items.
- `Color`: RGBA color in `R,G,B,A` format, R,G,B 0-255 and A 0-1. Default is gold
  `255,217,77,1`. Old preset color names are migrated.
- `Size`: text size relative to the game's item stack counter. 1 matches the counter size.
- `Style`: Number or Roman.

Labels are drawn only while the inventory is open, so HUD consumables, pickup messages, shop
previews and the upgrade preview are not decorated. The label uses the same position and drop
shadow as the game's item stack counter.

### Owned Markers

Owned counts are drawn on the bottom left of the item icon when the player owns at least one
copy. Each menu has its own style and color:

- `Shops Style`: Off, Number or Roman. Applies to the buy list. The sell list is skipped
  because every listed item is already owned.
- `Shops Color`: RGBA color in `R,G,B 0-255, A 0-1` format. Default is green `102,255,102,1`.
- `Transmutation Style`: Off, Number or Roman.
- `Transmutation Color`: default cyan `102,255,255,1`.
- `Upgrades Style`: Off, Number or Roman. Default is Off.
- `Upgrades Color`: default gold `255,217,77,1`.
- `Other Menus Style`: Off, Number or Roman. Applies to any other item list. Default is Off.
- `Other Menus Color`: default white `255,255,255,1`.

Roman counts above 10 fall back to Number.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1Marksman.dll` into `BepInEx/plugins/SaS1Marksman/`.
3. Start the game and edit the Marksman rows in Mods, or edit
   `BepInEx/config/amione.SaS1Marksman.cfg`.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1Marksman.zip`.
