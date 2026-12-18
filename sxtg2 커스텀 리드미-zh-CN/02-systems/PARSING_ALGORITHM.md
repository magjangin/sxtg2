[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PARSING_ALGORITHM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/PARSING_ALGORITHM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/PARSING_ALGORITHM.md) · [简体中文](PARSING_ALGORITHM.md)

> 本文档为韩语原版的翻译。

# 🔍 解析算法

**BMS 文件解析算法详情**

---

## 整体解析流程

```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    // 1. 初始化
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 2. 读取文件
    var lines = File.ReadAllLines(filePath, Encoding.UTF8);
    
    // 3. 逐行解析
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
    
    // 4. 后处理
    notes = notes.OrderBy(n => n.Time).ToList();
    CalculateHoldNoteLengths(notes);
    notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
    
    return notes;
}
```

---

## 头部解析

```csharp
private static void ParseHeaderLine(string line, 
    Dictionary<string, float> bpmDict, 
    List<BpmData> dataList)
{
    // "#KEY VALUE" 格式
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

## 数据行解析

```csharp
private static void ParseDataLine(string line, 
    List<ParsedNote> notes, 
    List<BpmData> dataList,
    Dictionary<string, float> bpmDict)
{
    // "#MMMCC:数据" 格式
    var colonIndex = line.IndexOf(':');
    var header = line.Substring(1, colonIndex - 1);
    var data = line.Substring(colonIndex + 1);
    
    // 提取 Measure 和 Channel
    int measure = 0;
    int channel = 0;
    
    if (header.Length >= 5)
    {
        // #MMMCC 格式
        var measureStr = header.Substring(0, header.Length - 2);
        var channelStr = header.Substring(header.Length - 2);
        
        int.TryParse(measureStr, out measure);
        int.TryParse(channelStr, out channel);
    }
    else if (header.Length >= 2)
    {
        // #CC 格式（省略 Measure）
        var channelStr = header.Substring(header.Length - 2);
        int.TryParse(channelStr, out channel);
    }
    
    // 通道过滤
    if (!IsValidChannel(channel))
        return;
    
    // 解析音符数据
    ParseNoteData(measure, channel, data, notes, dataList);
}
```

---

## 音符数据解析

```csharp
private static void ParseNoteData(int measure, int channel, string data,
    List<ParsedNote> notes, List<BpmData> dataList)
{
    var objLength = data.Length / 2; // 总槽位数
    
    for (int i = 0; i < data.Length; i += 2)
    {
        var noteValue = data.Substring(i, 2);
        if (noteValue == "00") continue;
        
        // 计算 Tick
        var slotIndex = i / 2;
        var tick = (float)measure + ((float)slotIndex / objLength);
        
        // 计算时间
        var time = CalculateTime(tick, dataList);
        
        // 轨道映射
        int lane;
        if (noteValue == "04" || noteValue == "05")
            lane = 9; // OPEN/CLOSE
        else if (LaneMapping.ContainsKey(channel))
            lane = LaneMapping[channel];
        else
            continue;
        
        // 确定音符类型
        var noteType = GetNoteType(noteValue);
        
        // 创建 ParsedNote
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

## 时间计算算法

```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    // 无 BPM 数据
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    // 小于当前 tick 的 BPM 变化
    var relevantBpms = dataList.Where(d => d.Tick < tick).ToList();
    
    // 无 BPM 变化
    if (relevantBpms.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    // 存在 BPM 变化 - 分段计算
    float time = 0f;
    
    for (int i = relevantBpms.Count - 1; i >= 0; i--)
    {
        var currentBpm = relevantBpms[i];
        float offset;
        
        if (i == 0)
        {
            // 最后一段：至当前 tick
            offset = tick - currentBpm.Tick;
        }
        else
        {
            // 中间段：至下一 BPM 变化点
            var prevBpm = relevantBpms[i - 1];
            offset = prevBpm.Tick - currentBpm.Tick;
        }
        
        // 累加时间 (1 measure = 4 beats)
        time += offset * 4f * currentBpm.Freq;
    }
    
    return time;
}
```

**示例：**
```text
BPM 变化：
- Tick 0.0: 120 BPM (Freq = 0.5)
- Tick 2.0: 180 BPM (Freq = 0.333)

当前 Tick：3.5

计算：
1. Tick 2.0~3.5 (180 BPM)
   time = (3.5 - 2.0) × 4 × 0.333 = 2.0 秒

2. Tick 0.0~2.0 (120 BPM)
   time += (2.0 - 0.0) × 4 × 0.5 = 4.0 秒

总时间：6.0 秒
```

---

## 长条音符长度计算

```csharp
private static void CalculateHoldNoteLengths(List<ParsedNote> notes)
{
    // 按轨道分组
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // 普通长条 (02-03)
            if (note.NoteType == NoteType.Long)
            {
                var endNote = FindNextNote(laneNotes, i, NoteType.HoldEnd);
                if (endNote != null)
                {
                    note.Length = endNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"未找到长条结束音符: Lane {note.Lane}, Time {note.Time}");
                }
            }
            
            // 开合 (04-05)
            else if (note.NoteType == NoteType.Open)
            {
                var closeNote = FindNextNote(laneNotes, i, NoteType.Close);
                if (closeNote != null)
                {
                    note.Length = closeNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"未找到合音符: Lane {note.Lane}, Time {note.Time}");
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

## 通道校验

```csharp
private static bool IsValidChannel(int channel)
{
    // 音符通道
    if (LaneMapping.ContainsKey(channel))
        return true;
    
    // OPEN/CLOSE 通道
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

## 音符类型判定

```csharp
private static NoteType GetNoteType(string noteValue)
{
    if (NoteTypeMapping.ContainsKey(noteValue))
        return NoteTypeMapping[noteValue];
    
    return NoteType.Normal; // 默认值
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

## 优化技巧

### 1. 字符串处理优化

```csharp
// 不推荐
for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2); // 每次生成新字符串
}

// 推荐
var span = data.AsSpan();
for (int i = 0; i < span.Length; i += 2)
{
    var noteValue = span.Slice(i, 2).ToString(); // 仅在需要时生成
}
```

### 2. 字典缓存

```csharp
// 使用静态字典
private static readonly Dictionary<int, int> LaneMapping = ...;
private static readonly Dictionary<string, NoteType> NoteTypeMapping = ...;
```

### 3. 减少 LINQ

```csharp
// 不推荐
var relevantBpms = dataList.Where(d => d.Tick < tick).OrderBy(d => d.Tick).ToList();

// 推荐（若已排序）
var relevantBpms = new List<BpmData>();
foreach (var bpm in dataList)
{
    if (bpm.Tick >= tick) break;
    relevantBpms.Add(bpm);
}
```

---

## 错误处理

```csharp
public static List<ParsedNote> ParseBmsFileSafe(string filePath)
{
    try
    {
        return ParseBmsFile(filePath);
    }
    catch (FileNotFoundException)
    {
        MelonLogger.Error($"未找到文件: {filePath}");
        return new List<ParsedNote>();
    }
    catch (FormatException ex)
    {
        MelonLogger.Error($"解析错误: {ex.Message}");
        return new List<ParsedNote>();
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"未知错误: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
        return new List<ParsedNote>();
    }
}
```

---

## 统计与校验

```csharp
private static void ValidateAndLogStatistics(List<ParsedNote> notes)
{
    MelonLogger.Msg($"=== 解析完成 ===");
    MelonLogger.Msg($"总音符: {notes.Count}");
    
    var byType = notes.GroupBy(n => n.NoteType);
    foreach (var group in byType)
    {
        MelonLogger.Msg($"{group.Key}: {group.Count()} 颗");
    }
    
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"轨道 {group.Key}: {group.Count()} 颗");
    }
    
    // 校验
    var invalidNotes = notes.Where(n => n.Time < 0 || n.Lane < 0 || n.Lane > 9).ToList();
    if (invalidNotes.Any())
    {
        MelonLogger.Warning($"发现 {invalidNotes.Count} 颗无效音符");
    }
}
```
