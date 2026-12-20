[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](LANE_EXTRACTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/LANE_EXTRACTION.md)

> このドキュメントは韓国語版の翻訳です。

# レーン別抽出(laneData)詳細 - sxtg2 基準

このドキュメントは `SXGTData.laneData` から**レーン(0〜9)別にノーツを抽出/分析/削除**するロジックを「コードのまま」理解できるように整理したドキュメントです。

---

## 目次
1. [laneDataとは何か？](#1-lanedataとは何か)
2. [レーン別アクセス - 共通リフレクションパターン](#2-レーン別アクセス---共通リフレクションパターン)
3. [レーン別「抽出」(読取/分析) - NoteDataExtractor](#3-レーン別抽出読取分析---notedataextractor)
4. [レーン別「型抽出」(コンストラクタキャッシュ) - SXGTDataHook](#4-レーン別型抽出実際の型コンストラクタキャッシュ---sxgtdatahook)
5. [レーン別「削除」(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes](#5-レーン別削除clearremoveat---sxgtdatahookclearallnotes)
6. [なぜレーン範囲は0〜9なのか？](#6-なぜレーン範囲は09なのか)
7. [デバッグチェックリスト](#7-デバッグチェックリスト)
8. [パフォーマンス最適化のヒント](#8-パフォーマンス最適化のヒント)
9. [要約](#9-要約)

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

**ファイル**: [`sxtg2-mod/Processors/NoteDataExtractor.cs`](../../sxtg2-mod/Processors/NoteDataExtractor.cs)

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

## 4) レーン別「型抽出」(実際の型/コンストラクタキャッシュ) - SXGTDataHook

**ファイル**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### なぜ型抽出が必要か？

カスタムノーツを注入するには次の情報が必要です:

1. **正確なノーツ型**: `ShortNote`、`HoldNote` などの実クラス
2. **コンストラクタシグネチャ**: 各型ごとのコンストラクタ引数構造
3. **フィールド情報**: `timing`、`lane`、`duration` などの正確なフィールド名

難読化/バージョン差異のため、この情報はコンパイル時には分からないので、**実際のゲーム内ノーツオブジェクトをサンプリング**して実行時に把握します。

### 型抽出戦略

```
元譜面のノーツ群
  → 実際のランタイム型確認 (note.GetType())
  → コンストラクタ引数分析 (GetConstructors())
  → 情報を静的フィールドにキャッシュ
  → 以降のカスタムノーツ生成で再利用
```

### 動作フロー(実コード基準)

```csharp
// 実ファイル: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs の ClearAllNotes メソッド
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    try
    {
        MelonLogger.Msg("[SXGTDataHook] 元ノーツ削除開始");

        // 1. laneData フィールド取得
        var laneDataField = sxgtDataType.GetField("laneData", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        if (laneDataField == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData フィールドが見つかりません。");
            return;
        }

        var laneData = laneDataField.GetValue(sxgtDataInstance);
        if (laneData == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData が null です。");
            return;
        }

        // 2. Dictionary の Item プロパティ取得
        var itemProp = laneData.GetType().GetProperty("Item");
        if (itemProp == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData Item プロパティが見つかりません。");
            return;
        }

        var stats = new NoteRemovalStats();

        // 3. レーン 0~9 走査
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 4. 特定レーンのノーツリスト取得
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList == null) continue;

                // 5. 型情報抽出 (削除前に実行！)
                ExtractNoteTypesFromLane(noteList, lane, stats);

                // 6. ノーツ削除
                RemoveNotesFromLane(noteList, lane, stats);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SXGTDataHook] レーン {lane} 処理失敗: {ex.Message}");
            }
        }

        // 7. 結果ログ出力
        MelonLogger.Msg($"[SXGTDataHook] ノーツ削除完了: {stats.TotalRemoved}個削除, " +
                       $"{stats.ClearedLanes}個レーンクリア, " +
                       $"発見されたノーツ型: {string.Join(", ", stats.FoundNoteTypes)}");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"[SXGTDataHook] ノーツ削除エラー: {ex.Message}");
    }
}
```

### 型抽出プロセス(実実装)

```csharp
// ExtractNoteTypesFromLane メソッド
private static void ExtractNoteTypesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    var itemProperty = noteList.GetType().GetProperty("Item");
    if (itemProperty == null) return;

    MelonLogger.Msg("[SXGTDataHook] laneData からノーツ型抽出開始");

    for (int i = 0; i < beforeCount; i++)
    {
        // 最適化: 必要な型をすべて見つけたら中断
        if (_shortNoteType != null && _holdNoteType != null)
        {
            break;
        }

        try
        {
            var note = itemProperty.GetValue(noteList, new object[] { i });
            if (note != null)
            {
                // 実際のノーツ型確認
                var actualNoteType = note.GetType();
                stats.FoundNoteTypes.Add(actualNoteType.FullName);
                
                // ノーツ型別に保存およびコンストラクタ探索
                StoreNoteTypeAndFindConstructors(actualNoteType);
                
                // ホールドノーツか確認
                if (IsHoldNote(note, actualNoteType))
                {
                    stats.HoldNoteCount++;
                }
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] レーン {lane} ノーツ {i} 処理失敗: {ex.Message}");
        }
    }
}

// StoreNoteTypeAndFindConstructors メソッド
private static void StoreNoteTypeAndFindConstructors(Type actualNoteType)
{
    var typeName = actualNoteType.Name;
    
    // ShortNote 型判別 (名前ベース)
    if (typeName.Contains("ShortNote") || typeName.Contains("Short"))
    {
        if (_shortNoteType == null)
        {
            _shortNoteType = actualNoteType;
            _actualNoteType = actualNoteType; // 基本型としても設定
            
            // ShortNote コンストラクタ探索 (timing, lane)
            _shortNoteConstructor = FindShortNoteConstructor(actualNoteType);
        }
    }
    // HoldNote 型判別
    else if (typeName.Contains("HoldNote") || typeName.Contains("Hold"))
    {
        if (_holdNoteType == null)
        {
            _holdNoteType = actualNoteType;
            
            // HoldNote コンストラクタ群を探索
            FindHoldNoteConstructors(actualNoteType);
        }
    }
    // その他のノーツ型
    else
    {
        // 最初に見つかったノーツ型を保存 (基本型として使用)
        if (_actualNoteType == null)
        {
            _actualNoteType = actualNoteType;
        }
    }
}
```

### キャッシュされる情報

| 変数名 | 型 | 説明 | 例 |
|--------|-----|------|-----|
| `_actualNoteType` | Type | 基本ノーツ型 | `NoteData` または難読化名 |
| `_shortNoteType` | Type | Short ノーツ型 | `ShortNote` または難読化名 |
| `_holdNoteType` | Type | Hold ノーツ型 | `HoldNote` または難読化名 |
| `_shortNoteConstructor` | ConstructorInfo | Short コンストラクタ | `ShortNote(float, int)` |
| `_holdNoteBasicConstructor` | ConstructorInfo | Hold 基本コンストラクタ | `HoldNote(float, int)` |
| `_holdNoteDurationConstructor` | ConstructorInfo | Hold duration コンストラクタ | `HoldNote(float, int, int, int, float)` |
| `_holdNoteTickTimeConstructor` | ConstructorInfo | Hold tickTime コンストラクタ | `HoldNote(float, int, int, int, float[])` |

### コンストラクタ判別ロジック

```csharp
private static void CacheHoldNoteConstructors(Type holdType)
{
    var constructors = holdType.GetConstructors();
    
    foreach (var ctor in constructors)
    {
        var parameters = ctor.GetParameters();
        
        // パラメータ数と型で区別
        if (parameters.Length == 5)
        {
            var lastParamType = parameters[4].ParameterType;
            
            if (lastParamType == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, duration)
                _holdNoteDurationConstructor = ctor;
            }
            else if (lastParamType.IsArray && 
                     lastParamType.GetElementType() == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, tickTime[])
                _holdNoteTickTimeConstructor = ctor;
            }
        }
        else if (parameters.Length == 2)
        {
            // HoldNote(timing, lane) - 基本コンストラクタ
            _holdNoteBasicConstructor = ctor;
        }
    }
}
```

### 型抽出の重要性

1. **バージョン互換性**
   - ゲームアップデートで型名が変わっても自動対応
   - ハードコードされた型名なしで動的に把握

2. **難読化対応**
   - 難読化されたクラス名も実行時に正確に取得
   - `a`, `b`, `c` のような名前でも構造で判別可能

3. **正しいインスタンス生成**
   - キャッシュされたコンストラクタで正確な型のノーツを生成
   - ゲームコードが期待する正確なオブジェクト型を保証

### 型抽出失敗シナリオ

| 状況 | 結果 | 解決方法 |
|------|------|----------|
| すべてのレーンが空 | 型キャッシュ失敗 | ゲームを再起動してノーツがある曲を選択 |
| 特定型(Hold)のみ無い | 当該型のコンストラクタ未キャッシュ | Hold ノーツ注入不可、Short のみ可能 |
| コンストラクタシグネチャ変更 | パラメータ不一致で生成失敗 | コンストラクタ判別ロジックの更新が必要 |

### 活用例(CustomChartInjector にて)

```csharp
// キャッシュされた型情報で Short ノーツ生成
if (_shortNoteConstructor != null)
{
    object shortNote = _shortNoteConstructor.Invoke(new object[] { 
        1000f,  // timing
        5       // lane
    });
    
    // laneData[5] に追加
    AddNoteToLane(sxgtData, 5, shortNote);
}

// キャッシュされた型情報で Hold ノーツ生成
if (_holdNoteDurationConstructor != null)
{
    object holdNote = _holdNoteDurationConstructor.Invoke(new object[] {
        2000f,  // timing
        1,      // nType (Hold)
        0,      // nColor
        3,      // lane
        500f    // duration
    });
    
    AddNoteToLane(sxgtData, 3, holdNote);
}
```

---

## 5) レーン別「削除」(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes

**ファイル**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### 目的

元ノーツを**完全に削除**し、カスタムノーツ注入のためのクリーンな状態を作ります。

### 削除戦略(実実装 - 2段階安全削除)

```csharp
// 実ファイル: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs の RemoveNotesFromLane メソッド
private static void RemoveNotesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    // 第1段階: Clear メソッドで削除を試行
    var clearMethod = noteList.GetType().GetMethod("Clear");
    if (clearMethod != null)
    {
        clearMethod.Invoke(noteList, null);
        
        // 削除後確認
        int afterCount = (int)countProp.GetValue(noteList);

        if (afterCount == 0)
        {
            // Clear 成功
            stats.TotalRemoved += beforeCount;
            stats.ClearedLanes++;
        }
        else
        {
            // Clear 失敗 - RemoveAt に切り替え
            MelonLogger.Warning($"[SXGTDataHook] レーン {lane}: Clear 失敗 " +
                              $"({beforeCount} -> {afterCount}), RemoveAt で強制削除を試行");
            ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
        }
    }
    else
    {
        // Clear メソッドがない場合は直接 RemoveAt を使用
        ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
    }
}

// 第2段階: RemoveAt を使用した強制削除
private static void ForceRemoveNotesWithRemoveAt(object noteList, 
    PropertyInfo countProp, int beforeCount, NoteRemovalStats stats)
{
    var removeAtMethod = noteList.GetType().GetMethod("RemoveAt");
    if (removeAtMethod != null && countProp != null)
    {
        int currentCount = beforeCount;
        
        // ⚠️ 重要: インデックス 0 を繰り返し削除（後ろからではない！）
        while (currentCount > 0)
        {
            removeAtMethod.Invoke(noteList, new object[] { 0 });
            currentCount = (int)countProp.GetValue(noteList);
        }
        
        stats.TotalRemoved += beforeCount;
        stats.ClearedLanes++;
    }
}
```

### 実実装の違い

ドキュメント初稿と実コードの主な違い:

| 項目 | ドキュメント初稿 | 実コード |
|------|------------------|----------|
| 削除方向 | 後ろから (i = count-1; i >= 0) | **前から繰り返し (RemoveAt(0))** |
| 削除ロジック | for ループ | **while ループ + Count 再確認** |
| 統計収集 | なし | **NoteRemovalStats オブジェクト使用** |
| ログ出力 | 簡易 | **詳細な段階別ログ** |

### なぜ RemoveAt(0) を繰り返すのか？

```csharp
// ✅ 実コード方式 - RemoveAt(0) 繰り返し
while (currentCount > 0)
{
    removeAtMethod.Invoke(noteList, new object[] { 0 });  // 常に先頭を削除
    currentCount = (int)countProp.GetValue(noteList);     // 残り個数を確認
}

// なぜこの方式がより安全なのか？
// - 常に先頭要素を削除するためインデックス範囲超過が不可能
// - 毎回 Count を確認して実際の削除可否を検証
// - 無限ループ防止 (Count が変わらなければ自動終了)
```

### なぜ2段階削除が必要か？

| 段階 | 方法 | 目的 | 失敗可能性 |
|------|------|------|------------|
| 1 | `Clear()` | 一度に全要素を削除（高速） | コレクションが読み取り専用または独自実装の場合 |
| 2 | `RemoveAt()` | 個別要素を逆順に削除（安全） | `RemoveAt` 自体がない、または例外発生時 |

### 削除順序が重要な理由(更新)

```csharp
// ❌ 後ろから削除（ドキュメント初稿で提示していた方法）
for (int i = count - 1; i >= 0; i--)
{
    list.RemoveAt(i);  // 安全だが複雑
}

// ✅ 実実装 - 前から繰り返し削除（よりシンプルで安全）
while (count > 0)
{
    list.RemoveAt(0);  // 常に先頭を削除
    count = list.Count; // 実際の個数を再確認
}

// 実実装が優れている理由:
// 1. インデックス計算不要（常に 0）
// 2. 毎回 Count 検証で削除失敗を検知
// 3. リフレクション環境でより安定
```

### NoteRemovalStats クラス(実コード)

```csharp
// ノーツ削除統計を追跡するクラス
private class NoteRemovalStats
{
    public HashSet<string> FoundNoteTypes { get; set; } = new HashSet<string>();
    public int TotalRemoved { get; set; } = 0;
    public int ClearedLanes { get; set; } = 0;
    public int HoldNoteCount { get; set; } = 0;
}
```

### 全レーン削除フロー(実コード反映)

```csharp
// ProcessNoteRemovalAndInjection から呼び出し
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    MelonLogger.Msg("[SXGTDataHook] 元ノーツ削除開始");

    // laneData フィールド取得
    var laneDataField = sxgtDataType.GetField("laneData", 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    var laneData = laneDataField.GetValue(sxgtDataInstance);
    var itemProp = laneData.GetType().GetProperty("Item");

    var stats = new NoteRemovalStats();

    // レーン 0~9 走査
    for (int lane = 0; lane <= 9; lane++)
    {
        try
        {
            var noteList = itemProp.GetValue(laneData, new object[] { lane });
            if (noteList == null) continue;

            // 1. 型抽出 (削除前！)
            ExtractNoteTypesFromLane(noteList, lane, stats);

            // 2. ノーツ削除
            RemoveNotesFromLane(noteList, lane, stats);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] レーン {lane} 処理失敗: {ex.Message}");
        }
    }

    // 3. 結果ログ出力
    MelonLogger.Msg($"[SXGTDataHook] ノーツ削除完了:");
    MelonLogger.Msg($"  - 総削除: {stats.TotalRemoved}個");
    MelonLogger.Msg($"  - クリアしたレーン: {stats.ClearedLanes}個");
    MelonLogger.Msg($"  - 発見された型: {string.Join(", ", stats.FoundNoteTypes)}");
    MelonLogger.Msg($"  - Hold ノーツ: {stats.HoldNoteCount}個");
}
```

### 削除失敗ケースと解決

| 症状 | 原因 | 解決方法 |
|------|------|----------|
| Clear 後もノーツが残る | 読み取り専用コレクション | RemoveAt フォールバック自動実行 |
| RemoveAt も失敗 | コレクションが変更不可能 | ゲームバージョン確認、laneData アクセス方式の変更が必要 |
| 一部レーンのみ削除不可 | 特定レーンのコレクション型が異なる | レーン別ログ確認後、該当レーン処理ロジックを追加 |
| 削除中に例外発生 | ゲーム状態変更中に削除試行 | 適切な Hook タイミングに変更（ロード完了後） |

### 削除検証方法

```csharp
// 削除後のレーン状態確認
private static void VerifyAllLanesCleared(object sxgtData)
{
    bool allCleared = true;
    
    for (int lane = 0; lane <= 9; lane++)
    {
        object noteList = GetNoteListForLane(sxgtData, lane);
        int count = GetCount(noteList);
        
        if (count > 0)
        {
            Logger.Warning($"レーン {lane} に {count}個 のノーツが残存");
            allCleared = false;
        }
    }
    
    if (allCleared)
    {
        Logger.Info("✓ すべてのレーンが正常にクリアされました");
    }
}
```

---

## 6) なぜレーン範囲は0〜9なのか？

### 固定されたレーン範囲

現在のコードではレーン番号は**ハードコードされた定数**です:

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // レーン別処理
}
```

**使用箇所**:
- [`NoteDataExtractor.cs`](../../sxtg2-mod/Processors/NoteDataExtractor.cs) - `ExtractNoteData`
- [`SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs) - `ClearAllNotes`
- [`CustomChartInjector.cs`](../../sxtg2-mod/Processors/CustomChartInjector.cs) - ノーツ注入

### レーン範囲選択の根拠

| 理由 | 説明 |
|------|------|
| **ゲーム仕様** | ほとんどのリズムゲームは5〜10レーンを使用 |
| **BMS 標準** | BMSは最大36チャンネルだが実際のノーツは10レーン内 |
| **安全範囲** | 0〜9に固定すればほとんどの曲をカバー可能 |
| **パフォーマンス** | 10レーンのみ走査するためオーバーヘッド最小 |

### レーン数拡張が必要な場合

ゲームが10レーン以上を使用する場合:

```csharp
// 動的レーン範囲の取得
private static int GetMaxLaneCount(object sxgtData)
{
    var laneData = GetLaneDataDictionary(sxgtData);
    
    // Dictionary の Keys プロパティで実際のレーン番号を確認
    var keysProperty = laneData.GetType().GetProperty("Keys");
    var keys = keysProperty.GetValue(laneData);
    
    // 最大キー値を探索
    int maxLane = 0;
    foreach (object key in (IEnumerable)keys)
    {
        int lane = (int)key;
        if (lane > maxLane) maxLane = lane;
    }
    
    return maxLane;
}

// 使用
int maxLane = GetMaxLaneCount(sxgtData);
for (int lane = 0; lane <= maxLane; lane++)
{
    // ...
}
```

### BMSとレーンマッピング

| BMS チャンネル | 意味 | laneData レーン |
|----------------|------|-----------------|
| `#xxx11` | Player 1, Lane 1 | 0 |
| `#xxx12` | Player 1, Lane 2 | 1 |
| `#xxx13` | Player 1, Lane 3 | 2 |
| `#xxx14` | Player 1, Lane 4 | 3 |
| `#xxx15` | Player 1, Lane 5 | 4 |
| `#xxx16` | Player 1, Lane 6 | 5 |
| `#xxx17` | Player 1, Lane 7 | 6 |
| `#xxx18` | Player 1, Lane 8 | 7 |
| `#xxx19` | Player 1, Lane 9 | 8 |
| `#xxx1A` | Player 1, Lane A (10番目) | 9 |

---

## 7) デバッグチェックリスト

レーン別の抽出/削除が正しく動作しているか確認するための段階別チェック項目です。

### 7.1) レーンアクセス確認

**確認項目**:
- [ ] `laneData` フィールドを見つけたか？
- [ ] `laneData` が null ではないか？
- [ ] Dictionary の `Item` プロパティを取得したか？

**確認方法**:
```csharp
Logger.Debug($"laneData 型: {laneData?.GetType().FullName ?? "null"}");
Logger.Debug($"laneData Keys 個数: {GetDictionaryKeyCount(laneData)}");
```

**予想ログ**:
```
[DEBUG] laneData 型: System.Collections.Generic.Dictionary`2[System.Int32,System.Collections.Generic.List`1[NoteData]]
[DEBUG] laneData Keys 個数: 10
```

### 7.2) 型抽出確認

**確認項目**:
- [ ] `_actualNoteType` がキャッシュされたか？
- [ ] `_shortNoteType` / `_holdNoteType` がキャッシュされたか？
- [ ] コンストラクタがすべてキャッシュされたか？

**確認方法**:
```csharp
Logger.Info($"[型キャッシュ状態]");
Logger.Info($"  actualNoteType: {_actualNoteType?.FullName ?? "なし"}");
Logger.Info($"  shortNoteType: {_shortNoteType?.FullName ?? "なし"}");
Logger.Info($"  holdNoteType: {_holdNoteType?.FullName ?? "なし"}");
Logger.Info($"  shortConstructor: {_shortNoteConstructor != null}");
Logger.Info($"  holdDurationConstructor: {_holdNoteDurationConstructor != null}");
```

**予想ログ**:
```
[INFO] [型キャッシュ状態]
[INFO]   actualNoteType: Game.NoteData
[INFO]   shortNoteType: Game.ShortNote
[INFO]   holdNoteType: Game.HoldNote
[INFO]   shortConstructor: True
[INFO]   holdDurationConstructor: True
```

### 7.3) ノーツ削除確認

**確認項目**:
- [ ] すべてのレーンのノーツ数が 0 になったか？
- [ ] 「レーン別ノーツ個数」ログが出力されているか？
- [ ] RemoveAt フォールバックが実行されたか？

**確認方法**:
```csharp
// 削除前
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[削除前] レーン {lane}: {count}個");
}

// 削除実行
ClearAllNotes(sxgtData);

// 削除後
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[削除後] レーン {lane}: {count}個");
}
```

**予想ログ**:
```
[INFO] [削除前] レーン 0: 45個
[INFO] [削除前] レーン 1: 38個
...
[INFO] [SXGTDataHook] 元ノーツ削除開始
[INFO] [削除後] レーン 0: 0個
[INFO] [削除後] レーン 1: 0個
...
```

### 7.4) NoteDataExtractor 動作確認

**確認項目**:
- [ ] 抽出されたノーツ個数が原本と一致するか？
- [ ] `timing` 値が 0 以外の実測値か？
- [ ] `nType` / `nColor` が有効な値か？

**確認方法**:
```csharp
var notes = NoteDataExtractor.ExtractNoteData(sxgtData, _actualNoteType);

Logger.Info($"総抽出ノーツ: {notes.Count}個");
Logger.Info($"平均 timing: {notes.Average(n => n.Timing)}ms");
Logger.Info($"Short ノーツ: {notes.Count(n => n.Type == 0)}個");
Logger.Info($"Hold ノーツ: {notes.Count(n => n.Type == 1)}個");
```

**予想ログ**:
```
[INFO] 総抽出ノーツ: 384個
[INFO] 平均 timing: 125430.5ms
[INFO] Short ノーツ: 312個
[INFO] Hold ノーツ: 72個
```

### 7.5) 問題診断フローチャート

```
ノーツが正しく抽出されない
  ↓
timing がすべて 0 か？
  ├─ Yes → noteDataType 不一致
  │         → note.GetType() で実際の型を確認
  └─ No  → ノーツ個数が 0 か？
            ├─ Yes → laneData アクセス失敗
            │         → laneData null チェック
            │         → Dictionary Item プロパティ確認
            └─ No  → 一部レーンのみ失敗？
                      ├─ Yes → 当該レーンの例外ログ確認
                      └─ No  → 正常動作
```

### 7.6) よくあるエラーと解決

| エラーメッセージ | 原因 | 解決 |
|------------------|------|------|
| `NullReferenceException at laneData` | laneData フィールドが見つからない | フィールド名確認、ゲームバージョンチェック |
| `TargetInvocationException` | 誤った引数でコンストラクタ呼び出し | コンストラクタシグネチャ再確認 |
| `ArgumentOutOfRangeException` | 存在しないレーンへアクセス | Dictionary ContainsKey チェック |
| `InvalidCastException` | 型変換失敗 | 実際の型を確認、キャスト削除 |

---

## 8) パフォーマンス最適化のヒント

### 8.1) 不要なリフレクション呼び出しを減らす

```csharp
// ❌ 毎回リフレクション
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = note.GetType().GetField("timing").GetValue(note);  // 毎回 GetField!
}

// ✅ フィールド情報キャッシュ
var timingField = noteType.GetField("timing");
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = timingField.GetValue(note);  // キャッシュ済み FieldInfo を使用
}
```

### 8.2) 空レーンのスキップ

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = GetNoteListForLane(sxgtData, lane);
    int count = GetCount(noteList);
    
    if (count == 0)
    {
        continue;  // 空レーンは処理しない
    }
    
    // 実処理
}
```

### 8.3) 並列処理(注意して使用)

```csharp
// 読取専用処理のみ並列化可能
Parallel.For(0, 10, lane =>
{
    try
    {
        var notes = ExtractNotesFromLane(sxgtData, lane);
        ProcessNotes(notes);
    }
    catch (Exception ex)
    {
        Logger.Error($"レーン {lane} 処理エラー: {ex}");
    }
});

// ⚠️ 注意: laneData の変更処理は並列化しないこと！
```

### 8.4) メモリ効率

```csharp
// ❌ 毎回新しい配列を生成
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });  // 新規配列!
}

// ✅ 配列を再利用
object[] indexArgs = new object[1];
for (int i = 0; i < count; i++)
{
    indexArgs[0] = i;
    var note = noteItemProp.GetValue(noteList, indexArgs);
}
```

---

## 9) 要約

### 作業別比較表

| 作業 | 担当クラス | コアメソッド | laneData 変更有無 | 主目的 |
|------|------------|--------------|-------------------|--------|
| **型情報収集** | `SXGTDataHook` | `ClearAllNotes` | ❌ (読取前) | ランタイム型キャッシュ |
| **ノーツ削除** | `SXGTDataHook` | `ClearAllNotes` | ✅ (変更) | 元ノーツ削除 |
| **ノーツ分析/抽出** | `NoteDataExtractor` | `ExtractNoteData` | ❌ (読取のみ) | 統計/分析 |
| **カスタムノーツ注入** | `CustomChartInjector` | `InjectNotes` | ✅ (追加) | BMS ノーツ追加 |

### コア原則

1. **リフレクションパターン**
   - 全レーンアクセスにリフレクション + indexer パターンを使用
   - 難読化対応のためランタイム型情報を活用

2. **型抽出**
   - 型情報は実行時に実オブジェクトから抽出
   - バージョン変更/難読化へ自動対応

3. **安全削除**
   - ノーツ削除は2段階安全削除 (Clear → RemoveAt フォールバック)
   - 逆順削除でインデックスエラー防止

4. **固定レーン範囲**
   - レーン範囲は 0〜9 固定（必要時は動的拡張可能）
   - BMS チャンネル `#xxx11`〜`#xxx1A` に対応

5. **エラー分離**
   - 個別レーンのエラーは分離処理（他レーンへ影響なし）
   - try-catch で各レーンを独立処理

### 全体処理フロー

```
1. 曲選択/ローディング
   ↓
2. SXGTData オブジェクト生成 (ゲーム内部)
   ↓
3. laneData アクセス (リフレクション)
   ↓
4. 型情報収集 (最初のノーツから)
   ├─ _shortNoteType キャッシュ
   ├─ _holdNoteType キャッシュ
   └─ コンストラクタキャッシュ
   ↓
5. 元ノーツ削除 (Clear/RemoveAt)
   ├─ レーン 0: Clear
   ├─ レーン 1: Clear
   └─ ...
   ↓
6. カスタムノーツ注入 (BMS パース結果)
   ├─ ShortNote 生成 → レーンに追加
   └─ HoldNote 生成 → レーンに追加
   ↓
7. ゲームプレイ開始
```

### 改善方向の提案

1. **動的レーン範囲**: ゲームが10レーン以上を使用する場合に備えた動的範囲設定
2. **型検証**: キャッシュされた型情報の有効性検査強化
3. **パフォーマンスプロファイリング**: ボトルネック区間の特定と最適化
4. **エラーリカバリ**: 削除失敗時のリトライロジック追加
5. **ログ改善**: より詳細なデバッグ情報の提供
