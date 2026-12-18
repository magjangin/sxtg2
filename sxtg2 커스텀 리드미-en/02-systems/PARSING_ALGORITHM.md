[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PARSING_ALGORITHM.md) · [English](PARSING_ALGORITHM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/PARSING_ALGORITHM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/PARSING_ALGORITHM.md)

> This is a translation of the Korean document.

# 🔍 Parsing Algorithm

**Detailed BMS File Parsing Algorithm**

---

## Overall Parsing Flow

```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    // 1. Initialize
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 2. Read file
    var lines = File.ReadAllLines(filePath, Encoding.UTF8);
    
    // 3. Parse line by line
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
    
    // 4. Post-process
    notes = notes.OrderBy(n => n.Time).ToList();
    CalculateHoldNoteLengths(notes);
    notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
    
    return notes;
}
```

---

## Header Parsing

```csharp
private static void ParseHeaderLine(string line, 
    Dictionary<string, float> bpmDict, 
    List<BpmData> dataList)
{
    // "#KEY VALUE" format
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

## Data Line Parsing

```csharp
private static void ParseDataLine(string line, 
    List<ParsedNote> notes, 
    List<BpmData> dataList,
    Dictionary<string, float> bpmDict)
{
    // "#MMMCC:Data" format
    var colonIndex = line.IndexOf(':');
    var header = line.Substring(1, colonIndex - 1);
    var data = line.Substring(colonIndex + 1);
    
    // Extract Measure and Channel
    int measure = 0;
    int channel = 0;
    
    if (header.Length >= 5)
    {
        // #MMMCC format
        var measureStr = header.Substring(0, header.Length - 2);
        var channelStr = header.Substring(header.Length - 2);
        
        int.TryParse(measureStr, out measure);
        int.TryParse(channelStr, out channel);
    }
    else if (header.Length >= 2)
    {
        // #CC format (Measure omitted)
        var channelStr = header.Substring(header.Length - 2);
        int.TryParse(channelStr, out channel);
    }
    
    // Filter channels
    if (!IsValidChannel(channel))
        return;
    
    // Parse note data
    ParseNoteData(measure, channel, data, notes, dataList);
}
```

---

## Note Data Parsing

```csharp
private static void ParseNoteData(int measure, int channel, string data,
    List<ParsedNote> notes, List<BpmData> dataList)
{
    var objLength = data.Length / 2; // Total slots
    
    for (int i = 0; i < data.Length; i += 2)
    {
        var noteValue = data.Substring(i, 2);
        if (noteValue == "00") continue;
        
        // Calculate Tick
        var slotIndex = i / 2;
        var tick = (float)measure + ((float)slotIndex / objLength);
        
        // Calculate Time
        var time = CalculateTime(tick, dataList);
        
        // Lane mapping
        int lane;
        if (noteValue == "04" || noteValue == "05")
            lane = 9; // OPEN/CLOSE
        else if (LaneMapping.ContainsKey(channel))
            lane = LaneMapping[channel];
        else
            continue;
        
        // Determine NoteType
        var noteType = GetNoteType(noteValue);
        
        // Create ParsedNote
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

## Time Calculation Algorithm

```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    // No BPM data
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    // BPM changes earlier than current tick
    var relevantBpms = dataList.Where(d => d.Tick < tick).ToList();
    
    // No BPM changes
    if (relevantBpms.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    // With BPM changes - compute per segment
    float time = 0f;
    
    for (int i = relevantBpms.Count - 1; i >= 0; i--)
    {
        var currentBpm = relevantBpms[i];
        float offset;
        
        if (i == 0)
        {
            // Last segment: up to current tick
            offset = tick - currentBpm.Tick;
        }
        else
        {
            // Middle segment: up to next BPM change
            var prevBpm = relevantBpms[i - 1];
            offset = prevBpm.Tick - currentBpm.Tick;
        }
        
        // Accumulate time (1 measure = 4 beats)
        time += offset * 4f * currentBpm.Freq;
    }
    
    return time;
}
```

**Example:**
```text
BPM changes:
- Tick 0.0: 120 BPM (Freq = 0.5)
- Tick 2.0: 180 BPM (Freq = 0.333)

Current Tick: 3.5

Calculation:
1. Tick 2.0~3.5 (180 BPM)
   time = (3.5 - 2.0) × 4 × 0.333 = 2.0s

2. Tick 0.0~2.0 (120 BPM)
   time += (2.0 - 0.0) × 4 × 0.5 = 4.0s

Total time: 6.0s
```

---

## Hold Note Length Calculation

```csharp
private static void CalculateHoldNoteLengths(List<ParsedNote> notes)
{
    // Group by lane
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // Normal hold (02-03)
            if (note.NoteType == NoteType.Long)
            {
                var endNote = FindNextNote(laneNotes, i, NoteType.HoldEnd);
                if (endNote != null)
                {
                    note.Length = endNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"Hold end not found: Lane {note.Lane}, Time {note.Time}");
                }
            }
            
            // Open/Close (04-05)
            else if (note.NoteType == NoteType.Open)
            {
                var closeNote = FindNextNote(laneNotes, i, NoteType.Close);
                if (closeNote != null)
                {
                    note.Length = closeNote.Time - note.Time;
                }
                else
                {
                    MelonLogger.Warning($"Close not found: Lane {note.Lane}, Time {note.Time}");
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

## Channel Validation

```csharp
private static bool IsValidChannel(int channel)
{
    // Note channels
    if (LaneMapping.ContainsKey(channel))
        return true;
    
    // OPEN/CLOSE channels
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

## Note Type Resolution

```csharp
private static NoteType GetNoteType(string noteValue)
{
    if (NoteTypeMapping.ContainsKey(noteValue))
        return NoteTypeMapping[noteValue];
    
    return NoteType.Normal; // Default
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

## Optimization Techniques

### 1. String Processing Optimization

```csharp
// Bad
for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2); // Allocates new string every iteration
}

// Good
var span = data.AsSpan();
for (int i = 0; i < span.Length; i += 2)
{
    var noteValue = span.Slice(i, 2).ToString(); // Allocate only when needed
}
```

### 2. Dictionary Caching

```csharp
// Use static dictionaries
private static readonly Dictionary<int, int> LaneMapping = ...;
private static readonly Dictionary<string, NoteType> NoteTypeMapping = ...;
```

### 3. Minimize LINQ

```csharp
// Bad
var relevantBpms = dataList.Where(d => d.Tick < tick).OrderBy(d => d.Tick).ToList();

// Good (when already sorted)
var relevantBpms = new List<BpmData>();
foreach (var bpm in dataList)
{
    if (bpm.Tick >= tick) break;
    relevantBpms.Add(bpm);
}
```

---

## Error Handling

```csharp
public static List<ParsedNote> ParseBmsFileSafe(string filePath)
{
    try
    {
        return ParseBmsFile(filePath);
    }
    catch (FileNotFoundException)
    {
        MelonLogger.Error($"File not found: {filePath}");
        return new List<ParsedNote>();
    }
    catch (FormatException ex)
    {
        MelonLogger.Error($"Parse error: {ex.Message}");
        return new List<ParsedNote>();
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"Unknown error: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
        return new List<ParsedNote>();
    }
}
```

---

## Statistics and Validation

```csharp
private static void ValidateAndLogStatistics(List<ParsedNote> notes)
{
    MelonLogger.Msg($"=== Parse Complete ===");
    MelonLogger.Msg($"Total notes: {notes.Count}");
    
    var byType = notes.GroupBy(n => n.NoteType);
    foreach (var group in byType)
    {
        MelonLogger.Msg($"{group.Key}: {group.Count()}");
    }
    
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"Lane {group.Key}: {group.Count()}");
    }
    
    // Validation
    var invalidNotes = notes.Where(n => n.Time < 0 || n.Lane < 0 || n.Lane > 9).ToList();
    if (invalidNotes.Any())
    {
        MelonLogger.Warning($"Found {invalidNotes.Count} invalid notes");
    }
}
```
