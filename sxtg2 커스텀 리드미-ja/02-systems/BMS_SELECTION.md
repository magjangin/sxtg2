[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_SELECTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_SELECTION.md) · [日本語](BMS_SELECTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/BMS_SELECTION.md)

> このドキュメントは韓国語版の翻訳です。

# BMS 選択ルール

基準日: 2026-05-15

## 現在の担当ファイル

`Helpers/Track/BmsFileResolver.cs`

このファイルが BMS 拡張子とファイル選択ルールを共通管理します。

## 対応拡張子

- `*.bms`
- `*.bme`
- `*.bml`

## 初期スキャン

初期化時に `Main.BmsBootstrap` が以下のフローで BMS ファイルをスキャンします。

```text
Main.ScanAndParseBmsFiles
  -> BmsFileResolver.FindRootAndAlbumBmsFiles
  -> BmsParser.ParseBmsFileWithStatistics
  -> 最初の成功結果を CustomChartInjector.SetParsedBmsNotes に設定
```

初期スキャンは統計出力と既定譜面設定の用途です。実際のプレイ直前には選択トラック基準で再読込され得ます。

## プレイ直前選択

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack(trackId, hwaFolder, albumFolder)
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

## 選択優先順位

`albumFolder` がある場合:

1. アルバムフォルダ内の `{trackId}.bms/.bme/.bml`
2. アルバムフォルダ内の最初の BMS/BME/BML

その後のフォールバック:

3. `hwa` 全サブフォルダ内の `{trackId}.bms/.bme/.bml`
4. `hwa` のアルバムフォルダ群のうち最初の BMS/BME/BML
5. `hwa` ルートの最初の BMS/BME/BML

## `TrackData` 注入での使用

`TrackDataAnalyzer` はアルバムフォルダ候補を `BmsFileResolver.GetAlbumFoldersOrRootWithBms` で取得し、各フォルダの BMS リストは `BmsFileResolver.FindInFolder` で取得します。

## 注意

同じフォルダに BMS ファイルが複数ある場合、現在は最初のファイルを使用します。複数難易度／パターン選択 UI はまだ別途実装されていません。
