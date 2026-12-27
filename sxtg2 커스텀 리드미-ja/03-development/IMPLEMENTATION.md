[한국어](../../sxtg2%20커스텀%20리드미/03-development/IMPLEMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/IMPLEMENTATION.md) · [日本語](IMPLEMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/IMPLEMENTATION.md)

> このドキュメントは韓国語版の翻訳です。

# 実装詳細

このドキュメントは **`sxtg2` MOD（現在のソリューション/ビルド対象）** の実装詳細とフック過程を説明します。

## 目次

1. [フック戦略](#フック戦略)
2. [型抽出実装](#型抽出実装)
3. [ノーツ注入実装](#ノーツ注入実装)
4. [コンストラクタ呼び出し実装](#コンストラクタ呼び出し実装)
5. [フィールド設定実装](#フィールド設定実装)
6. [BGA/BGM 差し替え実装](IMPLEMENTATION_PART2.md#bgabgm-差し替え実装)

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

1. **SXGTData コンストラクタ**
   - 目的: SXGTData インスタンス保存
   - 場所: `SXGTDataHook.SXGTDataConstructorPostfix`
   - 動作: インスタンスのみ保存、実際の処理は後続で実行

2. **ManagerPlay メソッド群**
   - `set_bms`: 譜面データ設定時点
   - `FetchBMSToModules`: BMS ファイルロード時点
   - `GetPatternFromDir`: パターンロード時点
   - 場所: `ManagerPlayHook`
   - 動作: 元ノーツ削除およびカスタム譜面注入をトリガー

3. **テキスト設定 (UnityEngine.UI.Text, TMPro.TextMeshProUGUI)**
   - 目的: 「커스텀 차트」テキスト検知および BMS 自動注入
   - 場所: `TextHook.TextSetterPrefix`
   - 動作: プレイローディングシーンで「커스텀 차트」テキスト検知時に BMS ファイルを自動ロード・注入

4. **ManagerMusicSelect メソッド群**
   - `ChangeTrackCursor`: トラック選択変更時点
   - `ChangeLevelCursor`: 難易度選択変更時点
   - 場所: `ManagerMusicSelectHook`
   - 動作: カスタムトラック選択時にサムネイルおよび demo.ogg を注入

5. **シーンロードイベント**
   - 目的: シーン変更検知および自動分析
   - 場所: `SceneDetector.OnSceneLoaded`
   - 動作: MusicSelect シーンロード時に TrackData を自動分析・注入

---

## 型抽出実装

### laneData から実際の型を抽出

**場所:** `SXGTDataHook.ClearAllNotes()`

**過程:**

1. **laneData アクセス**
   ```csharp
   var laneDataField = sxgtDataType.GetField("laneData", ...);
   var laneData = laneDataField.GetValue(sxgtDataInstance);
   ```

2. **各レーンのノーツ確認**
   ```csharp
   for (int lane = 0; lane <= 9; lane++)
   {
       var noteList = itemProp.GetValue(laneData, new object[] { lane });
       var itemProperty = noteList.GetType().GetProperty("Item");
       
       for (int i = 0; i < beforeCount; i++)
       {
           var note = itemProperty.GetValue(noteList, new object[] { i });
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

3. **型保存**
   ```csharp
   private static Type _shortNoteType = null;
   private static Type _holdNoteType = null;
   ```

4. **型返却メソッド**
   ```csharp
   public static Type GetShortNoteType()
   {
       return _shortNoteType ?? _actualNoteType;
   }
   
   public static Type GetHoldNoteType()
   {
       return _holdNoteType ?? _actualNoteType;
   }
   ```

---

## ノーツ注入実装

### 注入過程

**場所:** `CustomChartInjector.InjectBmsNotesToLaneData()`

**第1段階: 実際のノーツ型確認**
```csharp
// laneData から抽出した実際のノーツ型を使用
var actualNoteType = Hooks.SXGT.SXGTDataHook.GetActualNoteType();
if (actualNoteType != null)
{
    noteDataType = actualNoteType;
}

// **最適化 (2025.12)**: 
// 繰り返しの Reflection (`Assembly.GetTypes`) を避けるため、`NoteFactory` で Enum 型と値 (SHORT, HOLD, RED 等) をキャッシュします。
CustomChartInjector.CacheEnums(actualNoteType);
```

**第2段階: laneData の実際のジェネリック型確認**
```csharp
var noteList = itemProp.GetValue(laneData, new object[] { lane });
var noteListType = noteList.GetType();
Type actualListElementType = null;

if (noteListType.IsGenericType)
{
    var genericArgs = noteListType.GetGenericArguments();
    if (genericArgs.Length > 0)
    {
        actualListElementType = genericArgs[0];  // List<T> の T
    }
}
```

**第3段階: ノーツ生成および追加**
```csharp
foreach (var parsedNote in notes)
{
    // ノーツタイプに応じて適切な型で生成
    var gameNote = CreateGameNote(parsedNote, noteDataType);
    
    // laneData に追加（自動キャストされる）
    addMethod.Invoke(noteList, new object[] { gameNote });
}
```

---

## コンストラクタ呼び出し実装

### 型別コンストラクタ探索

**場所:** `CustomChartInjector.CreateGameNote()`

**第1段階: ノーツタイプ確認**
```csharp
bool isHoldNote = parsedNote.NoteType == BmsParser.NoteType.Long || 
                 parsedNote.NoteType == BmsParser.NoteType.Open;
```

**第2段階: 適切な型を選択**
```csharp
Type actualNoteType = noteDataType;
if (isHoldNote)
{
    var holdNoteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
    if (holdNoteType != null)
    {
        actualNoteType = holdNoteType;
    }
}
else
{
    var shortNoteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
    if (shortNoteType != null)
    {
        actualNoteType = shortNoteType;
    }
}
```

**第3段階: ホールドノーツコンストラクタを優先探索**
```csharp
if (isHoldNote && parsedNote.Length > 0f)
{
    var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
    
    // duration または tickTime を受け取るコンストラクタを探索
    var holdCtor = constructors.FirstOrDefault(c =>
    {
        var parameters = c.GetParameters();
        if (parameters.Length >= 5)
        {
            var lastParam = parameters[parameters.Length - 1];
            return lastParam.ParameterType == typeof(float) || 
                   lastParam.ParameterType == typeof(float[]);
        }
        return false;
    });
    
    if (holdCtor != null)
    {
        // コンストラクタに duration または tickTime を渡す
        var parameters = holdCtor.GetParameters();
        var paramValues = new List<object> { parsedNote.Time, nTypeValue, nColorValue, parsedNote.Lane };
        
        var lastParam = parameters[parameters.Length - 1];
        if (lastParam.ParameterType == typeof(float))
        {
            paramValues.Add(parsedNote.Length);  // duration を渡す
        }
        else if (lastParam.ParameterType == typeof(float[]))
        {
            paramValues.Add(tickTimeArray);  // tickTime を渡す
        }
        
        noteInstance = holdCtor.Invoke(paramValues.ToArray());
    }
}
```

**第4段階: 基本コンストラクタを試行**
```csharp
// ホールドノーツコンストラクタがなければ基本コンストラクタを使用
if (noteInstance == null)
{
    var ctor2 = constructors.FirstOrDefault(c => c.GetParameters().Length == 2);
    if (ctor2 != null)
    {
        noteInstance = ctor2.Invoke(new object[] { parsedNote.Time, parsedNote.Lane });
    }
}
```

---

## フィールド設定実装

### 大文字小文字無視のフィールド探索

**場所:** `CustomChartInjector.FindFieldCaseInsensitive()`

```csharp
private static FieldInfo FindFieldCaseInsensitive(Type type, string fieldName)
{
    if (type == null || string.IsNullOrEmpty(fieldName))
        return null;

    // まず正確な名前で探索
    var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    if (field != null)
        return field;

    // 大文字小文字を無視して探索
    var allFields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    return allFields.FirstOrDefault(f => 
        string.Equals(f.Name, fieldName, StringComparison.OrdinalIgnoreCase));
}
```

### フィールド設定

**場所:** `CustomChartInjector.SetNoteField()`

```csharp
private static void SetNoteField(object instance, Type type, string fieldName, object value)
{
    try
    {
        if (instance == null || type == null || value == null)
            return;

        // 大文字小文字を無視してフィールドを探索
        var field = FindFieldCaseInsensitive(type, fieldName);
        if (field != null)
        {
            field.SetValue(instance, value);
        }
    }
    catch
    {
        // フィールド設定失敗は無視
    }
}
```

### ホールドノーツフィールド設定

```csharp
// duration
SetNoteField(noteInstance, actualNoteType, "duration", parsedNote.Length);

// tickTime 配列
var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
SetNoteField(noteInstance, actualNoteType, "tickTime", tickTimeArray);
SetNoteField(noteInstance, actualNoteType, "tickLength", tickTimeArray.Length);

// tickJudge 配列
var tickJudgeArray = new bool[tickTimeArray.Length];
SetNoteField(noteInstance, actualNoteType, "tickJudge", tickJudgeArray);

// 状態フィールド
SetNoteField(noteInstance, actualNoteType, "isFinished", false);
SetNoteField(noteInstance, actualNoteType, "isHeadJudged", false);
SetNoteField(noteInstance, actualNoteType, "elapsedTick", 0);
```

### TrackData 難易度フィールド修正 (✅ 実装完了)

**場所:** `TrackDataAnalyzer.SetDifficultyFields()`

**目的:** 
- `track_info.txt` からパースしたカスタム難易度をゲームの TrackData オブジェクトに反映
- 曲選択画面で正しい難易度表示を保証

**過程:**

**第1段階: 難易度情報のパース**
```csharp
// TrackInfoParser.cs で track_info.txt をパース
// 例: "난이도: 7, 9, 11, 13" → List<int> { 7, 9, 11, 13 }
private static List<int> ParseDifficulties(string value)
{
    var difficulties = new List<int>();
    var parts = value.Split(new[] { ',', '/' }, StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var part in parts)
    {
        string trimmed = part.Trim();
        if (int.TryParse(trimmed, out int difficulty))
        {
            difficulties.Add(difficulty);
        }
    }
    
    return difficulties;
}
```

**第2段階: TrackData フィールド探索**
```csharp
// リフレクションで TrackData の難易度関連フィールドを探索
// 主なターゲットフィールド: Level, Level_LITE
string[] targetFieldNames = { "Level", "Level_LITE" };

foreach (var fieldName in targetFieldNames)
{
    FieldInfo field = trackDataType.GetField(fieldName, 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    
    if (field != null)
    {
        // フィールド型に応じて処理
    }
}
```

**第3段階: 配列型変換および割り当て**

難易度フィールドは様々な型を持つことがあります:

```csharp
// A. String 配列の場合（ゲームの一般的な形式）
if (elementType == typeof(string))
{
    // 2桁パディング形式に変換: 7 → "07", 11 → "11"
    string[] difficultyArray = new string[parsedDifficulties.Count];
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray[i] = parsedDifficulties[i].ToString("D2");
    }
    
    // TrackData オブジェクトに割り当て
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  難易度配列設定: {field.Name} (String[]) = [{string.Join(", ", difficultyArray)}]");
}

// B. 数値配列の場合 (int[], byte[], short[] 等)
else if (elementType == typeof(int) || elementType == typeof(byte) || elementType == typeof(short))
{
    // 適切な数値型の配列を生成
    Array difficultyArray = Array.CreateInstance(elementType, parsedDifficulties.Count);
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray.SetValue(Convert.ChangeType(parsedDifficulties[i], elementType), i);
    }
    
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  難易度配列設定: {field.Name} ({elementType.Name}[]) = [{string.Join(", ", parsedDifficulties)}]");
}
```

**第4段階: 追加の難易度フィールド処理**
```csharp
// Level, Level_LITE 以外にも難易度関連フィールドが存在する可能性がある
foreach (var field in fields)
{
    string fieldName = field.Name.ToLower();
    
    // "level" または "difficulty" を含むフィールドを探索
    if ((fieldName.Contains("level") || fieldName.Contains("difficulty")) && 
        !targetFieldNames.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
    {
        // 上記と同じ変換ロジックを適用
    }
}
```

**実行タイミング:**
```csharp
// MusicSelect シーンロード時に自動実行
// SceneDetector → MusicSelectAnalyzer → TrackDataAnalyzer
// 1. CloneAndModifyTrackData() で元の TrackData を複製
// 2. SetDifficultyFields() で難易度を修正
// 3. 修正された TrackData を TrackList に再設定
```

**ログ例:**
```
[SetDifficultyFields] 難易度配列割り当て開始: [7, 9, 11, 13]
  難易度配列設定: Level (String[]) = [07, 09, 11, 13]
  難易度配列設定: Level_LITE (String[]) = [07, 09, 11, 13]
```

**注意事項:**
- ⚠️ **参照型の特性**: TrackData は参照型のため、複製されたオブジェクトのフィールドを修正すると TrackList に反映されます
- ⚠️ **配列長**: 難易度配列の長さは原本と異なる場合があります (4個 → 5個 等)
- ⚠️ **型安全性**: `Convert.ChangeType()` で多様な数値型に対応
- ✅ **2桁パディング**: String 配列は "07", "09" 形式でゲーム UI と互換

---

---

## 続き (Part 2)

- [IMPLEMENTATION_PART2.md](IMPLEMENTATION_PART2.md)
