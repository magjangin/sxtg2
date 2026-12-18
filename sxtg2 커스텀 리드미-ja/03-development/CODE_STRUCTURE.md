[한국어](../../sxtg2%20커스텀%20리드미/03-development/CODE_STRUCTURE.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/CODE_STRUCTURE.md) · [日本語](CODE_STRUCTURE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/CODE_STRUCTURE.md)

> このドキュメントは韓国語版の翻訳です。

# コード構造

基準日: 2026-11-30（v1.5.0）

> **案内:** このドキュメントは過去の 87 分割ファイル構造を統合する前の基準で作成されており、現在の `sxtg2-mod/` は単一の機能・フック・ヘルパーファイル **18 個**（v1.6.2 時点では 25 ファイル）に統合されています。最新の構成とフック一覧は [README.ja.md](../../README.ja.md) および [AGENTS.md](../../AGENTS.md) を参照してください。

このドキュメントは `sxtg2-mod/` コード基準です。`bin`、`obj`、`.vs` 成果物は除外します。

## ファイル数

- C# ファイル: 18 個（`sxtg2-mod/`、`Properties/AssemblyInfo.cs` 含む）
- 主なソースルート: `sxtg2-mod/`

## ディレクトリ構造（統合前ベースライン）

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

## 削除された過去構造

以下のファイル／領域は現在のコードには存在しません。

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

`Main` は MelonLoader エントリーポイントです。

```text
Main/
├── Main.cs                 # フィールドと MelonInfo 対象クラス
├── Main.Initialization.cs  # Hook/Feature 初期化
├── Main.UpdateLoop.cs      # SceneDetector、BGA/BGM sync
└── Main.BmsBootstrap.cs    # 起動時 BMS スキャン／統計／既定譜面設定
```

初期化順序:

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

要点:

- `CustomPlayStartupFlow`: プレイ開始時のカスタムトラック確定、BMS ロード、メディア差し替え、ノーツ注入を調停します。
- `MusicSelectAnalyzer`: MusicSelect シーンで TrackData リストを探しカスタムトラックを注入します。
- `TrackDataAnalyzer`: 元の TrackData 複製、`info.txt` 適用、難易度設定、`trackDatas` リスト追加を担当します。
- `SceneDetector`: シーン変更検知と遅延実行を担当します。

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

初期の全メディアスキャンはありません。実際の差し替え時点でアルバムフォルダからファイルを選択します。

### Manager

```text
Hooks/Manager/
├── ManagerMusicSelectHook*.cs
└── ManagerPlayHook/
```

- `ManagerMusicSelectHook`: 選択変更、サムネイル、preview 音楽を処理します。
- `ManagerPlayHook`: プレイ開始検知と、元の `PauseGame` 以降のカスタムジャケット適用を担当します。

### SXGT

```text
Hooks/SXGT/
├── SXGTDataHook.cs
├── SXGTDataHook.NoteOps.cs
├── SXGTDataHook.NoteOps.Constructors.cs
├── SXGTDataHook.NoteTypeExtraction.cs
└── SXGTDataHook.Pending.cs
```

`SXGTReaderHook` は削除されました。注入の核は `SXGTDataHook` です。

### Text

```text
Hooks/Text/
├── TextHook.cs
├── TextHook.Initialization.cs
├── TextHook.BmsLoader.cs
├── TextHook.BmsLoader.Search.cs
└── TextHook.TrackFinder.cs
```

`TextHook` はプレイローディングテキストから `"커스텀 차트"` を検知して BMS ロードをトリガーする補助経路です。

## Helpers

主なヘルパー:

- `Helpers/Track/BmsFileResolver.cs`: BMS 拡張子とファイル選択ルール
- `Helpers/Track/CustomTrackHelper.cs`: 現在選択中のカスタムトラック状態
- `Helpers/Track/ThumbnailLoader.cs`: サムネイルファイル読込
- `Helpers/Track/TrackDataCloner.cs`: TrackData 複製
- `Helpers/ManagerMusicSelectBridge.cs`: ManagerMusicSelect アクセス
- `Helpers/Reflection/*`: 型／フィールド／メソッド探索
- `Helpers/Game/GameLaneDataHelper.cs`: `SXGTData.laneData` アクセス
- `Helpers/Pause/*`: 元のポーズウィンドウの `jacketImage` にカスタムサムネイル適用
- `Helpers/Screen/*`: PlayLoading/Result ジャケット画像適用

## Loaders

```text
Loaders/
├── BmsParser.cs
├── BmsParser.Processing.cs
└── TrackInfoParser.cs
```

- `BmsParser`: BMS テキスト／ファイルを `ParsedNote` に変換します。
- `TrackInfoParser`: `info.txt`/`trackinfo.txt` 等からタイトル、アーティスト、難易度を読み込みます。

## Processors

```text
Processors/
├── CustomChartInjector.cs
├── CustomChartInjector.FieldSetter.cs
├── CustomChartInjector.NoteConstructors.cs
├── CustomChartInjector.NoteEnums.cs
└── CustomChartInjector.NoteFactory.cs
```

`CustomChartInjector` はパース済み BMS ノーツを実際のゲームノーツオブジェクトとして生成し、`laneData` に追加します。
