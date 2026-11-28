# SaS1Marksman

Note: AI was used for writing some of the code in this mod

Draws the upgrade rank on Salt and Sanctuary inventory icons. Settings live in Mod Options under
the Marksman tab, or in the BepInEx config file.

The mage, door and crafted markers from the Sacrifice mod are not ported. Salt and Sanctuary has
none of those systems.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Settings

- `Enabled`: draw rank numbers.
- `ShowZero`: draw a rank for unupgraded items.
- `Color`: White, Gold, Yellow, Red, Cyan, Green or Magenta.
- `Size`: text size relative to the icon.
- `Style`: Number or Roman.
- `HideInMenus`: hide labels while Mod Options or Dev Tools is open.

The same item draw path covers inventory icons, equipment, shops and the upgrade screen.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1Marksman.dll` into `BepInEx/plugins`.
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
