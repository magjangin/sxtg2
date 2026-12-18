[한국어](../../sxtg2%20커스텀%20리드미/00-overview/ARCHITECTURE.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/ARCHITECTURE.md) · [日本語](ARCHITECTURE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/ARCHITECTURE.md)

> このドキュメントは韓国語版の翻訳です。

# 現在のアーキテクチャ

基準日: 2026-05-15

## 一行要約

`sxtg2` は、ゲーム内部オブジェクトを Harmony と Reflection で接続し、外部 `hwa` フォルダの BMS／メディア／メタデータをゲームプレイデータへ変換して注入する MOD です。

## レイヤー

```text
Game / Unity
  -> Hooks
  -> Features
  -> Loaders / Processors
  -> Helpers
```

## 主な責務

### Hooks

ゲーム内部のメソッドやオブジェクトを接続します。

- `Hooks/Text`: プレイローディングテキスト検知と BMS ロード補助経路
- `Hooks/Manager`: MusicSelect / Play マネージャーのフック
- `Hooks/SXGT`: `SXGTData` コンストラクタフック、元ノーツ削除、カスタムノーツ数更新
- `Hooks/Audio`: BGA / BGM / プレビュー差し替えおよび同期

### Features

ゲームフロー単位の機能を調停します。

- `CustomPlayStartupFlow`: カスタムプレイ開始フローの中心
- `CustomPlayContext`: 現在選択中のカスタムトラック判別
- `MusicSelectAnalyzer`: MusicSelect シーンでの TrackData 注入
- `TrackDataAnalyzer`: TrackData 複製／修正／追加
- `SceneDetector`: シーン変更検知と遅延実行

### Loaders

外部ファイルを読み込み、内部モデルへ変換します。

- `BmsParser`: BMS ファイルを `ParsedNote` に変換
- `TrackInfoParser`: `info.txt` 等からタイトル／アーティスト／難易度をパース

### Processors

パースされたデータをゲームオブジェクトに変換します。

- `CustomChartInjector`: `ParsedNote` を `ShortNote`/`HoldNote` 系ゲームノーツへ変換し `laneData` に追加

### Helpers

繰り返される低レベルアクセスを集約します。

- `BmsFileResolver`: BMS ファイル選択ルール
- `ThumbnailLoader`: サムネイルファイル読込
- `CustomTrackHelper`: 現在のカスタムトラック状態
- `ReflectionHelper`/`TypeFinderHelper`: 型／フィールド／プロパティ探索
- `GameLaneDataHelper`: `SXGTData.laneData` アクセス
- `ManagerMusicSelectBridge`: MusicSelect マネージャーアクセス

## コアフロー

```text
MusicSelect
  -> TrackDataAnalyzer がカスタムトラックをリストに追加
  -> ManagerMusicSelectHook が選択トラック状態／サムネイル／プレビューを処理

PlayStart
  -> ManagerPlayHook
  -> CustomPlayStartupFlow
  -> BmsFileResolver + BmsParser
  -> CustomChartInjector.SetParsedBmsNotes
  -> BGA/BGM 差し替え
  -> SXGTDataHook が元ノーツ削除／カスタムノーツ注入
```

## 削除された過去構造

現在のアーキテクチャには以下は存在しません。

- `SXGTReaderHook`
- `NumberInterpolatorHook`
- `InitialMediaFileScanner`
- `NoteDataExtractor`、`NoteGroupProcessor`、`NoteMatcher`
- `Models`、`Manipulators`
- 大量診断用の `Diagnostics` ファイル

## 残るリスク

- `TextHook` は広範囲なテキスト setter フックです。
- 一部の UI/Audio 探索は `FindObjectsOfType` ベースです。
- ゲームアップデートで内部型／フィールド名が変わると Reflection 経路が壊れる可能性があります。
