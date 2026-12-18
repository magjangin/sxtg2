[한국어](../../sxtg2%20커스텀%20리드미/00-overview/DOCUMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/DOCUMENTATION.md) · [日本語](DOCUMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/DOCUMENTATION.md)

> このドキュメントは韓国語版の翻訳です。

# sxtg2 総合ドキュメント

このドキュメントは 2026-05-15 の整理以降の現在のコード構造を基準としています。

## 現在のコードの基本原則

- 実際のビルド対象は `sxtg2-mod/` です。
- BMS 選択は `Helpers/Track/BmsFileResolver.cs` が共通で担当します。
- BMS パースは `Loaders/BmsParser*.cs` が担当します。
- ゲームノーツ変換／注入は `Processors/CustomChartInjector*.cs` が担当します。
- 元ノーツ削除と `SXGTData` アクセスは `Hooks/SXGT/SXGTDataHook*.cs` が担当します。
- BGA/BGM 差し替えは `Hooks/Audio/*` が担当します。

## 初期化フロー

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

削除された初期化項目:

- `SXGTReaderHook.Initialize`
- `NumberInterpolatorHook.Initialize`
- 初期メディア全体スキャン
- ハイスコア／クリアサウンド差し替えフックは削除されました。

## BMS 選択とパース

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

初期起動時には `Main.BmsBootstrap` が `BmsFileResolver.FindRootAndAlbumBmsFiles` で `hwa` フォルダの BMS をスキャンし統計を出力します。実際のプレイ直前には選択されたトラック／アルバムフォルダ基準で再度 BMS を選択します。

## カスタムプレイ開始フロー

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

## ノーツ削除と注入

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> pending SXGTData 使用またはフォールバック探索
  -> ExtractNoteDataTypeFromLaneData
  -> ClearAllNotes
  -> CustomChartInjector.InjectBmsNotesToLaneData
  -> CustomChartInjector が totalNotes / totalNoteWithTicks を更新
```

`SXGTReaderHook` ベースの診断フックは削除されました。現在のコア注入経路は `SXGTDataHook` と `ManagerPlayHook` です。

## メディア差し替え

- BGA ファイル選択: `BgaFileResolver`
- VideoPlayer 探索: `BgaVideoPlayerFinder`
- BGA 適用: `BGAPlayerHook`
- BGM ファイル選択: `BgmFileResolver`
- AudioSource 探索: `BgmAudioSourceFinder`
- BGM 読込／再生: `BGMPlayerHook` + `BGMPlayerHook.Playback`
- 同期補正: `BGABGMSyncHook`

初期 `hwa` フォルダメディアスキャンは削除されました。実際の差し替え時点でアルバムフォルダから必要なファイルを探します。

## スコア補正

- 個別の `MaxScore` 補正フックは削除されました。元の判定式は `bms.totalNotes` と `bms.totalNoteWithTicks` を使用します。
- `CustomChartInjector` がカスタムノーツ注入後に両方の値を再計算します。
- `ManagerPlay.targetBestScore` 補正も使用しません。

## 最新ドキュメントの場所

- 現在の状況: [../CURRENT_STATUS.md](../CURRENT_STATUS.md)
- コード構造: [../03-development/CODE_STRUCTURE.md](../03-development/CODE_STRUCTURE.md)
- インストール／配置: [../01-user-guide/INSTALL_AND_LAYOUT.md](../01-user-guide/INSTALL_AND_LAYOUT.md)
- BMS 選択: [../02-systems/BMS_SELECTION.md](../02-systems/BMS_SELECTION.md)
- メディアシステム: [../02-systems/MEDIA_SYSTEM.md](../02-systems/MEDIA_SYSTEM.md)
- スコアシステム: [../02-systems/SCORE_SYSTEM.md](../02-systems/SCORE_SYSTEM.md)
