# AutoRoll

A RimWorld 1.7 mod that rerolls the selected starting colonist until it matches your filters.

**Status: early.** It builds and loads in the game, but rolling, filters and presets have not been tested yet.

## What it does

- Adds an **Auto Roll** button beside Randomize on the Create characters screen.
- Filters: skill levels and passions, age, gender, required and excluded traits, incapabilities, health conditions.
- Built-in presets (Builder, Shooter, Farmer-Doctor), plus your own saved presets.
- Stops on a match, on Cancel or Esc, or at the maximum attempts, and reports which filter failed most.

## Install

1. Install [Harmony](https://github.com/pardeike/HarmonyRimWorld/releases/latest).
2. Copy this folder into RimWorld's `Mods` folder.
3. In the game's Mods menu, enable Harmony (above Core), then AutoRoll, and restart.

## Build

Needs the .NET 10 SDK, the game, and Harmony installed in `Mods/HarmonyMod`.

```
dotnet build Source -c Release -p:RimWorldDir="C:\GOG Games\RimWorld"
```

## Credits

Written with AI assistance (Claude). Uses [Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike.
Not affiliated with Ludeon Studios.
