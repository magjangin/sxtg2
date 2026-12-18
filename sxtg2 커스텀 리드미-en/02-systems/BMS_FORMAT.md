[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_FORMAT.md) · [English](BMS_FORMAT.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/BMS_FORMAT.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/BMS_FORMAT.md)

> This is a translation of the Korean document.

# 📄 BMS File Format

**Detailed BMS File Format Specification**

---

## File Structure

```bms
#PLAYER 1
#GENRE Dance
#TITLE Sample Song
#ARTIST Test Artist
#BPM 120
#PLAYLEVEL 5

#WAV01 kick.wav
#WAV02 snare.wav
#BMP01 bg.bmp

#00111:01010000
#00112:00020300
#00116:01000100
```

---

## Header Commands

### Metadata

```bms
#PLAYER 1          # Player count (1 or 2)
#GENRE Dance       # Genre
#TITLE Song Name   # Song title
#ARTIST Artist     # Artist
#PLAYLEVEL 5       # Difficulty level
```

### BPM Settings

```bms
#BPM 120           # Base BPM
#BPM01 180         # BPM index 01 = 180
#BPM02 140         # BPM index 02 = 140
```

**Implementation:**
```csharp
if (key == "BPM")
{
    if (value.Length == 2) // #BPMXX
    {
        var index = value.Substring(0, 2);
        var bpm = float.Parse(value.Substring(2));
        bpmDict[index] = bpm;
    }
    else // #BPM
    {
        var bpm = float.Parse(value);
        bpmDict["00"] = bpm;
        
        // Add to dataList
        dataList.Add(new BpmData 
        { 
            Tick = 0, 
            Freq = 60f / bpm 
        });
    }
}
```

### Resource Definitions

```bms
#WAV01 kick.wav    # Sound 01
#WAV02 snare.wav   # Sound 02
#WAVZZ bass.wav    # Sound ZZ (base-36)

#BMP01 bg.bmp      # Image 01
#BMP02 layer.bmp   # Image 02
```

**Note:** `sxtg2` ignores resource definitions.

---

## Data Lines

### Basic Format

```text
#MMMCC:Data

MMM: Measure (measure number, 3 digits, optional)
CC:  Channel (channel number, 2 digits)
Data: Hex values (2 characters per slot)
```

### Example

```bms
#00111:01010000
  ^^^   ^^^^^^^^
  │││   └─ Data (01, 01, 00, 00)
  ││└─ Channel 11
  └┴─ Measure 001

#16:0203
 ^  ^^^^
 │  └─ Data (02, 03)
 └─ Channel 16 (Measure omitted = 000)
```

---

## Channel Definitions

### Note Channels (Supported)

```text
11: P1 Lane 1 -> Game Lane 1
12: P1 Lane 2 -> Game Lane 2
13: P1 Lane 3 -> Game Lane 3
14: P1 Lane 4 -> Game Lane 4
15: P1 Lane 5 -> Game Lane 5
16: P1 Lane 6 -> Game Lane 0
18: P1 Lane 7 -> Game Lane 6
```

**Implementation:**
```csharp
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

### BGA Channels (Ignored)

```text
01: BGA Base
02: BGA Layer 1
03: BGA Layer 2
04: BGA Poor
```

### BPM Change Channels (Historically Unsupported — Supported in v1.5.0+ via `BmsTimeline`)

```text
03: BPM change (hex)
08: Extended BPM change
```

### STOP Channel (Historically Unsupported — Supported in v1.6.0+ via `BmsTimeline`)

```text
09: STOP sequence
```

---

## Note Values

### Normal Notes

```text
01: Normal note -> SHORT
00: Empty slot
```

### Hold Notes

```text
02: Hold start -> HOLD
03: Hold end (removed)
```

**Example:**
```bms
#00111:02000300
        ^    ^
        │    └─ Hold end (slot 2)
        └─ Hold start (slot 0)
```

### Open / Close Notes

```text
04: OPEN -> HOLD (Lane 9)
05: CLOSE (removed)
```

**Example:**
```bms
#00104:04000500
        ^    ^
        │    └─ CLOSE (slot 2)
        └─ OPEN (slot 0)
```

---

## Tick Calculation

```text
tick = measure + (slot_index / total_slots)
```

**Example:**
```bms
#00116:01020304
```

- Measure: `001`
- Data length: `8` (4 values × 2 characters)
- Total slots: `4`

```text
Slot 0 (01): tick = 1 + (0 / 4) = 1.000
Slot 1 (02): tick = 1 + (1 / 4) = 1.250
Slot 2 (03): tick = 1 + (2 / 4) = 1.500
Slot 3 (04): tick = 1 + (3 / 4) = 1.750
```

**Implementation:**
```csharp
var objLength = data.Length / 2; // Total slots

for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2);
    if (noteValue == "00") continue;
    
    var slotIndex = i / 2;
    var tick = (float)measure + ((float)slotIndex / objLength);
    
    // ...
}
```

---

## Time Calculation

```text
time = tick × 4 × (60 / BPM)
```

**Example:**
```text
BPM: 120
tick: 1.25

time = 1.25 × 4 × (60 / 120)
     = 1.25 × 4 × 0.5
     = 2.5s
```

**Implementation:**
```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    var data = dataList.FindAll(d => d.Tick < tick);
    if (data.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    float time = 0f;
    for (var j = data.Count - 1; j >= 0; j--)
    {
        var obj = data[j];
        var offset = (j == 0) ? tick - obj.Tick : data[j - 1].Tick - obj.Tick;
        time += offset * 4f * obj.Freq;
    }
    
    return time;
}
```

---

## File Examples

### Simple BMS

```bms
#BPM 120
#TITLE Simple Song

#00111:01010000
#00112:00020300
#00116:01000100
```

### With Hold Notes

```bms
#BPM 140
#TITLE Hold Test

#00111:02000000
#00111:00000300
#00112:01010101
```

### With Open / Close Notes

```bms
#BPM 160
#TITLE Open Test

#00104:04000000
#00104:00000500
#00111:01010101
```

---

## Parsing Sequence

```text
1. Read file
   ↓
2. Line-by-line processing
   ├─ Header? -> Store BPM / metadata
   └─ Data? -> Parse notes
   ↓
3. Sort notes (chronologically)
   ↓
4. Match hold notes
   ↓
5. Remove end notes
   ↓
6. Validation and statistics
```

**Implementation:**
```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    var lines = File.ReadAllLines(filePath);
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 1. Parse line by line
    foreach (var line in lines)
    {
        if (line.StartsWith("#"))
        {
            if (line.Contains(" "))
                ParseHeader(line, bpmDict, dataList);
            else if (line.Contains(":"))
                ParseNoteData(line, notes, dataList, bpmDict);
        }
    }
    
    // 2. Sort
    notes = notes.OrderBy(n => n.Time).ToList();
    
    // 3. Match holds
    CalculateHoldNoteLengths(notes);
    
    // 4. Statistics
    LogStatistics(notes);
    
    return notes;
}
```
