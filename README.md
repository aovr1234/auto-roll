# AutoRoll

**[Download AutoRoll (ZIP)](https://github.com/aovr1234/auto-roll/releases/latest/download/AutoRoll-1.0.0.zip)** for RimWorld 1.7. Unzip it into the `Mods` folder; you also need Harmony (see Install).

A RimWorld 1.7 mod that rerolls the selected starting colonist until it matches your filters.

Tried in game: it works. Not every filter and preset option has been checked individually.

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
