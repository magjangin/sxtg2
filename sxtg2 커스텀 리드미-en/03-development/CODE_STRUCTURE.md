[한국어](../../sxtg2%20커스텀%20리드미/03-development/CODE_STRUCTURE.md) · [English](CODE_STRUCTURE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/CODE_STRUCTURE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/CODE_STRUCTURE.md)

> This is a translation of the Korean document.

# Code Structure

As of: 2026-11-30 (v1.5.0)

> **Notice:** This document reflects the structure prior to consolidating the older 87 split files; currently `sxtg2-mod/` is consolidated into **18** single feature/hook/helper files (25 files as of v1.6.2). For the latest layout and hook list, refer to [README.en.md](../../README.en.md) and [AGENTS.md](../../AGENTS.md).

This document describes the `sxtg2-mod/` codebase. Build outputs (`bin`, `obj`, `.vs`) are excluded.

## File Count

- C# files: 18 (under `sxtg2-mod/`, including `Properties/AssemblyInfo.cs`)
- Main source root: `sxtg2-mod/`

## Directory Layout (Pre-Consolidation Baseline)

```text
sxtg2-mod/
├── Main/
│   ├── Main.cs
│   ├── Main.Initialization.cs
│   ├── Main.UpdateLoop.cs
│   └── Main.BmsBootstrap.cs
├── Features/
│   ├── CustomPlayContext.cs
│   ├── CustomPlayStartupFlow.cs
│   ├── MusicSelectAnalyzer.cs
│   ├── TrackDataAnalyzer*.cs
│   └── SceneDetector/
├── Hooks/
│   ├── Audio/
│   ├── Manager/
│   ├── SXGT/
│   └── Text/
├── Helpers/
│   ├── Finders/
│   ├── Game/
│   ├── Pause/
│   ├── Reflection/
│   ├── Screen/
│   └── Track/
├── Loaders/
├── Processors/
└── Properties/
```

## Removed Legacy Structures

The following files/areas no longer exist in the current codebase:

- `Hooks/Note/NumberInterpolatorHook.cs`
- `Hooks/SXGT/SXGTReaderHook*.cs`
- `Hooks/Audio/InitialMediaFileScanner.cs`
- `Features/CustomAlbumManager.cs`
- `Features/MusicSelectAnalyzer.Diagnostics.cs`
- `Hooks/SXGT/SXGTDataHook.Diagnostics.cs`
- `Features/ThumbnailProcessor.cs`
- `Features/ThumbnailResourceProbe.cs`
- `Models/*`
- `Manipulators/*`
- `Processors/NoteDataExtractor.cs`
- `Processors/NoteGroupProcessor.cs`
- `Processors/NoteMatcher.cs`
- `Helpers/DictionaryHelper.cs`
- `Helpers/InitReport.cs`
- `Helpers/ResourceManagerHelper.cs`
- `Helpers/Finders/TrackListRetriever.cs`
- `Helpers/Finders/TrackLoaderFinder.cs`
- `Helpers/Game/GameObjectPathHelper.cs`

## Main

`Main` is the MelonLoader entry point.

```text
Main/
├── Main.cs                 # Fields and MelonInfo target class
├── Main.Initialization.cs  # Hook/Feature initialization
├── Main.UpdateLoop.cs      # SceneDetector, BGA/BGM sync
└── Main.BmsBootstrap.cs    # Startup BMS scan / stats / default chart setup
```

Initialization sequence:

```text
ModLog.RegisterPreferences
TextHook.Initialize
SteamManifestLock.Unlock
BGAPlayerHook.Initialize
BGMPlayerHook.Initialize
ManagerMusicSelectHook.Initialize
ManagerPlayHook.Initialize
SXGTDataHook.Initialize
ScanAndParseBmsFiles
SceneDetector.Initialize
```

## Features

```text
Features/
├── CustomPlayContext.cs
├── CustomPlayStartupFlow.cs
├── MusicSelectAnalyzer.cs
├── TrackDataAnalyzer.cs
├── TrackDataAnalyzer.AlbumFolders.cs
├── TrackDataAnalyzer.Difficulty.cs
├── TrackDataAnalyzer.Inject.cs
├── TrackDataAnalyzer.TrackInfo.cs
├── TrackDataAnalyzer.TrackList.cs
└── SceneDetector/
```

Key roles:

- `CustomPlayStartupFlow`: Coordinates custom track confirmation, BMS loading, media replacement, and note injection on play start.
- `MusicSelectAnalyzer`: Finds the `TrackData` list in the MusicSelect scene and injects custom tracks.
- `TrackDataAnalyzer`: Clones vanilla `TrackData`, applies `info.txt`, sets difficulties, and adds to `trackDatas`.
- `SceneDetector`: Detects scene changes and executes delayed actions.

## Hooks

### Audio

```text
Hooks/Audio/
├── BGABGMSyncHook.cs
├── BGAPlayerHook.cs
├── BgaFileResolver.cs
├── BgaVideoPlayerFinder.cs
├── BGMPlayerHook.cs
├── BGMPlayerHook.Playback.cs
├── BgmAudioSourceFinder.cs
└── BgmFileResolver.cs
```

There is no full initial media scan; files are selected from the album folder when replacement actually occurs.

### Manager

```text
Hooks/Manager/
├── ManagerMusicSelectHook*.cs
└── ManagerPlayHook/
```

- `ManagerMusicSelectHook`: Handles selection changes, thumbnails, and preview music.
- `ManagerPlayHook`: Detects play start and applies custom jackets after vanilla `PauseGame`.

### SXGT

```text
Hooks/SXGT/
├── SXGTDataHook.cs
├── SXGTDataHook.NoteOps.cs
├── SXGTDataHook.NoteOps.Constructors.cs
├── SXGTDataHook.NoteTypeExtraction.cs
└── SXGTDataHook.Pending.cs
```

`SXGTReaderHook` was removed; the core injection path is `SXGTDataHook`.

### Text

```text
Hooks/Text/
├── TextHook.cs
├── TextHook.Initialization.cs
├── TextHook.BmsLoader.cs
├── TextHook.BmsLoader.Search.cs
└── TextHook.TrackFinder.cs
```

`TextHook` is a secondary path that detects `"커스텀 차트"` in play-loading text to trigger BMS loading.

## Helpers

Important helpers:

- `Helpers/Track/BmsFileResolver.cs`: BMS extension and file selection rules
- `Helpers/Track/CustomTrackHelper.cs`: Currently selected custom track state
- `Helpers/Track/ThumbnailLoader.cs`: Loads thumbnail files
- `Helpers/Track/TrackDataCloner.cs`: Clones `TrackData`
- `Helpers/ManagerMusicSelectBridge.cs`: `ManagerMusicSelect` access
- `Helpers/Reflection/*`: Type/field/method lookup
- `Helpers/Game/GameLaneDataHelper.cs`: `SXGTData.laneData` access
- `Helpers/Pause/*`: Applies custom thumbnail to `jacketImage` in the vanilla pause window
- `Helpers/Screen/*`: Applies jacket images in PlayLoading / Result scenes

## Loaders

```text
Loaders/
├── BmsParser.cs
├── BmsParser.Processing.cs
└── TrackInfoParser.cs
```

- `BmsParser`: Converts BMS text/files into `ParsedNote` objects.
- `TrackInfoParser`: Reads title, artist, and difficulty from `info.txt`/`trackinfo.txt`, etc.

## Processors

```text
Processors/
├── CustomChartInjector.cs
├── CustomChartInjector.FieldSetter.cs
├── CustomChartInjector.NoteConstructors.cs
├── CustomChartInjector.NoteEnums.cs
└── CustomChartInjector.NoteFactory.cs
```

`CustomChartInjector` constructs real game note objects from parsed BMS notes and inserts them into `laneData`.
