# ゲームロジック分析 (Part 2)

> [メインドキュメントへ戻る](GAME_LOGIC.md)

## 実行タイミング

### BMS ファイル注入タイミング

**✅ 正しいタイミング: プレイローディングシーンで `"커스텀 차트"` テキスト検知時**
```csharp
// TextHook.TextSetterPrefix で自動検知
private static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    // プレイローディングシーンのみで処理
    if (currentScene.Contains("Play") || currentScene.Contains("Loading"))
    {
        if (__0.Contains("커스텀 차트"))
        {
            // Track ID ベースで BMS ファイル探索および注入
            LoadAndInjectBmsForTrack(trackId);
        }
    }
}
```

**重複注入防止（コード基準）:**
- `TextHook` には `_bmsInjected` フラグがあり、同シーンで `"커스텀 차트"` テキストが複数回セットされても **BMS パース／セットを 1 回に制限**します。
- このフラグは `SceneDetector` がシーン変更時に `TextHook.ResetInjectionFlag()` でリセットします。

### 元ノーツ削除タイミング

**❌ 誤ったタイミング: `SXGTData` コンストラクタ直後**
```csharp
// 問題: ノーツがまだ完全に初期化されていない
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    ClearAllNotes(__instance);  // ❌ 早すぎる！
}
```

**✅ 正しいタイミング: `ManagerPlayHook` メソッド呼び出し時**
```csharp
// ManagerPlayHook.set_bms 呼び出し時
private static void SetBmsPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正しいタイミング
}

// ManagerPlayHook.FetchBMSToModules 呼び出し時
private static void FetchBMSToModulesPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正しいタイミング
}

// ManagerPlayHook.GetPatternFromDir 呼び出し時
private static void GetPatternFromDirPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正しいタイミング
}
```

### サムネイルおよびデモ注入タイミング

**✅ 正しいタイミング: MusicSelect シーンでトラック選択変更時**
```csharp
// ManagerMusicSelectHook.ChangeTrackCursorPostfix
private static void ChangeTrackCursorPostfix(object __instance, int delta)
{
    // カスタムトラックの場合サムネイルおよび demo.ogg 注入
    InjectThumbnailAndDemo(__instance);
}
```

### 実行順序

```text
1. SXGTData コンストラクタ呼び出し
   └─ SXGTDataHook.SXGTDataConstructorPostfix
      └─ インスタンスのみ保存（削除はしない）

2. ManagerPlay.set_bms 呼び出し
   └─ ManagerPlayHook.SetBmsPostfix
      ├─ （カスタムトラックの場合）TextHook.LoadAndInjectBmsForTrack(...) で BMS 再探索／再パース
      ├─ BGAPlayerHook / BGMPlayerHook でメディア差し替え 1 回試行
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ 元ノーツ削除 (ClearAllNotes) + 型／コンストラクタキャッシュ
         ├─ カスタム譜面注入 (InjectBmsNotesToLaneData)
         └─ totalNotes / totalNoteWithTicks 更新
```

---

## 主要メソッド呼び出し順序

### MusicSelect シーン → トラック注入

```text
1. MusicSelect シーン読込
   ↓
2. SceneDetector.OnSceneLoaded（シーン変更検知）
   └─ MusicSelectAnalyzer.AnalyzeMusicSelectScene（短い遅延）
      ├─ ManagerMusicSelect インスタンス探索
      ├─ trackDatas リストから最初の TrackData をコピー
      ├─ TrackInfoParser.ParseTrackInfo()（txt ファイルパース）
      │  ├─ タイトルパース
      │  ├─ アーティストパース
      │  └─ 難易度パース
      ├─ TrackData フィールド設定
      │  ├─ DisplayName 設定（インスタンスフィールド `DisplayName` に SetValue、`TrackDataAnalyzer.Inject`）
      │  ├─ Artist 設定
      │  └─ Level / Level_LITE 配列設定
      └─ trackDatas リストに追加
   ↓
3. トラック選択変更 (ManagerMusicSelectHook.ChangeTrackCursorPostfix)
   ├─ 現在選択されたトラック情報確認
   └─ カスタムトラックの場合サムネイル注入
   ↓
4. PlayPreview 呼び出し（ゲーム内部）
   └─ ManagerMusicSelectHook.PlayPreviewPrefix（フック）
      ├─ カスタムトラック確認
      ├─ 元の preview 再生ブロック (return false)
      └─ カスタム音楽再生
         ├─ BGM ソース探索およびミュート
         ├─ アルバムフォルダから音楽ファイル探索
         │  ├─ 第 1 優先: demo.ogg, demo.mp3, demo.wav
         │  └─ 第 2 優先: music.ogg, music.mp3, music.wav
         └─ コルーチンで非同期ロードおよび再生
```

### ゲーム開始 → ノーツ生成

```text
4. プレイローディングシーン
   ↓
5. TextHook.TextSetterPrefix（テキスト設定検知）
   └─ `"커스텀 차트"` テキスト検知時
      ├─ ManagerMusicSelect.currentSelectedTrack.ID 取得
      ├─ hwa フォルダから BMS ファイル探索（Track ID ベース）
      ├─ BmsParser.ParseBmsFile() 呼び出し
      └─ CustomChartInjector.SetParsedBmsNotes() 設定
   ↓
6. ManagerPlay.FetchBMSToModules() または GetPatternFromDir()
   ↓
7. SXGTReader.ReadBMSFile()
   ↓
8. SXGTData コンストラクタ呼び出し
   ├─ laneData 初期化
   ├─ 元ノーツ追加
   └─ SXGTDataHook.SXGTDataConstructorPostfix（フック）
      └─ インスタンス保存（削除はしない）
   ↓
9. ManagerPlay.set_bms(SXGTData)
   └─ ManagerPlayHook.SetBmsPostfix（フック）
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ 元ノーツ削除
         │  ├─ laneData から実際の型を抽出
         │  └─ ShortNote/HoldNote 型保存
         └─ カスタム譜面注入
            ├─ 型別ノーツ生成
            │  ├─ ShortNote: GetShortNoteType() 使用
            │  └─ HoldNote: GetHoldNoteType() 使用
            └─ laneData に追加
```

### ノーツ生成詳細過程

```text
CreateGameNote(parsedNote, noteDataType)
├─ ノーツタイプ確認 (Normal vs Long/Open)
├─ 型選択
│  ├─ Normal -> ShortNote 型
│  └─ Long/Open -> HoldNote 型
├─ コンストラクタ探索
│  ├─ ホールドノーツ: duration/tickTime を受け取るコンストラクタ優先
│  └─ 通常ノーツ: 基本コンストラクタ
├─ コンストラクタ呼び出し
│  ├─ ShortNote: (timing, targetLane)
│  └─ HoldNote: (timing, nType, nColor, targetLane, duration) または (timing, targetLane)
├─ フィールド設定
│  ├─ nType, nColor
│  └─ ホールドノーツ: duration, tickTime, tickLength, tickJudge 等
└─ 返却
```

---

## コアポイント要約

### 1. 型構造
- **base 型**: `RhythmGame.Note`
- **派生型**: `RhythmGame.ShortNote`、`RhythmGame.HoldNote`
- **`laneData`**: `Dictionary<int, List<Note>>`（base 型使用）

### 2. 型抽出
- **タイミング**: `SXGTData` コンストラクタ呼び出し後、元ノーツ削除前
- **方法**: `note.GetType()` で実際の型を確認
- **保存**: 型別に静的変数へ保存

### 3. ノーツ生成
- **通常ノーツ**: `ShortNote` 型使用
- **ホールドノーツ**: `HoldNote` 型使用
- **コンストラクタ**: ホールドノーツは `duration` または `tickTime` をコンストラクタに渡す

### 3-1. ノーツカラー規則（コード基準）
- レーン 9（OPEN/CLOSE）→ `OPEN`
- レーン 4, 5 → `RED`
- その他 → `BLUE`

### 4. 実行タイミング
- **元ノーツ削除**: `ManagerPlayHook` メソッド呼び出し時点
- **カスタム譜面注入**: 元ノーツ削除直後

### 4-1. スコア／終了判定値更新（現在コード基準）
- `CustomChartInjector` が注入されたノーツ数を集計します。
- `SXGTData.totalNotes` と `totalNoteWithTicks` を更新します。
- `MaxScore`、`targetBestScore` の直接補正は使用しません。

> 参考: `NumberInterpolatorHook` は現在のコードで無効化されています。

### 5. `tickTime` 生成規則
- 最初のティック: `timing + 0.188秒`
- 間隔: `0.094秒`
- 最後のティック: `timing + duration` より前

### 6. BGA/BGM 同期（現在コード基準）
- 差し替え後、`BGABGMSyncHook` が短い内部周期で BGA/BGM 時間差を測定し、誤差範囲に応じて Soft Sync（速度調整）または Hard Sync（強制移動）を適用します。

---

## 技術スタックおよび DLL 参照

### プロジェクト設定

- **ターゲットフレームワーク**: .NET Framework 4.7.2
- **プロジェクトファイル**: `sxtg2-mod/sxtg2.csproj`

### アセンブリ属性

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**場所**: `sxtg2-mod/Main/`（エントリー: `Main.cs`）

### DLL 参照

#### MelonLoader 関連
- **MelonLoader.dll**: MelonLoader フレームワーク
  - パス: `{ゲームインストールフォルダ}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: Harmony パッチングライブラリ
  - パス: `{ゲームインストールフォルダ}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine 関連
すべての Unity DLL は `{ゲームインストールフォルダ}\Sixtar Gate STARTRAIL_Data\Managed\` パスにあります。

- **UnityEngine.dll**: Unity エンジンコア
- **UnityEngine.CoreModule.dll**: Unity コアモジュール
- **UnityEngine.AudioModule.dll**: オーディオモジュール
- **UnityEngine.VideoModule.dll**: ビデオモジュール
- **UnityEngine.UnityWebRequestModule.dll**: Web リクエストモジュール
- **UnityEngine.UnityWebRequestAudioModule.dll**: オーディオ Web リクエストモジュール
- **UnityEngine.UnityWebRequestTextureModule.dll**: テクスチャ Web リクエストモジュール
- **UnityEngine.InputLegacyModule.dll**: 入力モジュール
- **UnityEngine.ImageConversionModule.dll**: 画像変換モジュール
- **UnityEngine.UI.dll**: Unity UI モジュール

**プロジェクトファイル参照**: `sxtg2-mod/sxtg2.csproj`

---

## 関連ドキュメント

- [BMS_PARSING.md](BMS_PARSING.md): BMS ファイルパース詳細
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md): 実装詳細およびフック過程
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): 総合参照ドキュメント
