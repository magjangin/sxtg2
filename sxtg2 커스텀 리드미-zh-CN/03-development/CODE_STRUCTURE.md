[한국어](../../sxtg2%20커스텀%20리드미/03-development/CODE_STRUCTURE.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/CODE_STRUCTURE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/CODE_STRUCTURE.md) · [简体中文](CODE_STRUCTURE.md)

> 本文档为韩语原版的翻译。

# 代码结构

基准日期：2026-11-30（v1.5.0）

> **说明：** 本文档撰写于合并早期 87 个拆分文件之前；当前 `sxtg2-mod/` 已合并为 **18** 个单文件形态的功能/Hook/辅助文件（截至 v1.6.2 共 25 个文件）。最新目录结构与 Hook 列表请参考 [README.zh-CN.md](../../README.zh-CN.md) 与 [AGENTS.md](../../AGENTS.md)。

本文档基于 `sxtg2-mod/` 代码结构，不含 `bin`、`obj`、`.vs` 产物。

## 文件数量

- C# 文件：18 个（`sxtg2-mod/`，含 `Properties/AssemblyInfo.cs`）
- 主源码根目录：`sxtg2-mod/`

## 目录结构（合并前基准）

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

## 已移除的旧结构

以下文件/目录在当前代码中已不存在：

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

`Main` 是 MelonLoader 的入口点。

```text
Main/
├── Main.cs                 # 字段与 MelonInfo 目标类
├── Main.Initialization.cs  # Hook/Feature 初始化
├── Main.UpdateLoop.cs      # SceneDetector、BGA/BGM 同步
└── Main.BmsBootstrap.cs    # 启动时 BMS 扫描/统计/默认谱面设置
```

初始化顺序：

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

核心职责：

- `CustomPlayStartupFlow`：协调游玩开始时的自制曲目确认、BMS 加载、媒体替换与音符注入。
- `MusicSelectAnalyzer`：在 MusicSelect 场景查找 TrackData 列表并注入自制曲目。
- `TrackDataAnalyzer`：负责克隆原版 TrackData、应用 `info.txt`、设置难度及加入 `trackDatas` 列表。
- `SceneDetector`：负责场景切换检测与延迟执行。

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

没有初期全量媒体扫描，而是在实际替换时从专辑文件夹选择文件。

### Manager

```text
Hooks/Manager/
├── ManagerMusicSelectHook*.cs
└── ManagerPlayHook/
```

- `ManagerMusicSelectHook`：处理选择变更、缩略图与 preview 试听音乐。
- `ManagerPlayHook`：负责检测游玩开始及在原版 `PauseGame` 之后应用自定义曲绘。

### SXGT

```text
Hooks/SXGT/
├── SXGTDataHook.cs
├── SXGTDataHook.NoteOps.cs
├── SXGTDataHook.NoteOps.Constructors.cs
├── SXGTDataHook.NoteTypeExtraction.cs
└── SXGTDataHook.Pending.cs
```

`SXGTReaderHook` 已移除，当前注入核心为 `SXGTDataHook`。

### Text

```text
Hooks/Text/
├── TextHook.cs
├── TextHook.Initialization.cs
├── TextHook.BmsLoader.cs
├── TextHook.BmsLoader.Search.cs
└── TextHook.TrackFinder.cs
```

`TextHook` 是通过在游玩加载文本中检测 `"커스텀 차트"` 来触发 BMS 加载的辅助路径。

## Helpers

重要辅助类：

- `Helpers/Track/BmsFileResolver.cs`：BMS 扩展名与文件选择规则
- `Helpers/Track/CustomTrackHelper.cs`：当前所选自制曲目状态
- `Helpers/Track/ThumbnailLoader.cs`：加载缩略图文件
- `Helpers/Track/TrackDataCloner.cs`：克隆 TrackData
- `Helpers/ManagerMusicSelectBridge.cs`：访问 ManagerMusicSelect
- `Helpers/Reflection/*`：类型/字段/方法查找
- `Helpers/Game/GameLaneDataHelper.cs`：访问 `SXGTData.laneData`
- `Helpers/Pause/*`：为原版暂停弹窗的 `jacketImage` 应用自定义缩略图
- `Helpers/Screen/*`：在 PlayLoading/Result 应用曲绘图片

## Loaders

```text
Loaders/
├── BmsParser.cs
├── BmsParser.Processing.cs
└── TrackInfoParser.cs
```

- `BmsParser`：将 BMS 文本/文件转换为 `ParsedNote`。
- `TrackInfoParser`：从 `info.txt`/`trackinfo.txt` 等读取标题、曲师与难度。

## Processors

```text
Processors/
├── CustomChartInjector.cs
├── CustomChartInjector.FieldSetter.cs
├── CustomChartInjector.NoteConstructors.cs
├── CustomChartInjector.NoteEnums.cs
└── CustomChartInjector.NoteFactory.cs
```

`CustomChartInjector` 将解析后的 BMS 音符创建为实际游戏音符对象并加入 `laneData`。
