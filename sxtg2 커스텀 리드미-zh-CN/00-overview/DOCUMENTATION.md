[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DOCUMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/DOCUMENTATION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/DOCUMENTATION.md) · [简体中文](DOCUMENTATION.md)

> 本文档为韩语原版的翻译。

# sxtg2 综合文档

本文档以 2026-05-15 整理后的当前代码结构为基准。

## 当前代码的核心原则

- 实际构建目标为 `sxtg2-mod/`。
- BMS 选择由 `Helpers/Track/BmsFileResolver.cs` 统一负责。
- BMS 解析由 `Loaders/BmsParser*.cs` 负责。
- 游戏音符转换与注入由 `Processors/CustomChartInjector*.cs` 负责。
- 原版音符移除与 `SXGTData` 访问由 `Hooks/SXGT/SXGTDataHook*.cs` 负责。
- BGA/BGM 替换由 `Hooks/Audio/*` 负责。

## 初始化流程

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

已移除的初始化项：

- `SXGTReaderHook.Initialize`
- `NumberInterpolatorHook.Initialize`
- 初期媒体全量扫描
- 最高分 / 通关音效替换 Hook 已移除。

## BMS 选择与解析

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

初次启动时，`Main.BmsBootstrap` 通过 `BmsFileResolver.FindRootAndAlbumBmsFiles` 扫描 `hwa` 文件夹中的 BMS 并输出统计。实际游玩前夕，会按所选曲目/专辑文件夹重新选择 BMS。

## 自定义游玩启动流程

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

## 音符移除与注入

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> 使用待处理的 SXGTData 或回退查找
  -> ExtractNoteDataTypeFromLaneData
  -> ClearAllNotes
  -> CustomChartInjector.InjectBmsNotesToLaneData
  -> CustomChartInjector 更新 totalNotes / totalNoteWithTicks
```

基于 `SXGTReaderHook` 的诊断 Hook 已移除。当前核心注入路径为 `SXGTDataHook` 与 `ManagerPlayHook`。

## 媒体替换

- BGA 文件选择：`BgaFileResolver`
- VideoPlayer 查找：`BgaVideoPlayerFinder`
- BGA 应用：`BGAPlayerHook`
- BGM 文件选择：`BgmFileResolver`
- AudioSource 查找：`BgmAudioSourceFinder`
- BGM 加载/播放：`BGMPlayerHook` + `BGMPlayerHook.Playback`
- 同步校正：`BGABGMSyncHook`

已移除初期 `hwa` 文件夹媒体扫描。实际替换时再从专辑文件夹查找所需文件。

## 分数修正

- 独立的 `MaxScore` 修正 Hook 已移除。原版判定公式使用 `bms.totalNotes` 与 `bms.totalNoteWithTicks`。
- `CustomChartInjector` 在注入自定义音符后重新计算这两个值。
- 也不再使用 `ManagerPlay.targetBestScore` 修正。

## 最新文档位置

- 当前状态：[../CURRENT_STATUS.md](../CURRENT_STATUS.md)
- 代码结构：[../03-development/CODE_STRUCTURE.md](../03-development/CODE_STRUCTURE.md)
- 安装/布局：[../01-user-guide/INSTALL_AND_LAYOUT.md](../01-user-guide/INSTALL_AND_LAYOUT.md)
- BMS 选择：[../02-systems/BMS_SELECTION.md](../02-systems/BMS_SELECTION.md)
- 媒体系统：[../02-systems/MEDIA_SYSTEM.md](../02-systems/MEDIA_SYSTEM.md)
- 分数系统：[../02-systems/SCORE_SYSTEM.md](../02-systems/SCORE_SYSTEM.md)
