[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](LANE_EXTRACTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/LANE_EXTRACTION.md)

> このドキュメントは韓国語版の翻訳です。

# レーン別抽出（`laneData`）詳細 - sxtg2 基準

このドキュメントは `SXGTData.laneData` から **レーン（0～9）別にノーツを抽出／分析／削除** するロジックをコードベースで理解できるようまとめたドキュメントです。*（整理前に存在した `NoteDataExtractor` と `SXGTDataHook` を含む履歴参照用）*

---

## 目次
1. [`laneData` とは何か？](#1-lanedata-とは何か)
2. [レーン別アクセス — 共通リフレクションパターン](#2-レーン別アクセス--共通リフレクションパターン)
3. [レーン別「抽出」（読取／分析） — `NoteDataExtractor`](#3-レーン別抽出読取分析--notedataextractor)
4. [レーン別「型抽出」（実際の型／コンストラクタキャッシュ） — `SXGTDataHook`](#4-レーン別型抽出実際の型コンストラクタキャッシュ--sxgtdatahook)
5. [レーン別「削除」（`Clear`/`RemoveAt`） — `SXGTDataHook.ClearAllNotes`](#5-レーン別削除clearremoveat--sxgtdatahookclearallnotes)
6. [なぜレーン範囲は 0～9 なのか？](#6-なぜレーン範囲は-09-なのか)
7. [デバッグチェックリスト](#7-デバッグチェックリスト)
8. [パフォーマンス最適化のヒント](#8-パフォーマンス最適化のヒント)
9. [要約](#9-要約)

---

## 1) `laneData` とは何か？

### 構造説明

`SXGTData` クラス内部にある `laneData` フィールドは、ゲームの全ノーツを**レーン別に分類して格納**するコアデータ構造です。

**型**: `Dictionary<int, List<NoteType>>`
- **キー (`int`)**: レーン番号（0～9、計 10 レーン）
- **値 (`List`)**: 当該レーンに配置された全ノーツオブジェクトのリスト

### 視覚的表現

```text
laneData
├─ [0] -> List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] -> List<Note> { ShortNote(200ms), ... }
├─ [2] -> List<Note> { ... }
├─ ...
└─ [9] -> List<Note> { ... }
```

### 重要ポイント

1. **型の多態性**
   - リストの宣言型は base 型（`Note`）だが
   - 実際のインスタンスは `ShortNote`、`HoldNote` などの**派生型**
   - よって実行時に `note.GetType()` で実際の型を確認する必要がある

2. **レーン番号の意味**
   - 0～9: ゲームの物理的なレーン位置
   - 各レーンは独立したノーツシーケンスを持つ
   - BMS で `#xxx1y` の `y` 値がレーン番号に対応

3. **時間順序保証**
   - 各レーン内のノーツは通常 `timing` 基準で昇順ソート済み
   - 保証されない場合もあるため必要時は明示ソートが必要

---

## 2) レーン別アクセス — 共通リフレクションパターン

### なぜリフレクションが必要か？

ゲームコードが難読化されていたりビルド間で差異があったりして型名・フィールド名を静的に特定できないため、**実行時リフレクション**による動的アクセスが必須です。

### 共通アクセスパターン（段階別分析）

```csharp
// Step 1: laneData フィールド取得
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: 実際の laneData オブジェクト取得 (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: Dictionary の indexer プロパティ探索 (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: 特定レーンのノーツリスト取得
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

### 段階別説明

| 段階 | 目的 | 注意事項 |
|------|------|----------|
| 1 | `laneData` フィールドメタ情報取得 | フィールド名が難読化されている可能性 |
| 2 | インスタンスから実 Dictionary オブジェクト抽出 | `null` チェック必須 |
| 3 | Dictionary の `[]` 演算子アクセス | `Item` プロパティは C# indexer の内部実装 |
| 4 | レーン番号で List 参照 | 当該レーンが無ければ例外発生の可能性 |

### 使用箇所（履歴）

| ファイル | メソッド | 用途 |
|----------|----------|------|
| `Helpers/Finders/NoteDataFinder.cs` | `GetLaneNotes(...)` | 特定レーンのノーツ一覧参照 |
| `NoteDataExtractor.cs` | `ExtractNoteData(...)` | 全レーンを走査してノーツ情報抽出 |
| `SXGTDataHook.cs` | `ClearAllNotes(...)` | 全レーンを走査してノーツ削除 + 型キャッシュ |

### なぜ直接アクセスしないのか？

```csharp
// ❌ 不可能（難読化された型名／コンパイル時に不明）
var laneData = sxgtData.laneData;
var notes = laneData[0];

// ✅ 可能（実行時リフレクション）
var noteList = itemProp.GetValue(laneData, new object[] { 0 });
```

---

## 3) レーン別「抽出」（読取／分析） — `NoteDataExtractor`

**ファイル**: `sxtg2-mod/Processors/NoteDataExtractor.cs` *（整理により削除済み）*

### 目的

元の `laneData` を**変更せず**、全レーンのノーツを走査して必要な情報だけを抽出し分析用データに変換します。

### 抽出対象情報

| フィールド名 | 型 | 意味 |
|--------------|-----|------|
| `timing` | float/double | ノーツタイミング |
| `nType` | int/enum | ノーツタイプ (Short=0, Hold=1 等) |
| `nColor` | int/enum | ノーツカラー／レーン情報 |

### 主な特徴

1. **引数差異**: 第 1 引数は `sxgtData` ではなく **`laneData` 自体**を受け取る。
2. **非破壊的読取**: 元の `laneData` を変更しない。
3. **個別レーン分離**: 1 レーンのエラーが他レーン処理を止めない（`try-catch` で独立処理）。
4. **型不一致処理**: 誤った `noteDataType` が渡されると既定値（0 または null）を返す。
5. **`BindingFlags` 使用**: `Public | NonPublic | Instance` で private フィールドにも対応。

---

## 4) レーン別「型抽出」（実際の型／コンストラクタキャッシュ） — `SXGTDataHook`

**ファイル**: `sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs` *（`GameplayHooks.cs` 等に統合）*

### なぜ型抽出が必要か？

カスタムノーツを注入するには次の情報が必要です:

1. **正確なノーツ型**: `ShortNote`、`HoldNote` などの実クラス
2. **コンストラクタシグネチャ**: 各型ごとの引数構造
3. **フィールド情報**: `timing`、`lane`、`duration` などの正確なフィールド名

難読化／バージョン差異によりコンパイル時には不明なため、**ゲーム内の実ノーツオブジェクトをサンプリング**して実行時に把握します。

### 型抽出戦略

```text
元譜面のノーツ群
  -> 実際のランタイム型を確認 (note.GetType())
  -> コンストラクタ引数分析 (GetConstructors())
  -> 情報を静的フィールドにキャッシュ
  -> 以降のカスタムノーツ生成で再利用
```

### キャッシュされる情報

| 変数名 | 型 | 説明 | 例 |
|--------|-----|------|-----|
| `_actualNoteType` | `Type` | 基本ノーツ型 | `NoteData` または難読化名 |
| `_shortNoteType` | `Type` | Short ノーツ型 | `ShortNote` または難読化名 |
| `_holdNoteType` | `Type` | Hold ノーツ型 | `HoldNote` または難読化名 |
| `_shortNoteConstructor` | `ConstructorInfo` | Short コンストラクタ | `ShortNote(float, int)` |
| `_holdNoteBasicConstructor` | `ConstructorInfo` | Hold 基本コンストラクタ | `HoldNote(float, int)` |
| `_holdNoteDurationConstructor` | `ConstructorInfo` | Hold duration コンストラクタ | `HoldNote(float, int, int, int, float)` |
| `_holdNoteTickTimeConstructor` | `ConstructorInfo` | Hold tickTime コンストラクタ | `HoldNote(float, int, int, int, float[])` |

---

## 5) レーン別「削除」（`Clear`/`RemoveAt`） — `SXGTDataHook.ClearAllNotes`

### 目的

元ノーツを**完全に削除**し、カスタムノーツ注入のためのクリーンな状態を作ります。

### 削除戦略（2 段階安全削除）

1. **第 1 段階 (`Clear()`)**: 一括削除（高速）。読み取り専用や独自実装等で失敗し `Count > 0` のままなら第 2 段階へ。
2. **第 2 段階 (`RemoveAt(0)`)**: `while (currentCount > 0)` で常に先頭要素（インデックス 0）を削除し、`Count` を再確認。範囲外アクセスや無限ループを防止します。

---

## 6) なぜレーン範囲は 0～9 なのか？

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // レーン別処理
}
```

**使用箇所**:
- `NoteDataExtractor.cs` (`ExtractNoteData`、過去)
- `SXGTDataHook.cs` (`ClearAllNotes`、過去)
- [`CustomChartInjector.cs`](../../sxtg2-mod/Processors/CustomChartInjector.cs) — ノーツ注入

10 レーンを超える場合は `Dictionary.Keys` から動的に最大レーン番号を取得可能です。

### BMS とレーンマッピング

| BMS チャンネル | 意味 | `laneData` レーン |
|----------------|------|-------------------|
| `#xxx11` | Player 1, Lane 1 | 0 |
| `#xxx12` | Player 1, Lane 2 | 1 |
| `#xxx13` | Player 1, Lane 3 | 2 |
| `#xxx14` | Player 1, Lane 4 | 3 |
| `#xxx15` | Player 1, Lane 5 | 4 |
| `#xxx16` | Player 1, Lane 6 | 5 |
| `#xxx17` | Player 1, Lane 7 | 6 |
| `#xxx18` | Player 1, Lane 8 | 7 |
| `#xxx19` | Player 1, Lane 9 | 8 |
| `#xxx1A` | Player 1, Lane A (10 番目) | 9 |

---

## 7) デバッグチェックリスト

- **レーンアクセス**: `laneData` フィールド取得、非 null、`Item` プロパティ確認
- **型抽出**: `_actualNoteType`、`_shortNoteType`、`_holdNoteType`、コンストラクタキャッシュ確認
- **ノーツ削除**: 全レーン 0 件化、`RemoveAt` フォールバック発火有無確認
- **よくあるエラー**: `NullReferenceException at laneData`（フィールド名確認）、`TargetInvocationException`（コンストラクタ引数不一致）、`ArgumentOutOfRangeException`（`ContainsKey` チェック）、`InvalidCastException`（実型確認）

---

## 8) パフォーマンス最適化のヒント

- ループ外で `FieldInfo` をキャッシュし冗長なリフレクションを削減
- `Count == 0` の空レーンをスキップ
- 並列化は読取専用処理のみ（`laneData` の変更は並列化禁止）
- `object[] indexArgs = new object[1];` 配列を再利用して GC 負荷を削減

---

## 9) 要約

| 作業 | 担当クラス | コアメソッド | `laneData` 変更 | 主目的 |
|------|------------|--------------|-----------------|--------|
| **型情報収集** | `SXGTDataHook` | `ClearAllNotes` | ❌（読取前） | ランタイム型キャッシュ |
| **ノーツ削除** | `SXGTDataHook` | `ClearAllNotes` | ✅（変更） | 元ノーツ削除 |
| **ノーツ分析／抽出** | `NoteDataExtractor` | `ExtractNoteData` | ❌（読取のみ） | 統計／分析 |
| **カスタムノーツ注入** | `CustomChartInjector` | `InjectNotes` | ✅（追加） | BMS ノーツ追加 |

1. **リフレクションパターン**: 難読化対応のため全レーンアクセスにリフレクション + indexer を使用。
2. **型抽出**: 実行時に実オブジェクトから型・コンストラクタを取得。
3. **安全削除**: `Clear` → `RemoveAt(0)` フォールバックの 2 段階削除。
4. **固定レーン範囲**: 0～9（BMS チャンネル `#xxx11`～`#xxx1A` に対応）。
5. **エラー分離**: レーン別 `try-catch` により独立処理。
