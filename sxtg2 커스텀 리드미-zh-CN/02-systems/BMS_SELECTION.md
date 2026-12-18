[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_SELECTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_SELECTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/BMS_SELECTION.md) · [简体中文](BMS_SELECTION.md)

> 本文档为韩语原版的翻译。

# BMS 选择规则

基准日期：2026-05-15

## 当前负责文件

`Helpers/Track/BmsFileResolver.cs`

该文件统一管理 BMS 扩展名与文件选择规则。

## 支持扩展名

- `*.bms`
- `*.bme`
- `*.bml`

## 初始扫描

初始化时 `Main.BmsBootstrap` 按以下流程扫描 BMS 文件：

```text
Main.ScanAndParseBmsFiles
  -> BmsFileResolver.FindRootAndAlbumBmsFiles
  -> BmsParser.ParseBmsFileWithStatistics
  -> 将首个成功结果设置到 CustomChartInjector.SetParsedBmsNotes
```

初始扫描用于输出统计和设置默认谱面。实际游玩前夕可根据所选曲目重新加载。

## 游玩前夕选择

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack(trackId, hwaFolder, albumFolder)
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

## 选择优先级

若有 `albumFolder`：

1. 专辑文件夹内的 `{trackId}.bms/.bme/.bml`
2. 专辑文件夹内的第一个 BMS/BME/BML

随后的回退顺序：

3. `hwa` 所有子文件夹中的 `{trackId}.bms/.bme/.bml`
4. `hwa` 专辑文件夹中的第一个 BMS/BME/BML
5. `hwa` 根目录中的第一个 BMS/BME/BML

## 在 `TrackData` 注入中的使用

`TrackDataAnalyzer` 通过 `BmsFileResolver.GetAlbumFoldersOrRootWithBms` 获取候选专辑文件夹，并通过 `BmsFileResolver.FindInFolder` 获取各文件夹的 BMS 列表。

## 注意

同一文件夹下存在多个 BMS 文件时，目前使用第一个文件。多难度/谱面选择 UI 尚未单独实现。
