[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# sxtg2

> **Notice (legacy Mono only):** This repository is only for the **legacy Mono build (Unity `2020.3.9f1`)** of Sixtar Gate: STARTRAIL.  
> For versions after **the game's switch to IL2CPP on 2026-11-06**, the current mod is developed and released in the successor repository **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**.

`sxtg2` is a MelonLoader mod for Sixtar Gate: STARTRAIL (legacy Mono build) that loads BMS charts and media files from a local `hwa` folder.

## Features

- Parses BMS charts and injects custom notes into gameplay (supports `#mmm02` time signature changes, `#mmm03`/`#mmm08` BPM changes, `#STOPxx`/`#mmm09` stops, and 3-digit `#BPMxxx`)
- For BMS charts with `#RANDOM`/`#IF` or `#SWITCH` branches, only branch 1 is read (branch n for `#SETRANDOM n`/`#SETSWITCH n`), so the chart is the same every time.
- Adds custom TrackData to the song selection flow and blocks leaderboard submission and record saving for custom songs
- Replaces the BGA, BGM, preview, and thumbnail of custom tracks, and keeps BGA/BGM playback in sync
- Custom note skins (`CustomNotes/` + a "Custom Notes" entry in the inventory)
- Real-time judgment bar (`JudgmentBar`), key viewer (`KeyViewer`), sudden/hidden/fade-in and fade-out, note shake, speed chaos, and a custom song marathon
- Per-class patch isolation with `SafePatcher`, and automatic reload of `SaveCustomKey/config.txt` when entering a play scene

## Repository layout

```text
sxtg2-mod/              # Main MelonLoader mod project (v1.10.13, 33 C# files)
sxtg2.LogicTests/       # .NET 8 logic test runner project (81 tests)
sxtg2 커스텀 리드미/    # Project, system, and user documentation
CHANGELOG.md            # Changelog by version (v1.6.0 onward)
sxtg2.sln               # Visual Studio solution
build.bat               # Debug (x64) build and copy to local Mods
build-release.bat       # Release (x64) build and copy to local Mods
```

## Requirements

- Windows
- Sixtar Gate: STARTRAIL (a **legacy Mono / Unity 2020.3.9f1** copy)
- MelonLoader installed in the game (`net35` compatible)
- Visual Studio / MSBuild to build the main mod project
- .NET 8 SDK to run `sxtg2.LogicTests`

The main project targets .NET Framework 4.7.2 (`x64`) and references the MelonLoader, Harmony, and Unity assemblies under `$(GamePath)` (default: `H:\Sixtar Gate STARTRAIL custom mode`).

## Build

The build scripts use `GAME_PATH` / `SOURCE_ROOT` at the top of each file, or you can pass the path with `/p:GamePath="..."` when calling MSBuild.

```bat
build.bat
```

For a Release (optimized `x64`) build, use the script below.

```bat
build-release.bat
```

You can also build directly with MSBuild.

```powershell
msbuild "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:GamePath="H:\Sixtar Gate STARTRAIL custom mode"
```

Release binaries can be downloaded from the GitHub repository's [Releases](https://github.com/magjangin/sxtg2/releases) page.

## Placing custom content

Create an `hwa` folder inside the game installation folder. Each first-level folder under it can be used as an album folder.

```text
{game folder}\hwa\
  Album_A\
    trackinfo.txt
    chart.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
```

Supported chart extensions are `.bms`, `.bme`, and `.bml`. BGM lookup supports `.ogg`, `.mp3`, and `.wav`, and BGA lookup uses `.mp4`.

## Tests

Run the logic test script from the repository root.

```bat
run-logic-tests.bat
```

## Documentation

Start with the documents below for details.

- [Documentation index](sxtg2%20커스텀%20리드미-en/README.md)
- [Project overview](sxtg2%20커스텀%20리드미-en/00-overview/PROJECT_OVERVIEW.md)
- [Installation and folder layout](sxtg2%20커스텀%20리드미-en/01-user-guide/INSTALL_AND_LAYOUT.md)
- [Current status](sxtg2%20커스텀%20리드미-en/CURRENT_STATUS.md)
