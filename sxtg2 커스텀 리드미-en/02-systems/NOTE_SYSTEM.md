[한국어](../../sxtg2%20커스텀%20리드미/02-systems/NOTE_SYSTEM.md) · [English](NOTE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/NOTE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/NOTE_SYSTEM.md)

> This is a translation of the Korean document.

# 🎵 Note System

**Note creation, conversion, injection, skins, and visual modifier system**

---

## Note Types

```csharp
// ParsedNote (BMS -> intermediate format)
public class ParsedNote
{
    public float Time { get; set; }        // Seconds
    public int Lane { get; set; }          // 0-9
    public NoteType NoteType { get; set; } // Normal, Long, Open
    public float Length { get; set; }      // Hold length
}

// Game notes
RhythmGame.ShortNote  // Normal note
RhythmGame.HoldNote   // Hold note
```

---

## Note Creation

### Creating `ShortNote`

```csharp
public static object CreateShortNote(ParsedNote parsed)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    // Instantiate
    var note = constructor.Invoke(new object[] { 
        parsed.Time, 
        parsed.Lane 
    });
    
    // Set fields
    SetField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetField(note, "nColor", GetNoteColor(parsed.Lane));
    SetField(note, "targetLane", parsed.Lane);
    SetField(note, "timing", parsed.Time);
    
    return note;
}
```

### Creating `HoldNote`

```csharp
public static object CreateHoldNote(ParsedNote parsed)
{
    var type = TypeCache.HoldNoteType;
    
    // Find constructor (version accepting duration)
    var constructor = type.GetConstructor(new[] { 
        typeof(float),  // timing
        typeof(object), // nType
        typeof(object), // nColor
        typeof(int),    // targetLane
        typeof(float)   // duration
    });
    
    // Instantiate
    var note = constructor.Invoke(new object[] { 
        parsed.Time,
        GetEnumValue("NoteType", "HOLD"),
        GetNoteColor(parsed.Lane),
        parsed.Lane,
        parsed.Length
    });
    
    // Generate tickTime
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

## `tickTime` Generation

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

// Example
// timing = 91.5, duration = 1.5
// tickTime = [91.688, 91.782, 91.876, ..., 92.813]
```

---

## Note Color Rules

```csharp
public static object GetNoteColor(int lane)
{
    // OPEN/CLOSE (lane 9)
    if (lane == 9)
        return GetEnumValue("NoteColor", "OPEN");
    
    // RED (lanes 4, 5)
    if (lane == 4 || lane == 5)
        return GetEnumValue("NoteColor", "RED");
    
    // BLUE (others)
    return GetEnumValue("NoteColor", "BLUE");
}
```

---

## Note Injection

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    if (_parsedBmsNotes == null || _parsedBmsNotes.Count == 0)
        return;
    
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);
    
    // Group by lane
    var notesByLane = _parsedBmsNotes
        .GroupBy(n => n.Lane)
        .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Time).ToList());
    
    // Inject into each lane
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
        
        MelonLogger.Msg($"Lane {lane}: injected {notes.Count} notes");
    }
}
```

---

## Hold Note Matching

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
            
            // Hold start (02)
            if (note.NoteType == NoteType.Long)
            {
                // Find next HoldEnd (03)
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var endNote = laneNotes[j];
                    
                    if (endNote.NoteType == NoteType.HoldEnd)
                    {
                        // Compute length
                        note.Length = endNote.Time - note.Time;
                        
                        // Remove end note
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
            
            // OPEN (04)
            else if (note.NoteType == NoteType.Open)
            {
                // Find next CLOSE (05)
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
    
    // Remove HoldEnd and Close notes
    notes.RemoveAll(n => 
        n.NoteType == NoteType.HoldEnd || 
        n.NoteType == NoteType.Close
    );
}
```

---

## Note Validation

```csharp
public static bool ValidateNote(ParsedNote note)
{
    // Validate time
    if (note.Time < 0)
    {
        MelonLogger.Warning($"Invalid time: {note.Time}");
        return false;
    }
    
    // Validate lane
    if (note.Lane < 0 || note.Lane > 9)
    {
        MelonLogger.Warning($"Invalid lane: {note.Lane}");
        return false;
    }
    
    // Validate hold length
    if ((note.NoteType == NoteType.Long || note.NoteType == NoteType.Open) 
        && note.Length <= 0)
    {
        MelonLogger.Warning($"Invalid hold length: {note.Length}");
        return false;
    }
    
    return true;
}
```

---

## Note Sorting

```csharp
public static void SortNotes(List<ParsedNote> notes)
{
    // Sort by time -> lane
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

## Continued in Part 2

- [NOTE_SYSTEM_PART2.md](NOTE_SYSTEM_PART2.md)
