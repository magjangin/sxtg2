[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DATA_FLOW.md) · [English](DATA_FLOW.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/DATA_FLOW.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/DATA_FLOW.md)

> This is a translation of the Korean document.

# Data Flow

As of: 2026-05-15

## From BMS File to Game Notes

```text
*.bms / *.bme / *.bml
  -> BmsFileResolver
  -> BmsParser
  -> List<ParsedNote>
  -> CustomChartInjector.SetParsedBmsNotes
  -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> CustomChartInjector.InjectBmsNotesToLaneData
  -> SXGTData.laneData
```

## TrackData Injection

```text
MusicSelect scene
  -> SceneDetector
  -> MusicSelectAnalyzer
  -> ManagerMusicSelectBridge
  -> TrackDataAnalyzer
     -> TrackDataCloner
     -> TrackInfoParser
     -> BmsFileResolver
     -> trackDatas.Add(clonedTrack)
```

## Custom Play Startup

```text
ManagerPlay hook
  -> CustomPlayStartupFlow.Run
  -> CustomPlayContext.TryResolveCurrentCustomTrack
  -> CustomTrackHelper.SetSelectedTrack
  -> TextHook.LoadAndInjectBmsForTrack
  -> BGAPlayerHook.ReplacePlaySceneBGA
  -> BGMPlayerHook.ReplacePlaySceneBGM
  -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
```

## Thumbnail Flow

```text
Track selection / PlayLoading / Result / Pause
  -> CustomTrackHelper.GetSelectedTrack
  -> ThumbnailLoader.LoadThumbnail
  -> UnityEngine.UI.Image.sprite replacement
```

## BGM/BGA Flow

```text
Album folder
  -> BgaFileResolver / BgmFileResolver
  -> BgaVideoPlayerFinder / BgmAudioSourceFinder
  -> VideoPlayer.url / AudioSource.clip replacement
  -> BGABGMSyncHook.CheckAndSync
```

## Score Flow

```text
CustomPlayStartupFlow
  -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
     -> CustomChartInjector updates totalNotes / totalNoteWithTicks

SXGTDataHook
  -> Updates totalNotes / totalNoteWithTicks
```

`ManagerPlay.targetBestScore` adjustment has been removed.
