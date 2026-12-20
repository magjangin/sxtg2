# レーン別抽出(laneData)詳細 - sxtg2 基準 (Part 3)

> [メインドキュメントへ戻る](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)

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
