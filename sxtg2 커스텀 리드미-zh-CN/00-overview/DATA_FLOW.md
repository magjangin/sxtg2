[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DATA_FLOW.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/DATA_FLOW.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/DATA_FLOW.md) · [简体中文](DATA_FLOW.md)

> 本文档为韩语原版的翻译。

# 数据流

基准日期：2026-05-15

## 从 BMS 文件到游戏音符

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

## TrackData 注入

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

## 自定义游玩启动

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

## 缩略图流程

```text
Track selection / PlayLoading / Result / Pause
  -> CustomTrackHelper.GetSelectedTrack
  -> ThumbnailLoader.LoadThumbnail
  -> UnityEngine.UI.Image.sprite 替换
```

## BGM/BGA 流程

```text
Album folder
  -> BgaFileResolver / BgmFileResolver
  -> BgaVideoPlayerFinder / BgmAudioSourceFinder
  -> VideoPlayer.url / AudioSource.clip 替换
  -> BGABGMSyncHook.CheckAndSync
```

## 分数流程

```text
CustomPlayStartupFlow
  -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
     -> CustomChartInjector 更新 totalNotes / totalNoteWithTicks

SXGTDataHook
  -> 更新 totalNotes / totalNoteWithTicks
```

`ManagerPlay.targetBestScore` 修正已移除。
