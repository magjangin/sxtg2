[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PARSING_ALGORITHM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/PARSING_ALGORITHM.md) · [日本語](PARSING_ALGORITHM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/PARSING_ALGORITHM.md)

> このドキュメントは韓国語版の翻訳です。

# 🔍 パースアルゴリズム

**BMS ファイルパースアルゴリズム詳細**

---

## 全体のパースフロー

```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    // 1. 初期化
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 2. ファイル読み込み
    var lines = File.ReadAllLines(filePath, Encoding.UTF8);
    
    // 3. 行別パース
    foreach (var line in lines)
    {
        var trimmed = line.Trim();
        if (string.IsNullOrEmpty(trimmed) || !trimmed.StartsWith("#"))
            continue;
        
        if (trimmed.Contains(" "))
            ParseHeaderLine(trimmed, bpmDict, dataList);
        else if (trimmed.Contains(":"))
            ParseDataLine(trimmed, notes, dataList, bpmDict);
    }
    
    // 4. 後処理
    notes = notes.OrderBy(n => n.Time).ToList();
    CalculateHoldNoteLengths(notes);
    notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
    
    return notes;
}
```

---

## ヘッダパース

```csharp
private static void ParseHeaderLine(string line, 
    Dictionary<string, float> bpmDict, 
    List<BpmData> dataList)
{
    // "#KEY VALUE" 形式
    var parts = line.Substring(1).Split(new[] { ' ' }, 2);
    if (parts.Length < 2) return;
    
    var key = parts[0].ToUpper();
    var value = parts[1];
    
    if (key.StartsWith("BPM"))
    {
        if (key.Length > 3) // #BPMXX
        {
            var index = key.Substring(3, 2);
            var bpm = float.Parse(value);
            bpmDict[index] = bpm;
        }
        else // #BPM
        {
            var bpm = float.Parse(value);
            bpmDict["00"] = bpm;
            
            dataList.Add(new BpmData 
            { 
                Tick = 0, 
                Freq = 60f / bpm 
            });
        }
    }
}
```

---

## データ行パース

```csharp
private static void ParseDataLine(string line, 
    List<ParsedNote> notes, 
    List<BpmData> dataList,
    Dictionary<string, float> bpmDict)
{
    // "#MMMCC:データ" 形式
    var colonIndex = line.IndexOf(':');
    var header = line.Substring(1, colonIndex - 1);
    var data = line.Substring(colonIndex + 1);
    
    // Measure と Channel 抽出
    int measure = 0;
    int channel = 0;
    
    if (header.Length >= 5)
    {
        // #MMMCC 形式
        var measureStr = header.Substring(0, header.Length - 2);
        var channelStr = header.Substring(header.Length - 2);
        
        int.TryParse(measureStr, out measure);
        int.TryParse(channelStr, out channel);
    }
    else if (header.Length >= 2)
    {
        // #CC 形式（Measure 省略）
        var channelStr = header.Substring(header.Length - 2);
        int.TryParse(channelStr, out channel);
    }
    
    // チャンネルフィルタリング
    if (!IsValidChannel(channel))
        return;
    
    // ノーツデータパース
    ParseNoteData(measure, channel, data, notes, dataList);
}
```

---

## ノーツデータパース

```csharp
private static void ParseNoteData(int measure, int channel, string data,
    List<ParsedNote> notes, List<BpmData> dataList)
{
    var objLength = data.Length / 2; // 総スロット数
    
    for (int i = 0; i < data.Length; i += 2)
    {
        var noteValue = data.Substring(i, 2);
        if (noteValue == "00") continue;
        
        // Tick 計算
        var slotIndex = i / 2;
        var tick = (float)measure + ((float)slotIndex / objLength);
        
        // 時間計算
        var time = CalculateTime(tick, dataList);
        
        // レーンマッピング
        int lane;
        if (noteValue == "04" || noteValue == "05")
            lane = 9; // OPEN/CLOSE
        else if (LaneMapping.ContainsKey(channel))
            lane = LaneMapping[channel];
        else
            continue;
        
        // ノーツタイプ決定
        var noteType = GetNoteType(noteValue);
        
        // ParsedNote 生成
        notes.Add(new ParsedNote
        {
            Time = time,
            Lane = lane,
            NoteType = noteType,
            OriginalNoteValue = noteValue
        });
    }
}
```

---

## 時間計算アルゴリズム

```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    // BPM データ無し
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    // 現在の tick より小さい BPM 変化
    var relevantBpms = dataList.Where(d => d.Tick < tick).ToList();
    
    // BPM 変化無し
    if (relevantBpms.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    // BPM 変化あり - 区間別計算
    float time = 0f;
    
    for (int i = relevantBpms.Count - 1; i >= 0; i--)
    {
        var currentBpm = relevantBpms[i];
        float offset;
        
        if (i == 0)
        {
            // 最後の区間: 現在の tick まで
            offset = tick - currentBpm.Tick;
        }
        else
        {
            // 中間区間: 次の BPM 変化まで
            var prevBpm = relevantBpms[i - 1];
            offset = prevBpm.Tick - currentBpm.Tick;
        }
        
        // 時間累積 (1 measure = 4 beats)
        time += offset * 4f * currentBpm.Freq;
    }
    
    return time;
}
```

**例:**
```text
BPM 変化:
- Tick 0.0: 120 BPM (Freq = 0.5)
- Tick 2.0: 180 BPM (Freq = 0.333)

現在の Tick: 3.5

計算:
1. Tick 2.0~3.5 (180 BPM)
   time = (3.5 - 2.0) × 4 × 0.333 = 2.0秒

2. Tick 0.0~2.0 (120 BPM)
   time += (2.0 - 0.0) × 4 × 0.5 = 4.0秒

合計時間: 6.0秒
```

---

## ホールドノーツ長さ計算

```csharp
private static void CalculateHoldNoteLengths(List<ParsedNote> notes)
{
    // レーン別グループ化
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // 通常ホールド (02-03)
            if (note.NoteType == NoteType.Long)
            {
                var endNote = FindNextNote(laneNotes, i, NoteType.HoldEnd);
                if (endNote != null)
                {
                    note.Length = endNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"ホールド終了が見つかりません: Lane {note.Lane}, Time {note.Time}");
                }
            }
            
            // オープン／クローズ (04-05)
            else if (note.NoteType == NoteType.Open)
            {
                var closeNote = FindNextNote(laneNotes, i, NoteType.Close);
                if (closeNote != null)
                {
                    note.Length = closeNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"クローズが見つかりません: Lane {note.Lane}, Time {note.Time}");
                }
            }
        }
    }
}

private static ParsedNote FindNextNote(List<ParsedNote> notes, int startIndex, NoteType targetType)
{
    for (int i = startIndex + 1; i < notes.Count; i++)
    {
        if (notes[i].NoteType == targetType)
        {
            return notes[i];
        }
    }
    return null;
}
```

---

## チャンネル検証

```csharp
private static bool IsValidChannel(int channel)
{
    // ノーツチャンネル
    if (LaneMapping.ContainsKey(channel))
        return true;
    
    // OPEN/CLOSE チャンネル
    if (channel == 4 || channel == 5)
        return true;
    
    return false;
}

private static readonly Dictionary<int, int> LaneMapping = new Dictionary<int, int>
{
    { 16, 0 },
    { 11, 1 },
    { 12, 2 },
    { 13, 3 },
    { 14, 4 },
    { 15, 5 },
    { 18, 6 }
};
```

---

## ノーツタイプ決定

```csharp
private static NoteType GetNoteType(string noteValue)
{
    if (NoteTypeMapping.ContainsKey(noteValue))
        return NoteTypeMapping[noteValue];
    
    return NoteType.Normal; // 既定値
}

private static readonly Dictionary<string, NoteType> NoteTypeMapping = new Dictionary<string, NoteType>
{
    { "01", NoteType.Normal },
    { "02", NoteType.Long },
    { "03", NoteType.HoldEnd },
    { "04", NoteType.Open },
    { "05", NoteType.Close }
};
```

---

## 最適化手法

### 1. 文字列処理の最適化

```csharp
// 悪い例
for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2); // 毎回新しい文字列を生成
}

// 良い例
var span = data.AsSpan();
for (int i = 0; i < span.Length; i += 2)
{
    var noteValue = span.Slice(i, 2).ToString(); // 必要なときだけ生成
}
```

### 2. ディクショナリキャッシュ

```csharp
// 静的ディクショナリを使用
private static readonly Dictionary<int, int> LaneMapping = ...;
private static readonly Dictionary<string, NoteType> NoteTypeMapping = ...;
```

### 3. LINQ 最小化

```csharp
// 悪い例
var relevantBpms = dataList.Where(d => d.Tick < tick).OrderBy(d => d.Tick).ToList();

// 良い例（すでにソート済みなら）
var relevantBpms = new List<BpmData>();
foreach (var bpm in dataList)
{
    if (bpm.Tick >= tick) break;
    relevantBpms.Add(bpm);
}
```

---

## エラー処理

```csharp
public static List<ParsedNote> ParseBmsFileSafe(string filePath)
{
    try
    {
        return ParseBmsFile(filePath);
    }
    catch (FileNotFoundException)
    {
        MelonLogger.Error($"ファイルが見つかりません: {filePath}");
        return new List<ParsedNote>();
    }
    catch (FormatException ex)
    {
        MelonLogger.Error($"パースエラー: {ex.Message}");
        return new List<ParsedNote>();
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"不明なエラー: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
        return new List<ParsedNote>();
    }
}
```

---

## 統計および検証

```csharp
private static void ValidateAndLogStatistics(List<ParsedNote> notes)
{
    MelonLogger.Msg($"=== パース完了 ===");
    MelonLogger.Msg($"総ノーツ: {notes.Count}");
    
    var byType = notes.GroupBy(n => n.NoteType);
    foreach (var group in byType)
    {
        MelonLogger.Msg($"{group.Key}: {group.Count()} 個");
    }
    
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"レーン {group.Key}: {group.Count()} 個");
    }
    
    // 検証
    var invalidNotes = notes.Where(n => n.Time < 0 || n.Lane < 0 || n.Lane > 9).ToList();
    if (invalidNotes.Any())
    {
        MelonLogger.Warning($"不正なノーツ {invalidNotes.Count} 個発見");
    }
}
```
