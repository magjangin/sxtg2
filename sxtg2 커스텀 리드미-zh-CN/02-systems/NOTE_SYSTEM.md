[한국어](../../sxtg2%20커스텀%20리드미/02-systems/NOTE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/NOTE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/NOTE_SYSTEM.md) · [简体中文](NOTE_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🎵 音符系统

**音符创建、转换、注入、皮肤与视觉演出系统**

---

## 音符类型

```csharp
// ParsedNote (BMS -> 中间格式)
public class ParsedNote
{
    public float Time { get; set; }        // 秒为单位
    public int Lane { get; set; }          // 0-9
    public NoteType NoteType { get; set; } // Normal, Long, Open
    public float Length { get; set; }      // 长条长度
}

// 游戏音符
RhythmGame.ShortNote  // 普通音符
RhythmGame.HoldNote   // 长条音符
```

---

## 音符创建

### 创建 `ShortNote`

```csharp
public static object CreateShortNote(ParsedNote parsed)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    // 创建
    var note = constructor.Invoke(new object[] { 
        parsed.Time, 
        parsed.Lane 
    });
    
    // 设置字段
    SetField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetField(note, "nColor", GetNoteColor(parsed.Lane));
    SetField(note, "targetLane", parsed.Lane);
    SetField(note, "timing", parsed.Time);
    
    return note;
}
```

### 创建 `HoldNote`

```csharp
public static object CreateHoldNote(ParsedNote parsed)
{
    var type = TypeCache.HoldNoteType;
    
    // 查找构造函数（接收 duration 的版本）
    var constructor = type.GetConstructor(new[] { 
        typeof(float),  // timing
        typeof(object), // nType
        typeof(object), // nColor
        typeof(int),    // targetLane
        typeof(float)   // duration
    });
    
    // 创建
    var note = constructor.Invoke(new object[] { 
        parsed.Time,
        GetEnumValue("NoteType", "HOLD"),
        GetNoteColor(parsed.Lane),
        parsed.Lane,
        parsed.Length
    });
    
    // 生成 tickTime
    var tickTime = GenerateTickTimeArray(parsed.Time, parsed.Length);
    SetField(note, "tickTime", tickTime);
    SetField(note, "tickLength", tickTime.Length);
    SetField(note, "tickJudge", new bool[tickTime.Length]);
    SetField(note, "isFinished", false);
    SetField(note, "isHeadJudged", false);
    SetField(note, "elapsedTick", 0);
    
    return note;
}
```

---

## `tickTime` 生成

```csharp
public static float[] GenerateTickTimeArray(float timing, float duration)
{
    const float FIRST_TICK_OFFSET = 0.188f;
    const float TICK_INTERVAL = 0.094f;
    
    var tickList = new List<float>();
    var endTime = timing + duration;
    var currentTime = timing + FIRST_TICK_OFFSET;
    
    while (currentTime < endTime)
    {
        tickList.Add(currentTime);
        currentTime += TICK_INTERVAL;
    }
    
    return tickList.ToArray();
}

// 示例
// timing = 91.5, duration = 1.5
// tickTime = [91.688, 91.782, 91.876, ..., 92.813]
```

---

## 音符颜色规则

```csharp
public static object GetNoteColor(int lane)
{
    // OPEN/CLOSE（轨道 9）
    if (lane == 9)
        return GetEnumValue("NoteColor", "OPEN");
    
    // RED（轨道 4, 5）
    if (lane == 4 || lane == 5)
        return GetEnumValue("NoteColor", "RED");
    
    // BLUE（其余）
    return GetEnumValue("NoteColor", "BLUE");
}
```

---

## 音符注入

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    if (_parsedBmsNotes == null || _parsedBmsNotes.Count == 0)
        return;
    
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);
    
    // 按轨道分组
    var notesByLane = _parsedBmsNotes
        .GroupBy(n => n.Lane)
        .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Time).ToList());
    
    // 注入到各轨道
    foreach (var kvp in notesByLane)
    {
        int lane = kvp.Key;
        var notes = kvp.Value;
        
        var laneList = laneData[lane];
        laneList.Clear();
        
        foreach (var parsed in notes)
        {
            object gameNote;
            
            if (parsed.NoteType == NoteType.Normal)
                gameNote = CreateShortNote(parsed);
            else
                gameNote = CreateHoldNote(parsed);
            
            laneList.Add(gameNote);
        }
        
        MelonLogger.Msg($"轨道 {lane}: 注入 {notes.Count} 颗音符");
    }
}
```

---

## 音符配对（长条）

```csharp
public static void MatchHoldNotes(List<ParsedNote> notes)
{
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // 长条起始 (02)
            if (note.NoteType == NoteType.Long)
            {
                // 查找下一个 HoldEnd (03)
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var endNote = laneNotes[j];
                    
                    if (endNote.NoteType == NoteType.HoldEnd)
                    {
                        // 计算长度
                        note.Length = endNote.Time - note.Time;
                        
                        // 移除结束音符
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
            
            // OPEN (04)
            else if (note.NoteType == NoteType.Open)
            {
                // 查找下一个 CLOSE (05)
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var closeNote = laneNotes[j];
                    
                    if (closeNote.NoteType == NoteType.Close)
                    {
                        note.Length = closeNote.Time - note.Time;
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
        }
    }
    
    // 移除 HoldEnd 和 Close 音符
    notes.RemoveAll(n => 
        n.NoteType == NoteType.HoldEnd || 
        n.NoteType == NoteType.Close
    );
}
```

---

## 音符校验

```csharp
public static bool ValidateNote(ParsedNote note)
{
    // 时间校验
    if (note.Time < 0)
    {
        MelonLogger.Warning($"无效时间: {note.Time}");
        return false;
    }
    
    // 轨道校验
    if (note.Lane < 0 || note.Lane > 9)
    {
        MelonLogger.Warning($"无效轨道: {note.Lane}");
        return false;
    }
    
    // 长条长度校验
    if ((note.NoteType == NoteType.Long || note.NoteType == NoteType.Open) 
        && note.Length <= 0)
    {
        MelonLogger.Warning($"无效长条长度: {note.Length}");
        return false;
    }
    
    return true;
}
```

---

## 音符排序

```csharp
public static void SortNotes(List<ParsedNote> notes)
{
    // 按时间 -> 轨道顺序排序
    notes.Sort((a, b) =>
    {
        int timeCompare = a.Time.CompareTo(b.Time);
        if (timeCompare != 0)
            return timeCompare;
        
        return a.Lane.CompareTo(b.Lane);
    });
}
```

---

---

## 续篇 (Part 2)

- [NOTE_SYSTEM_PART2.md](NOTE_SYSTEM_PART2.md)
