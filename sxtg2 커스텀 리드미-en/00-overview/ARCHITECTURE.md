[한국어](../../sxtg2%20커스텀%20리드미/00-overview/ARCHITECTURE.md) · [English](ARCHITECTURE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/ARCHITECTURE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/ARCHITECTURE.md)

> This is a translation of the Korean document.

# Current Architecture

As of: 2026-05-15

## One-Line Summary

`sxtg2` is a mod that connects internal game objects via Harmony and Reflection, and converts/injects BMS charts, media, and metadata from the external `hwa` folder into gameplay data.

## Layers

```text
Game / Unity
  -> Hooks
  -> Features
  -> Loaders / Processors
  -> Helpers
```

## Main Responsibilities

### Hooks

Connects to internal game methods and objects.

- `Hooks/Text`: Play-loading text detection and secondary BMS load path
- `Hooks/Manager`: MusicSelect / Play manager hooks
- `Hooks/SXGT`: `SXGTData` constructor hook, original note removal, custom note count update
- `Hooks/Audio`: BGA / BGM / preview replacement and synchronization

### Features

Coordinates game-flow-level features.

- `CustomPlayStartupFlow`: Core coordinator for custom play startup flow
- `CustomPlayContext`: Determines the currently selected custom track
- `MusicSelectAnalyzer`: Injects `TrackData` in the MusicSelect scene
- `TrackDataAnalyzer`: Clones, modifies, and adds `TrackData`
- `SceneDetector`: Scene-change detection and delayed execution

### Loaders

Reads external files and converts them into internal models.

- `BmsParser`: Converts BMS files into `ParsedNote` objects
- `TrackInfoParser`: Parses title, artist, and difficulty from `info.txt`, etc.

### Processors

Converts parsed data into game objects.

- `CustomChartInjector`: Converts `ParsedNote` into `ShortNote`/`HoldNote` game notes and adds them to `laneData`

### Helpers

Collects recurring low-level access logic.

- `BmsFileResolver`: BMS file selection rules
- `ThumbnailLoader`: Loads thumbnail files
- `CustomTrackHelper`: Current custom track state
- `ReflectionHelper`/`TypeFinderHelper`: Type/field/property lookup
- `GameLaneDataHelper`: `SXGTData.laneData` access
- `ManagerMusicSelectBridge`: MusicSelect manager access

## Core Flow

```text
MusicSelect
  -> TrackDataAnalyzer adds custom tracks to the list
  -> ManagerMusicSelectHook handles selected track state / thumbnail / preview

PlayStart
  -> ManagerPlayHook
  -> CustomPlayStartupFlow
  -> BmsFileResolver + BmsParser
  -> CustomChartInjector.SetParsedBmsNotes
  -> BGA/BGM replacement
  -> SXGTDataHook removes original notes / injects custom notes
```

## Removed Legacy Structures

The following no longer exist in the current architecture:

- `SXGTReaderHook`
- `NumberInterpolatorHook`
- `InitialMediaFileScanner`
- `NoteDataExtractor`, `NoteGroupProcessor`, `NoteMatcher`
- `Models`, `Manipulators`
- Large diagnostic `Diagnostics` files

## Remaining Risks

- `TextHook` is a broad text-setter hook.
- Some UI/Audio lookups rely on `FindObjectsOfType`.
- If a game update renames internal types or fields, Reflection paths can break.
