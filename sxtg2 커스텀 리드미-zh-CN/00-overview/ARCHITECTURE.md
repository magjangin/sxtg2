[한국어](../../sxtg2%20커스텀%20리드미/00-overview/ARCHITECTURE.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/ARCHITECTURE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/ARCHITECTURE.md) · [简体中文](ARCHITECTURE.md)

> 本文档为韩语原版的翻译。

# 当前架构

基准日期：2026-05-15

## 一句话摘要

`sxtg2` 是一个通过 Harmony 与 Reflection 连接游戏内部对象，并将外部 `hwa` 文件夹中的 BMS/媒体/元数据转换为游戏游玩数据后注入的模组。

## 分层结构

```text
Game / Unity
  -> Hooks
  -> Features
  -> Loaders / Processors
  -> Helpers
```

## 主要职责

### Hooks

连接游戏内部的方法或对象。

- `Hooks/Text`：游玩加载文本检测与 BMS 加载辅助路径
- `Hooks/Manager`：MusicSelect / Play 管理器 Hook
- `Hooks/SXGT`：`SXGTData` 构造函数 Hook、原版音符移除、自定义音符数更新
- `Hooks/Audio`：BGA / BGM / 试听替换与同步

### Features

协调游戏流程级别的功能。

- `CustomPlayStartupFlow`：自定义游玩启动流程核心
- `CustomPlayContext`：判断当前选中的自制曲目
- `MusicSelectAnalyzer`：在 MusicSelect 场景注入 TrackData
- `TrackDataAnalyzer`：TrackData 克隆、修改与追加
- `SceneDetector`：场景切换检测与延迟执行

### Loaders

读取外部文件并转换为内部模型。

- `BmsParser`：将 BMS 文件转换为 `ParsedNote`
- `TrackInfoParser`：从 `info.txt` 等解析标题、曲师与难度

### Processors

将解析后的数据转换为游戏对象。

- `CustomChartInjector`：将 `ParsedNote` 转换为 `ShortNote`/`HoldNote` 系列游戏音符并加入 `laneData`

### Helpers

集中管理重复的低层访问逻辑。

- `BmsFileResolver`：BMS 文件选择规则
- `ThumbnailLoader`：缩略图文件加载
- `CustomTrackHelper`：当前自制曲目状态
- `ReflectionHelper`/`TypeFinderHelper`：类型/字段/属性查找
- `GameLaneDataHelper`：`SXGTData.laneData` 访问
- `ManagerMusicSelectBridge`：MusicSelect 管理器访问

## 核心流程

```text
MusicSelect
  -> TrackDataAnalyzer 将自制曲目加入列表
  -> ManagerMusicSelectHook 处理选中曲目状态 / 缩略图 / 试听

PlayStart
  -> ManagerPlayHook
  -> CustomPlayStartupFlow
  -> BmsFileResolver + BmsParser
  -> CustomChartInjector.SetParsedBmsNotes
  -> BGA/BGM 替换
  -> SXGTDataHook 移除原版音符 / 注入自定义音符
```

## 已移除的旧结构

当前架构中已不再包含以下内容：

- `SXGTReaderHook`
- `NumberInterpolatorHook`
- `InitialMediaFileScanner`
- `NoteDataExtractor`、`NoteGroupProcessor`、`NoteMatcher`
- `Models`、`Manipulators`
- 大量用于诊断的 `Diagnostics` 文件

## 遗留风险

- `TextHook` 属于范围较广的文本 setter Hook。
- 部分 UI/Audio 查找基于 `FindObjectsOfType`。
- 若游戏更新导致内部类型或字段名变化，Reflection 路径可能失效。
