[한국어](../../sxtg2%20커스텀%20리드미/03-development/IMPLEMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/IMPLEMENTATION.md) · [日本語](IMPLEMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/IMPLEMENTATION.md)

> このドキュメントは韓国語版の翻訳です。

# 実装詳細

このドキュメントは **`sxtg2` MOD（現在のソリューション／ビルド対象）** の実装詳細とフック過程を説明します。

## 目次

1. [フック戦略](#フック戦略)
2. [型抽出実装](#型抽出実装)
3. [ノーツ注入実装](#ノーツ注入実装)
4. [コンストラクタ呼び出し実装](#コンストラクタ呼び出し実装)
5. [フィールド設定実装](#フィールド設定実装)
6. [BGA/BGM 差し替え実装](#bgabgm-差し替え実装)

---

## フック戦略

### Harmony パッチ使用

MOD は Harmony ライブラリを使用してゲームメソッドをフックします。

**初期化パターン:**
```csharp
public static void Initialize()
{
    if (_isInitialized) return;
    
    var harmony = new Harmony("sxtg2.HookName");
    var targetType = TypeFinderHelper.FindType("TargetType");
    var targetMethod = targetType.GetMethod("TargetMethod");
    var postfix = new HarmonyMethod(typeof(HookClass).GetMethod("PostfixMethod"));
    
    harmony.Patch(targetMethod, postfix: postfix);
    _isInitialized = true;
}
```

### 主なフックポイント

1. **`SXGTData` コンストラクタ**
   - 目的: `SXGTData` インスタンス保存
   - 場所: `SXGTDataHook.SXGTDataConstructorPostfix`
   - 動作: インスタンスのみ保存、実際の処理は後続で実行

2. **`ManagerPlay` メソッド群**
   - `set_bms`: 譜面データ設定時点
   - `FetchBMSToModules`: BMS ファイルロード時点
   - `GetPatternFromDir`: パターンロード時点
   - 場所: `ManagerPlayHook`
   - 動作: 元ノーツ削除およびカスタム譜面注入をトリガー

3. **テキスト設定（`UnityEngine.UI.Text`、`TMPro.TextMeshProUGUI`）**
   - 目的: `"커스텀 차트"` テキスト検知および BMS 自動注入
   - 場所: `TextHook.TextSetterPrefix`
   - 動作: プレイローディングシーンで `"커스텀 차트"` テキスト検知時に BMS ファイルを自動ロード・注入

4. **`ManagerMusicSelect` メソッド群**
   - `ChangeTrackCursor`: トラック選択変更時点
   - `ChangeLevelCursor`: 難易度選択変更時点
   - 場所: `ManagerMusicSelectHook`
   - 動作: カスタムトラック選択時にサムネイルおよび `demo.ogg` を注入

5. **シーンロードイベント**
   - 目的: シーン変更検知および自動分析
   - 場所: `SceneDetector.OnSceneLoaded`
   - 動作: `MusicSelect` シーンロード時に `TrackData` を自動分析・注入

---

## 型抽出実装

### `laneData` から実際の型を抽出

**場所:** `SXGTDataHook.ClearAllNotes()`

1. `laneData` フィールド取得
2. 各レーン（0～9）のノーツから `note.GetType()` で `ShortNote` / `HoldNote` を判別
3. `_shortNoteType`、`_holdNoteType` にキャッシュし、`GetShortNoteType()` / `GetHoldNoteType()` で返却

---

## ノーツ注入実装

**場所:** `CustomChartInjector.InjectBmsNotesToLaneData()`

1. `SXGTDataHook.GetActualNoteType()` で実ノーツ型を確認し、`CustomChartInjector.CacheEnums(actualNoteType)` で Enum をキャッシュ（2025.12 最適化）。
2. `laneData[lane]` の `List<T>` から要素型を確認。
3. 各 `ParsedNote` について `CreateGameNote(parsedNote, noteDataType)` でインスタンスを生成し `Add` で追加。

---

## コンストラクタ呼び出し実装

**場所:** `CustomChartInjector.CreateGameNote()`

1. `NoteType.Long` または `NoteType.Open` ならホールドノーツとして判定し、`GetHoldNoteType()` / `GetShortNoteType()` を選択。
2. ホールドノーツかつ `Length > 0f` の場合、`duration` (`float`) または `tickTime` (`float[]`) を受け取る 5 引数以上のコンストラクタを優先使用。
3. 見つからなければ 2 引数基本コンストラクタ `(timing, lane)` にフォールバック。

---

## フィールド設定実装

- `FindFieldCaseInsensitive()`: 完全一致を優先し、無ければ大文字小文字無視で `FieldInfo` を取得。
- `SetNoteField()`: `duration`、`tickTime`、`tickLength`、`tickJudge`、`isFinished`、`isHeadJudged`、`elapsedTick` を設定。
- `TrackDataAnalyzer.SetDifficultyFields()`: `track_info.txt` の難易度配列を `Level`/`Level_LITE`（`String[]` 2 桁ゼロ埋め、または `int[]`/`byte[]`/`short[]`）へ反映。

---

## BGA/BGM 差し替え実装

### プレイ開始オーケストレーション（`CustomPlayStartupFlow.cs`）

`ManagerPlayHook.PlayStart.cs` の `OnPlaySceneStart(...)` は `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)` に委譲します:

1. `CustomPlayContext.TryResolveCurrentCustomTrack(...)` で選択中のカスタムトラックとアルバムフォルダを確定。
2. 通常トラックなら状態と待機 `SXGTData` を整理して終了。
3. カスタムトラックなら `CustomTrackHelper.SetSelectedTrack(...)` を更新し、`TextHook.LoadAndInjectBmsForTrack(...)` で BMS を再読込。
4. BGA/BGM 差し替えフラグをリセットし、`BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)` を呼び出し。
5. `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()` を実行し、`CustomChartInjector` が `totalNotes` と `totalNoteWithTicks` を更新。

### BGA / BGM 差し替え & 同期

- **BGA**: `BgaFileResolver` が `*.mp4` を選択、`BgaVideoPlayerFinder` が `VideoPlayer` を取得し `VideoSource.Url` + `file://...` で再生。
- **BGM**: `BgmFileResolver` が `ogg → mp3 → wav` 順で選択、`BgmAudioSourceFinder` が `AudioSource` を選択し、`UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)` コルーチンでロード・再生。
- **同期**: `Main.OnUpdate()` で `BGABGMSyncHook.CheckAndSync()` が Soft Sync（`playbackSpeed` 調整）と Hard Sync（`time` ジャンプ）を実行。

## テキストフック・シーン検知・Steam 更新ブロック

- **`TextHook.cs`**: `UnityEngine.UI.Text` / `TMPro.TextMeshProUGUI` の `text` setter をフックし、Play/Loading シーンで `"커스텀 차트"` を検知したら BMS を自動注入。
- **`SceneDetector/`**: `SceneManager.sceneLoaded` 購読 + 定期チェックで `MusicSelect` 突入を検知し `MusicSelectAnalyzer.AnalyzeMusicSelectScene()` を実行。
- **`SteamManifestLock.cs`**: `steamapps\appmanifest_1802720.acf` に `FileAttributes.ReadOnly` を設定し自動アップデートを防止。

## `TrackData`・サムネイル・デモ注入

- **`TrackDataAnalyzer.cs` 系**: 最初の `TrackData` を複製し `TrackInfoParser.ParseTrackInfo()` のタイトル・アーティスト・難易度を設定して `trackDatas` に追加。`DisplayName` 書き込みはインスタンスフィールド `DisplayName` のみ `GetField` + `SetValue` を使用（読み取りはフィールド優先・無ければ同名プロパティ）。
- **`txt` ファイル形式**:
  ```text
  제목: <曲タイトル>
  아티스트: <作曲者名>
  난이도: 1,2,3
  ```
- **サムネイル**: `ManagerMusicSelectHook.Thumbnail.cs` が `ThumbnailLoader` で `thumb.png`/`thumbnail.png`/`jacket.png` 等を読み `"Jacket Image"`（パスに `"Fullsize Jacket"` を含む）へ適用。
- **デモ／プレビュー**: `ManagerMusicSelectHook.Demo.*` / `.Preview.*` が `demo.*`・`music.*` を非同期ロードして再生。
- **ポーズ画面**: `PauseMethodHelper.cs` が `ManagerPlay.PauseGame()` Postfix で `RG_PS_Pause.jacketImage` と `"Eyecatch Image"` にカスタムサムネイルを設定。

---

## アセンブリ属性および DLL 参照

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

- **MelonLoader**: `{ゲームインストールフォルダ}\MelonLoader\net35\MelonLoader.dll`, `0Harmony.dll`
- **Unity DLL**: `{ゲームインストールフォルダ}\Sixtar Gate STARTRAIL_Data\Managed\` 配下の `UnityEngine*.dll`
- **プロジェクトファイル**: `sxtg2-mod/sxtg2.csproj`

---

## 関連ドキュメント

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md): ゲームロジック分析およびノーツ生成過程
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md): BMS ファイルパース詳細
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): 総合参照ドキュメント
