[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DATA_FLOW.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/DATA_FLOW.md) · [日本語](DATA_FLOW.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/DATA_FLOW.md)

> このドキュメントは韓国語版の翻訳です。

# データフロー

基準日: 2026-05-15

## BMS ファイルからゲームノーツまで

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

## カスタムプレイ開始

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

## サムネイルフロー

```text
Track selection / PlayLoading / Result / Pause
  -> CustomTrackHelper.GetSelectedTrack
  -> ThumbnailLoader.LoadThumbnail
  -> UnityEngine.UI.Image.sprite 差し替え
```

## BGM/BGA フロー

```text
Album folder
  -> BgaFileResolver / BgmFileResolver
  -> BgaVideoPlayerFinder / BgmAudioSourceFinder
  -> VideoPlayer.url / AudioSource.clip 差し替え
  -> BGABGMSyncHook.CheckAndSync
```

## スコアフロー

```text
CustomPlayStartupFlow
  -> SXGTDataHook.ProcessPendingNoteRemovalAndInjection
     -> CustomChartInjector が totalNotes / totalNoteWithTicks を更新

SXGTDataHook
  -> totalNotes / totalNoteWithTicks を更新
```

`ManagerPlay.targetBestScore` 補正は削除されました。
