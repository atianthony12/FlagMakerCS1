<div align="center">

# Flag Maker

**Cloth flags that wave in the wind, for Cities: Skylines.**

<!-- Hero image: a GIF of a few flags waving over a street, e.g.
<img src="Workshop/Screenshots/hero.gif" width="720" alt="Flags waving over a city street"> -->

[![Cities: Skylines](https://img.shields.io/badge/Cities%3A%20Skylines-mod-01ABF8)](https://store.steampowered.com/app/255710/Cities_Skylines/)
[![Steam Workshop](https://img.shields.io/badge/Steam%20Workshop-subscribe-1b2838?logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3846794625)
[![Requires Harmony](https://img.shields.io/badge/requires-Harmony-blue)](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402)
![Languages](https://img.shields.io/badge/languages-EN%20%C2%B7%20ES%20%C2%B7%20FR%20%C2%B7%20ZH-informational)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

</div>

Place flags anywhere in your city and move them with Move It. Use any country's flag, your own
colors or your own pictures, on a flagpole or hanging on its own.

**Install:** subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3846794625)
(it needs [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402)). Without
Steam, unzip a [release](../../releases) into `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\`.
Use one copy only. In a city, **F6** opens the panel: click **+ New flag**, pick a design and click
on the map (right-click turns it, Page Up / Page Down raise it, Esc stops). The new flag is then
selected: change it or move it with its gizmo (click any placed flag to do the same), and Ctrl+Z undoes.

## Features

- **Designs**: 250+ country flags, 15 patterns in your own colors, or your own pictures (PNG or
  JPG, never stretched). 7 shapes from rectangle to swallowtail and pennant, any size up to 30 m,
  hanging from the side or the top, and wear and tear.
- **Cloth and wind**: real cloth that hangs, flutters and folds without going through itself or
  the roofs, walls, props and trees around it. It flies in the game's wind or your own, stronger up
  high and calmer between buildings, follows [Volumetric Weather](https://steamcommunity.com/sharedfiles/filedetails/?id=3805863507)'s
  gusts, and gets wet in the rain. Loop, still and flat flags cost almost nothing to run.
- **Flagpoles** (optional): drawn by the mod in four shapes and your own colors, with a ball, flat
  or spear top, ropes, wear and rust, tilted for walls. Or put a flag on any pole asset, mast, roof
  or facade.
- **Works with** [Move It](https://steamcommunity.com/sharedfiles/filedetails/?id=1619685021) (move,
  copy and paste flags with their designs), Line Tool (rows of flags along a line, a curve or a
  circle) and Unified UI. 4 panel looks, and English, Spanish, French and Simplified Chinese.

## Settings

The New flag window remembers your last flag. **Preset** sets how a flag hangs, its pole and its
size in one go (with pole, hanging on wall, banner, or your own), never its design. Your own
pictures go in the `FlagMaker\Images` folder in the game's data folder, and the folder button next
to **Your image** opens it. The Flags tab lists every flag in your city, and the Settings tab has
the wind and the cloth's quality (also in Options → Flag Maker).

## Compatibility

Made and tested on Windows. **Mac and Linux are experimental** (their shaders are checked but
haven't been run there yet), so please let me know how they run. Harmony is required; Move It,
Line Tool, Unified UI and Volumetric Weather are optional.

> [!WARNING]
> Flags are regular props, with their designs saved in the city. Load a city without the mod and
> its flags are missing, like any missing prop asset, and they come back with the mod as long as
> you don't save. **If you save the city without the mod, its flags are gone.**

Known issues:

- **Extended Managers Library** (Prop Anarchy's larger prop limit) isn't supported yet: the mod
  does nothing in that city and tells you so, and your flags' designs are kept.
- **Flags placed by other tools** (Find It, Picker, the game's prop tool) get the New flag window's
  design. Use the mod's own tool, or copy flags with Move It.
- **Procedural Objects can't convert a flag**: the mod blocks it, and the rest of a Move It
  selection still converts.
- **The cloth doesn't avoid roads and bridges yet**, or anything above a flag.

## Reporting a bug

[Open an issue](../../issues) with what happened, the game's log and the mod's log. Both start fresh
at every launch, so copy them before restarting the game.

- **The game's log**: `output_log.txt` in the game's `Cities_Data` folder (Steam → Manage → Browse
  local files). On a Mac `~/Library/Logs/Unity/Player.log`, on Linux
  `~/.config/unity3d/Colossal Order/Cities_Skylines/Player.log`.
- **The mod's log**: `FlagMaker.log`, after ticking **Detailed logging** in the options. It's in
  the game's data folder with the settings (`FlagMaker.xml`) and the `FlagMaker` folder (pictures,
  patterns and presets): `%LOCALAPPDATA%\Colossal Order\Cities_Skylines` on Windows,
  `~/Library/Application Support/Colossal Order/Cities_Skylines` on a Mac,
  `~/.local/share/Colossal Order/Cities_Skylines` on Linux.

## Building

Clone with `--recurse-submodules`, then `dotnet build RealFlag/RealFlag.csproj` (it deploys to the
game's Mods folder). The compiled shaders are in the repo; after changing one, run
`.\build-bundle.ps1 -Only win` (Unity 5.6.6). Details in [BUILDING.md](BUILDING.md).

## Credits

Flag Maker is written from scratch, but it builds on a lot of research and a few ideas from other
mods, all credited in [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) (no
code from them is included). Country flags are from [Flagpedia.net](https://flagpedia.net),
public domain, and country names in other languages from the [Unicode CLDR](https://cldr.unicode.org).
Icons are based on [Lucide](https://lucide.dev)'s (ISC), and the poles' textures are from
[Poly Haven](https://polyhaven.com) and [ambientCG](https://ambientcg.com) (CC0). Includes
UnifiedUILib by kianzarrin, CitiesHarmony.API by boformer and MoveItIntegration by Quboid, thanks
to all three.

This mod was made with substantial help from AI. I set the goals, made the design decisions, and
did all of the in-game testing and tuning.

## License

MIT, see [LICENSE](LICENSE).
