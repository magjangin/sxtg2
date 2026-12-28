[한국어](../docs/hooks-and-pipeline.md) · [English](../docs-en/hooks-and-pipeline.md) · [日本語](hooks-and-pipeline.md) · [简体中文](../docs-zh-CN/hooks-and-pipeline.md)

> このドキュメントは韓国語版の翻訳です。

# sxtg2 コアフックシグネチャおよび注入パイプライン

> 基準バージョン: `v1.6.2`（2026-12-17、Sixtar Gate: STARTRAIL レガシー Mono、Unity `2020.3.9f1`）。

## 1. MelonLoader 属性

- `[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]`
- `[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.6.2", "화영왕")]`
- `[assembly: HarmonyDontPatchAll]`（`SafePatcher.PatchAll` が `[HarmonyPatch]` クラスを 1 つずつ適用し、失敗したクラスのみスキップ）

## 2. 起動シーケンス（`Main.OnInitializeMelon`）

1. `LogRuntimeVersion` — ゲーム／Unity バージョンをログ出力し、Unity が `2020.3.9f1` でなければ警告（バージョンガード）
2. `ModLog.RegisterPreferences` → `SaveCustomKeyConfig.Initialize`（`config.txt` 読み込み・整理、サドゥン／ヒドゥン・フェードを 0 に初期化）→ `hwa\` フォルダ作成 → `NoteSpriteHook.Initialize`（CustomNotes PNG 読み込み）
3. `SafePatcher.PatchAll`
4. `SceneManager.activeSceneChanged` を購読 → プレイシーン突入ごとに設定再読み込み・オーバーレイ状態リセット

## 3. Harmony パッチ対象

| 対象クラス | メソッドおよびパッチ種別 | パッチクラス（ファイル） | 役割 |
| --- | --- | --- | --- |
| `ManagerPlay` | `FetchBMSToModules` (Prefix / Postfix) | `ManagerPlayHook` (`GameplayHooks.cs`) | Prefix: カスタム譜面・BGM/BGA 注入 / Postfix: 判定範囲更新 |
| `ManagerPlay` | `CheckBGMStart` (Prefix) | `ManagerPlayHook` | カスタム BGM 読み込み中は開始を保留 |
| `ManagerPlay` | `CheckGameFinished(float)` (Prefix) | `AutoPlayHook` (`JudgeAndScoreHooks.cs`) | `CurrentTimeSeconds` を追跡 |
| `TrackData` | `GetJacketSprite()`、`GetThumbSprite`、`GetAudioClip()`、`GetLoadingAnimation`、`GetSixtarPatternDirectory`（2 オーバーロード）(Prefix) | `TrackDataMediaHook` (`GameplayHooks.cs`) | カスタムジャケット・リソースをドナートラックへ委譲 |
| `NoteGenerator` | `Generate` (Postfix) | `NoteSpriteHook`、`LaneCoverHook` | カスタムノーツスキン / レーンカバーマスク |
| `NoteGenerator` | `Start` (Postfix) | `NoteSpeedChaosHook` (`NoteVisualHooks.cs`) | `notePreGenerateTime` を延長（型チェック後） |
| `RG_NoteObject` | `CalculatePosition` (Postfix) | `NoteSwayHook`、`NoteSpeedChaosHook`、`LaneCoverHook` | 揺れ・スピードカオス・カバー境界を更新 |
| `RG_NoteObject` | `SetTiming` (Postfix) | `CustomNoteSkin` | インベントリプレビューのノーツスキン |
| `RG_PS_Judgement` | `Update` (Postfix) | `AutoPlayHook` | オートプレイ |
| `RG_PS_Judgement` | `Update`、`CalculateJudgeScore(float)` (Transpiler) | `JudgeScoreMaxHook` | 満点定数 → `MaxScore` |
| `RG_PS_Judgement`、`JudgeCounter`、`JudgeTextViewer`、`RedStarCounter` | `JudgeAction`、`JudgeDivergence`、`TryJudgeShortNote`、`AddJudge`、`OnGetJudge`（第 1 引数 `EJudges`、Prefix） | `AllPerfectJudgeHook` | スコア・判定テキスト・カウンターを BLUESTAR に強制（重複対象を除外）。v1.6.5 から `FastSlowMeter` を除外し、Fast/Slow（ms）ウィジェットは実際の判定を受け取る |
| `RG_PS_Judgement` | `TryJudgeShortNote(float, Note)`（Prefix `__state` + Postfix） | `JudgmentBar_TryJudgeShortNote_Patch` (`JudgmentBarFeature.cs`) | ウィジェットや `AllPerfect` に関係なく実際の誤差・判定を判定バーへ記録。Prefix が元メソッドの `adjustSync` 減算前の `judgeTime` を渡す（v1.6.6） |
| `ManagerMusicSelect` | `Awake` (Postfix) | `ManagerMusicSelectHook`、`CustomMarathonMusicSelectHook` | カスタムトラック注入・`CustomPlayState` 初期化 / マラソン中断 |
| `ManagerMusicSelect` | `PlayPreview` (Prefix) | `ManagerMusicSelectHook` | カスタム楽曲プレビュー再生 |
| `ManagerMusicSelect` | `MoveToPlayLoadingScene` (Prefix) | `CustomMarathonMusicSelectHook` | マラソン準備 |
| `ManagerResult` | `Start` (Postfix)、`BackToMusicSelect` (Prefix)、`GetKeyMap` (Postfix) | `CustomMarathonResultHook` | マラソン結果登録 / 次の曲 / Esc 中断 |
| `ManagerResult` | `PostRequestPlayResult`、`ComparePlayResultHighScore` (Prefix) | `ResultSaveBlockHook` | カスタム楽曲・チート時のランキング／記録保存をブロック |
| `Setter_NoteSkin`、`InventoryPopup.RefreshNoteGenerate(string)`、`InventoryItemInfo.GetThumbnailSprite`、`CSVParser.GetLocalizedString`、`ConfirmWindow.RefreshItemInfo`、`UserAccountModule.SaveUserData`、`Util.GetNoteSkinDir` | 各 Prefix/Postfix/Finalizer | `CustomNoteSkin` | インベントリのカスタムノーツスキン UI・選択・保存セーフガード |

## 4. カスタム楽曲注入パイプライン

1. 選曲 `Awake` → `TrackDataAnalyzer.InjectCustomTracks`: `hwa\` と各アルバムサブフォルダごと（フォルダ単位の例外分離）に最初の `*.bms/*.bme/*.bml` と楽曲情報 txt を読み込み、`CustomTrackData`（ID `CUSTOM_<FNV-1a 64>`）をリストに追加
2. 曲開始 → `ManagerPlay.FetchBMSToModules` Prefix: `BmsParser.ParseBmsFileWithStatistics`（最終更新日時キャッシュ）→ `CustomChartInjector.InjectBmsNotesToLaneData` で `laneData` を差し替え → BGM（`UnityWebRequest` コルーチン）・BGA（`VideoPlayer.url`）を差し替え
3. `CheckBGMStart` Prefix が BGM 読み込み完了まで開始を保留し、`OnUpdate` の `BGABGMSyncHook` が BGA を BGM 時間に同期（`isPrepared` を確認、ループ動画は長さで割った余り、BGM より短い非ループ動画は終了後そのまま — `Helpers\BgaSyncMath.cs`）
4. リザルト画面: `ResultSaveBlockHook` がサーバー送信・ハイスコア保存をブロック、マラソン中は次の曲へ遷移

## 5. MOD ソースファイル（`sxtg2-mod/`、C# 26 ファイル）

- **エントリーポイント・パッチ管理:** `Main\Main.cs`、`Main\SafePatcher.cs`
- **フック:** `Hooks\GameplayHooks.cs`、`Hooks\AudioHooks.cs`、`Hooks\JudgeAndScoreHooks.cs`、`Hooks\NoteVisualHooks.cs`、`Hooks\LaneCoverHook.cs`、`Hooks\LaneCoverHook.Debug.cs`
- **機能モジュール:** `Features\MusicSelectFeature.cs`、`Features\JudgmentBarFeature.cs`、`Features\CustomMarathonFeature.cs`、`Features\CustomNoteSkinFeature.cs`、`Features\KeyViewerFeature.cs`
- **ヘルパー:** `Helpers\ModHelpers.cs`、`Helpers\BgaSyncMath.cs`、`Helpers\ConfigValueParser.cs`、`Helpers\LaneCoverBand.cs`、`Helpers\SaveCustomKeyConfig.cs`、`Helpers\SaveCustomKeyConfig.IO.cs`、`Helpers\SaveCustomKeyConfig.Parsing.cs`
- **ローダー:** `Loaders\BmsParser.cs`(`.Notes`·`.Timeline`)、`Loaders\BmsControlFlow.cs`、`Loaders\TrackInfoParser.cs`、`Loaders\CustomNoteLoaders.cs`
- **プロセッサ・モデル・メタ:** `Processors\CustomChartInjector.cs`、`Models\CustomTrackData.cs`、`Properties\AssemblyInfo.cs`
- ロジックテスト（`sxtg2.LogicTests`）は `BmsParser.cs`、`LaneCoverBand.cs`、`ConfigValueParser.cs`、`BgaSyncMath.cs` をそのままリンクして検証します。
