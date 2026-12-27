[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/GAME_LOGIC.md) · [日本語](GAME_LOGIC.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/GAME_LOGIC.md)

> このドキュメントは韓国語版の翻訳です。

# ゲームロジック分析

このドキュメントは **Sixtar Gate: STARTRAIL** ゲームの実際のロジックを分析したものです。実際のゲーム型構造、ノーツ生成過程、型抽出方法、実行タイミングなどを詳しく説明します。

## 目次

1. [ゲーム型構造](#ゲーム型構造)
2. [`laneData` 構造](#lanedata-構造)
3. [ノーツ生成過程](#ノーツ生成過程)
4. [型抽出過程](#型抽出過程)
5. [実行タイミング](GAME_LOGIC_PART2.md#実行タイミング)
6. [主要メソッド呼び出し順序](GAME_LOGIC_PART2.md#主要メソッド呼び出し順序)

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

---

## 続き (Part 2)

- [GAME_LOGIC_PART2.md](GAME_LOGIC_PART2.md)
