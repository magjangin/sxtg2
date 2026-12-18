[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/GAME_LOGIC.md) · [日本語](GAME_LOGIC.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/GAME_LOGIC.md)

> このドキュメントは韓国語版の翻訳です。

# ゲームロジック分析

このドキュメントは **Sixtar Gate: STARTRAIL** ゲームの実際のロジックを分析したものです。実際のゲーム型構造、ノーツ生成過程、型抽出方法、実行タイミングなどを詳しく説明します。

## 目次

1. [ゲーム型構造](#ゲーム型構造)
2. [`laneData` 構造](#lanedata-構造)
3. [ノーツ生成過程](#ノーツ生成過程)
4. [型抽出過程](#型抽出過程)
5. [実行タイミング](#実行タイミング)
6. [主要メソッド呼び出し順序](#主要メソッド呼び出し順序)

---

## ゲーム型構造

### `Note` 型階層

ゲームは以下のノーツ型階層構造を使用します:

```text
RhythmGame.Note (base クラス)
├── RhythmGame.ShortNote (通常ノーツ)
└── RhythmGame.HoldNote (ホールドノーツ)
```

### `ShortNote` クラス

**用途**: 通常ノーツ（BMS 値 01）

**主要フィールド**:
- `timing` (`float`): ノーツタイミング（秒）
- `nType` (`NoteType`): `SHORT`
- `nColor` (`NoteColor`): `BLUE` または `RED`  
  - **コード基準ルール**: レーン 4, 5 → `RED`、その他 → `BLUE`
- `targetLane` (`int`): レーン番号 (0-9)
- `referObject` (`GameObject`): 参照ゲームオブジェクト
- `luckyScore` (`int`): ラッキースコア
- `nAction` (`NoteAction`): ノーツアクション

**コンストラクタ**:
- `ShortNote(float timing, int targetLane)`: 基本コンストラクタ
- 生成後 `nType`、`nColor` フィールドを設定

### `HoldNote` クラス

**用途**: ホールドノーツ（BMS 値 02-03、04-05）

**主要フィールド**:
- `timing` (`float`): ノーツタイミング（秒）
- `nType` (`NoteType`): `HOLD`
- `nColor` (`NoteColor`): `BLUE`、`RED`、または `OPEN`  
  - **コード基準ルール**:
    - OPEN/CLOSE（レーン 9）→ `OPEN`
    - レーン 4, 5 → `RED`
    - その他 → `BLUE`
- `targetLane` (`int`): レーン番号 (0-9)
- `duration` (`float`): ホールド持続時間（秒） ⭐ **重要**
- `tickTime` (`float[]`): ティック時間配列 ⭐ **重要**
- `tickLength` (`int`): ティック数
- `tickJudge` (`bool[]`): ティック判定配列
- `isFinished` (`bool`): 完了フラグ
- `isHeadJudged` (`bool`): ヘッド判定フラグ
- `elapsedTick` (`int`): 経過ティック数
- `referObject` (`GameObject`): 参照ゲームオブジェクト
- `luckyScore` (`int`): ラッキースコア
- `nAction` (`NoteAction`): ノーツアクション

**コンストラクタオプション**:
1. `HoldNote(float timing, int targetLane)` + フィールド設定
2. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float duration)`
3. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float[] tickTime)`

**重要**: ホールドノーツ生成時は**コンストラクタに `duration` または `tickTime` を渡す**必要があります！

---

## `laneData` 構造

### 型定義

```csharp
laneData: Dictionary<int, List<RhythmGame.Note>>
```

- **キー**: レーン番号 (0-9)
- **値**: 当該レーンのノーツリスト
- **ジェネリック型**: `List<Note>`（base 型）

### 型互換性

**重要**: `List<Note>` に派生型（`ShortNote`、`HoldNote`）を追加できます！

```csharp
// 可能: 派生型を base 型へ自動アップキャスト
List<Note> noteList = ...;
noteList.Add(new ShortNote(...));  // ✅ 可能
noteList.Add(new HoldNote(...));    // ✅ 可能
```

### 実際の型確認

`laneData` で実際のノーツ型を確認するには:

```csharp
var noteList = laneData[0];  // List<Note>
var firstNote = noteList[0];
var actualType = firstNote.GetType();  // 実際の型: ShortNote または HoldNote
```

---

## ノーツ生成過程

### `ShortNote` 生成

**1 段階: コンストラクタ呼び出し**
```csharp
var note = new ShortNote(timing, targetLane);
```

**2 段階: フィールド設定**
```csharp
note.nType = NoteType.SHORT;
note.nColor = NoteColor.BLUE;  // または RED
```

**参考（コード基準カラー規則）:**
- レーン 4, 5 → `RED`
- レーン 9（OPEN/CLOSE）→ `OPEN`（`HoldNote`）
- その他 → `BLUE`

**3 段階: `laneData` に追加**
```csharp
laneData[lane].Add(note);
```

### `HoldNote` 生成

**方法 1: コンストラクタに `duration` を渡す（推奨）**
```csharp
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, duration);
// tickTime はコンストラクタ内部で自動生成される
```

**方法 2: コンストラクタに `tickTime` を渡す**
```csharp
var tickTimeArray = GenerateTickTimeArray(timing, duration);
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, tickTimeArray);
```

**方法 3: 基本コンストラクタ + フィールド設定**
```csharp
var note = new HoldNote(timing, targetLane);
note.nType = NoteType.HOLD;
note.nColor = NoteColor.BLUE;
note.duration = duration;
note.tickTime = GenerateTickTimeArray(timing, duration);
note.tickLength = note.tickTime.Length;
note.tickJudge = new bool[note.tickLength];
note.isFinished = false;
note.isHeadJudged = false;
note.elapsedTick = 0;
```

### `tickTime` 配列生成

**規則**:
- 最初のティック開始: `timing + 0.188秒`
- ティック間隔: `0.094秒`
- 最後のティック: `timing + duration` より前

**例**:
```text
timing = 91.500秒
duration = 1.500秒

最初のティック: 91.688秒 (91.500 + 0.188)
ティック間隔: 0.094秒
ティック群: 91.688, 91.782, 91.876, ..., 92.813
最後のティック: 92.813秒 (91.500 + 1.500 = 93.000 より前)
```

---

## 型抽出過程

### `laneData` から実際の型を抽出

**1 段階: `SXGTData` コンストラクタ呼び出し時点でアクセス**
```csharp
// SXGTData コンストラクタフック
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    var laneData = __instance.laneData;
    // この時点で laneData に元ノーツがある
}
```

**2 段階: 各レーンのノーツ確認**
```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = laneData[lane];
    for (int i = 0; i < noteList.Count; i++)
    {
        var note = noteList[i];
        var actualType = note.GetType();  // 実際の型を抽出
        
        // 型別に保存
        if (actualType.Name.Contains("ShortNote"))
        {
            _shortNoteType = actualType;
        }
        else if (actualType.Name.Contains("HoldNote"))
        {
            _holdNoteType = actualType;
        }
    }
}
```

**3 段階: 型別コンストラクタ探索**
```csharp
// ShortNote コンストラクタ
var shortNoteConstructors = _shortNoteType.GetConstructors();

// HoldNote コンストラクタ
var holdNoteConstructors = _holdNoteType.GetConstructors();
```

### 型別ノーツ生成

**通常ノーツ (`Normal`) → `ShortNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

**ホールドノーツ (`Long`, `Open`) → `HoldNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

---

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
