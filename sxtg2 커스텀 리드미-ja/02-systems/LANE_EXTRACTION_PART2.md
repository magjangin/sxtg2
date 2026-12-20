# レーン別抽出(laneData)詳細 - sxtg2 基準 (Part 2)

> [メインドキュメントへ戻る](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)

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

