[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DOCUMENTATION.md) · [English](DOCUMENTATION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/DOCUMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/DOCUMENTATION.md)

> This is a translation of the Korean document.

# sxtg2 Comprehensive Documentation

This document is based on the current code structure after the 2026-05-15 cleanup.

## Core Principles of Current Code

- The actual build target is `sxtg2-mod/`.
- BMS selection is centrally handled by `Helpers/Track/BmsFileResolver.cs`.
- BMS parsing is handled by `Loaders/BmsParser*.cs`.
- Game note conversion/injection is handled by `Processors/CustomChartInjector*.cs`.
- Original note removal and `SXGTData` access are handled by `Hooks/SXGT/SXGTDataHook*.cs`.
- BGA/BGM replacement is handled by `Hooks/Audio/*`.

## Initialization Flow

```text
Main.OnInitializeMelon
  -> ModLog.RegisterPreferences
  -> TextHook.Initialize
  -> SteamManifestLock.Unlock
  -> BGAPlayerHook.Initialize
  -> BGMPlayerHook.Initialize
  -> ManagerMusicSelectHook.Initialize
  -> ManagerPlayHook.Initialize
  -> SXGTDataHook.Initialize
  -> ScanAndParseBmsFiles
  -> SceneDetector.Initialize
```

Removed initialization items:

- `SXGTReaderHook.Initialize`
- `NumberInterpolatorHook.Initialize`
- Full initial media scan
- High-score / clear-sound replacement hooks were removed.

## BMS Selection and Parsing

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

At initial boot, `Main.BmsBootstrap` scans BMS files in the `hwa` folder via `BmsFileResolver.FindRootAndAlbumBmsFiles` and logs statistics. Right before actual gameplay, a BMS is re-selected based on the chosen track/album folder.

## Custom Play Startup Flow

```text
ManagerPlayHook
  -> CustomPlayStartupFlow.Run
     -> CustomPlayContext.TryResolveCurrentCustomTrack
     -> CustomTrackHelper.SetSelectedTrack
     -> TextHook.LoadAndInjectBmsForTrack
     -> BGAPlayerHook.ResetReplacementFlag
     -> BGMPlayerHook.ResetReplacementFlag
     -> BGMPlayerHook.SetManagerPlayBGM
     -> BGAPlayerHook.ReplacePlaySceneBGA
     -> BGMPlayerHook.ReplacePlaySceneBGM
     -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
```

## Note Removal and Injection

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> Uses pending SXGTData or fallback search
  -> ExtractNoteDataTypeFromLaneData
  -> ClearAllNotes
  -> CustomChartInjector.InjectBmsNotesToLaneData
  -> CustomChartInjector updates totalNotes / totalNoteWithTicks
```

Diagnostic hooking via `SXGTReaderHook` has been removed. The current core injection path is `SXGTDataHook` and `ManagerPlayHook`.

## Media Replacement

- BGA file selection: `BgaFileResolver`
- VideoPlayer lookup: `BgaVideoPlayerFinder`
- BGA application: `BGAPlayerHook`
- BGM file selection: `BgmFileResolver`
- AudioSource lookup: `BgmAudioSourceFinder`
- BGM load/playback: `BGMPlayerHook` + `BGMPlayerHook.Playback`
- Sync correction: `BGABGMSyncHook`

The initial full-folder `hwa` media scan was removed. Required files are located in the album folder at actual replacement time.

## Score Adjustment

- Separate `MaxScore` adjustment hooks were removed. Vanilla judgment formulas use `bms.totalNotes` and `bms.totalNoteWithTicks`.
- `CustomChartInjector` recalculates both values after injecting custom notes.
- `ManagerPlay.targetBestScore` adjustment is also unused.

## Latest Document Locations

- Current status: [../CURRENT_STATUS.md](../CURRENT_STATUS.md)
- Code structure: [../03-development/CODE_STRUCTURE.md](../03-development/CODE_STRUCTURE.md)
- Install/Layout: [../01-user-guide/INSTALL_AND_LAYOUT.md](../01-user-guide/INSTALL_AND_LAYOUT.md)
- BMS selection: [../02-systems/BMS_SELECTION.md](../02-systems/BMS_SELECTION.md)
- Media system: [../02-systems/MEDIA_SYSTEM.md](../02-systems/MEDIA_SYSTEM.md)
- Score system: [../02-systems/SCORE_SYSTEM.md](../02-systems/SCORE_SYSTEM.md)
