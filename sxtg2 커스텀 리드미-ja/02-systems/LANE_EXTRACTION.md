[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](LANE_EXTRACTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/LANE_EXTRACTION.md)

> このドキュメントは韓国語版の翻訳です。

# レーン別抽出(laneData)詳細 - sxtg2 基準

このドキュメントは `SXGTData.laneData` から**レーン(0〜9)別にノーツを抽出/分析/削除**するロジックを「コードのまま」理解できるように整理したドキュメントです。

---

## 目次
1. [laneDataとは何か？](#1-lanedataとは何か)
2. [レーン別アクセス - 共通リフレクションパターン](#2-レーン別アクセス---共通リフレクションパターン)
3. [レーン別「抽出」(読取/分析) - NoteDataExtractor](#3-レーン別抽出読取分析---notedataextractor)
4. [レーン別「型抽出」(コンストラクタキャッシュ) - SXGTDataHook](LANE_EXTRACTION_PART2.md#4-レーン別型抽出実際の型コンストラクタキャッシュ---sxgtdatahook)
5. [レーン別「削除」(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes](LANE_EXTRACTION_PART2.md#5-レーン別削除clearremoveat---sxgtdatahookclearallnotes)
6. [なぜレーン範囲は0〜9なのか？](LANE_EXTRACTION_PART2.md#6-なぜレーン範囲は09なのか)
7. [デバッグチェックリスト](LANE_EXTRACTION_PART3.md#7-デバッグチェックリスト)
8. [パフォーマンス最適化のヒント](LANE_EXTRACTION_PART3.md#8-パフォーマンス最適化のヒント)
9. [要約](LANE_EXTRACTION_PART3.md#9-要約)

---

## 1) laneDataとは何か？

### 構造説明

`SXGTData` クラス内部にある `laneData` フィールドは、ゲームの全ノーツを**レーン別に分類して格納**するコアデータ構造です。

**型**: `Dictionary<int, List<NoteType>>`
- **キー(int)**: レーン番号 (0〜9、計10レーン)
- **値(List)**: 当該レーンに配置された全ノーツオブジェクトのリスト

### 視覚的表現

```
laneData
├─ [0] → List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] → List<Note> { ShortNote(200ms), ... }
├─ [2] → List<Note> { ... }
├─ ...
└─ [9] → List<Note> { ... }
```

### 重要ポイント

1. **型の多態性**
   - リストの宣言型は base 型(`Note`)ですが
   - 実際のインスタンスは `ShortNote`、`HoldNote` などの**派生型**
   - したがって実行時に `note.GetType()` で実際の型を確認する必要があります

2. **レーン番号の意味**
   - 0〜9: ゲームの物理的なレーン位置
   - 各レーンは独立したノーツシーケンスを持ちます
   - BMSでは `#xxx1y` の `y` 値がレーン番号に対応します

3. **時間順序保証**
   - 各レーン内のノーツは一般的に `timing` 基準で昇順ソートされています
   - ただし保証されない場合もあるため、必要時には明示的なソートが必要です

---

## 2) レーン別アクセス - 共通リフレクションパターン

### なぜリフレクションが必要か？

ゲームコードは難読化されているため型名/フィールド名が正確に分からず、**実行時リフレクション**による動的アクセスが必須です。

### 共通アクセスパターン(段階別分析)

```csharp
// Step 1: laneData フィールド取得
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: 実際の laneData オブジェクトを取得 (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: Dictionary の indexer プロパティを探す (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: 特定レーンのノーツリストを取得
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

### 段階別説明

| 段階 | 目的 | 注意事項 |
|------|------|----------|
| 1 | `laneData` フィールドメタ情報取得 | フィールド名が難読化されている可能性 |
| 2 | インスタンスから実際の Dictionary オブジェクト抽出 | `null` チェック必須 |
| 3 | Dictionary の `[]` 演算子アクセス | `Item` プロパティは C# indexer の内部実装 |
| 4 | レーン番号で List 参照 | 当該レーンが無ければ例外発生の可能性 |

### 使用箇所

このパターンはプロジェクト全体で繰り返し使用されています:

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

## 3) レーン別「抽出」(読取/分析) - NoteDataExtractor

**ファイル**: `sxtg2-mod/Processors/NoteDataExtractor.cs`

### 目的

元の `laneData` を**変更せず**、全レーンのノーツを走査して必要な情報だけを抽出し、分析用データに変換します。

### 抽出対象情報

各ノーツから次のフィールドを抽出します:

| フィールド名 | 型 | 意味 |
|--------------|-----|------|
| `timing` | float/double | ノーツタイミング（ミリ秒） |
| `nType` | int/enum | ノーツタイプ (Short=0, Hold=1 等) |
| `nColor` | int/enum | ノーツカラー／レーン情報 |

### 動作フロー(実コード基準)

```csharp
// 実ファイル: sxtg2-mod/Processors/NoteDataExtractor.cs
public static List<NoteInfo> ExtractNoteData(object laneData, Type noteDataType)
{
    var notes = new List<NoteInfo>();
    
    try
    {
        if (laneData == null || noteDataType == null)
            return notes;

        // 1. laneData から Item プロパティ取得
        var laneDataType = laneData.GetType();
        var itemProp = laneDataType.GetProperty("Item");

        // 2. 各レーンからノーツ抽出 (0~9)
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 3. レーンのノーツリスト取得
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList != null)
                {
                    // 4. Count プロパティでノーツ個数確認
                    var countProperty = noteList.GetType().GetProperty("Count");
                    if (countProperty != null)
                    {
                        var count = (int)countProperty.GetValue(noteList);
                        
                        // 5. Item[index] で各ノーツにアクセス
                        for (int i = 0; i < count; i++)
                        {
                            var itemProperty = noteList.GetType().GetProperty("Item");
                            if (itemProperty != null)
                            {
                                // 6. 個別ノーツオブジェクト取得
                                var note = itemProperty.GetValue(noteList, new object[] { i });
                                if (note != null)
                                {
                                    // 7. ノーツフィールド値抽出 (ExtractNoteInfo 呼び出し)
                                    var noteInfo = ExtractNoteInfo(note, noteDataType, lane);
                                    if (noteInfo != null)
                                    {
                                        notes.Add(noteInfo);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // 個別レーンの抽出失敗は無視
            }
        }
    }
    catch (Exception ex)
    {
        MelonLogger.Warning($"[NoteDataExtractor] ノーツデータ抽出失敗: {ex.Message}");
    }

    return notes;
}

// 個別ノーツ情報抽出 (別メソッド)
private static NoteInfo ExtractNoteInfo(object note, Type noteDataType, int lane)
{
    try
    {
        // BindingFlags で public/private フィールドをすべて検索
        var timingField = noteDataType.GetField("timing", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nTypeField = noteDataType.GetField("nType", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nColorField = noteDataType.GetField("nColor", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        var timing = timingField != null ? (float)timingField.GetValue(note) : 0f;
        var nType = nTypeField != null ? nTypeField.GetValue(note) : null;
        var nColor = nColorField != null ? nColorField.GetValue(note) : null;

        return new NoteInfo
        {
            Timing = timing,
            Lane = lane,
            NoteType = nType,  // 実コードは NoteType を使用
            NoteColor = nColor // 実コードは NoteColor を使用
        };
    }
    catch
    {
        return null;
    }
}
```

### 主な特徴(実実装基準)

1. **パラメータの差異**
   - ドキュメント初稿: `ExtractNoteData(object sxgtData, Type noteDataType)`
   - **実コード**: `ExtractNoteData(object laneData, Type noteDataType)`
   - ⚠️ 第1引数が `sxgtData` ではなく **`laneData` 自体**を受け取ります！

2. **非破壊的読取**
   - 元の `laneData` を変更しません
   - ゲームロジックに影響せず分析可能です

3. **個別レーン分離**
   - 1つのレーンのエラーが他レーンの処理を妨げません
   - `try-catch` で各レーンを独立処理（例外メッセージなしで静かにスキップ）

4. **型不一致処理**
   - `noteDataType` パラメータでフィールド参照型を指定
   - 誤った型が渡されるとフィールドが見つからず既定値(0 または null)を返します

5. **BindingFlags 使用**
   - `Public | NonPublic | Instance` で private フィールドにもアクセス可能
   - 難読化されたフィールドにも対応

### 失敗ケースと解決

| 症状 | 原因 | 解決方法 |
|------|------|----------|
| すべての `timing` が 0 | `noteDataType` 不一致 | 実際のノーツ型に置き換え (`note.GetType()`) |
| 特定レーンのみ抽出失敗 | 当該レーンが空または null | 正常動作（空レーンはスキップ） |
| Count はあるが Item アクセス失敗 | コレクション型が List ではない | 別アクセス方式が必要 (GetEnumerator 等) |

### 活用例(実際の呼び出し方式)

```csharp
// ⚠️ 注意: laneData オブジェクトを直接渡す必要がある
// sxgtData から laneData を先に抽出
var laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var laneData = laneDataField.GetValue(sxgtDataInstance);

// NoteDataExtractor 呼び出し
var extractedNotes = NoteDataExtractor.ExtractNoteData(laneData, actualNoteType);

// レーン別ノーツ個数確認
var laneNoteCounts = extractedNotes.GroupBy(n => n.Lane)
                                   .ToDictionary(g => g.Key, g => g.Count());

// タイミング分布確認
if (extractedNotes.Count > 0)
{
    var timingRange = new {
        Min = extractedNotes.Min(n => n.Timing),
        Max = extractedNotes.Max(n => n.Timing)
    };
    
    // タイプ別分布 (NoteType は object 型なので ToString() 比較)
    MelonLogger.Msg($"総抽出ノーツ: {extractedNotes.Count}個");
    MelonLogger.Msg($"タイミング範囲: {timingRange.Min}ms ~ {timingRange.Max}ms");
}
```

---

---

## 続き (Part 2)

- [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)
- [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)
