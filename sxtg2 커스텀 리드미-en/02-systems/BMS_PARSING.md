[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_PARSING.md) · [English](BMS_PARSING.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/BMS_PARSING.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/BMS_PARSING.md)

> This is a translation of the Korean document.

# BMS File Parsing Details

This document explains the BMS file parsing process in detail. *(Note: This reflects the baseline parser before v1.5.0/v1.6.0 added `BmsTimeline` for `#mmm02` meter changes, `#mmm03`/`#mmm08` BPM changes, `#STOPxx`/`#mmm09`, and 3-digit `#BPMxxx`.)*

## Table of Contents

1. [Initialization and File Scan](#initialization-and-file-scan)
2. [BMS File Parsing Details](#bms-file-parsing-details-1)
3. [Tick Calculation](#tick-calculation)
4. [Time Calculation Logic](#time-calculation-logic)
5. [Hold Note Length Calculation](#hold-note-length-calculation)
6. [Saving Parsed Results](#saving-parsed-results)
7. [Current Implementation Limitations](#current-implementation-limitations)

---

## Initialization and File Scan

**Location:** `sxtg2-mod/Main/Main.BmsBootstrap.cs`, `sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs`

### 1. Preparing the `hwa` Folder (Important)

Older `sxtg2` builds do not automatically create the `hwa` folder.  
Therefore, users must create the `hwa` folder directly in the game installation directory (or use v1.6.2+, which creates it on startup).

- **Path**: `{Game_Install_Folder}/hwa`
- If the folder does not exist, `Main.ScanAndParseBmsFiles()` exits quietly (logging only).

### 2. Scanning BMS Files (+ Default Chart Selection)

`Main.ScanAndParseBmsFiles()` searches for BMS files in the following locations:

- **Supported extensions**: `*.bms`, `*.bme`, `*.bml`
- **Search scope (important)**:
  - `hwa` **root folder**: `TopDirectoryOnly`
  - **First-level album folders** under `hwa`: `TopDirectoryOnly` in each folder
- **No recursive search is performed.** (However, `TextHook`'s TrackId-based search has separate logic.)

### 3. BMS Parsing (Statistics) and Target Application

`Main.ScanAndParseBmsFiles()` performs the following on every discovered BMS:

- Parses each BMS file via `BmsParser.ParseBmsFileWithStatistics(...)`
- Logs note statistics (total / normal / hold / open and missing end-notes)
- Sets the parsed result of the "first discovered file" as the **default chart** via `CustomChartInjector.SetParsedBmsNotes(...)`

Additionally, upon entering play:

- `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)` can locate and re-parse the BMS matching the current track and **overwrite** `CustomChartInjector.SetParsedBmsNotes(...)`.

---

## BMS File Parsing Details

**Location:** `sxtg2-mod/Loaders/BmsParser.cs`

Parsing reads line by line and handles two types of lines.

### Header Line Parsing (Lines Containing Spaces)

**Format:** `#KEY VALUE` (e.g., `#BPM 120`, `#BPM01 180`)

```csharp
if (line.Contains(' '))
{
    var split = line.Substring(1).Split(new[] { ' ' }, 2);
    if (split.Length >= 2)
    {
        var key = split[0];
        var value = split[1];
        
        if (key.Contains("BPM"))
        {
            // Extract BPM info
        }
    }
}
```

**Handling:**

- `#BPM`: Sets base BPM
  - Stored in `bpmDict["00"]`
  - Adds a `BpmData` object to `dataList` (`Tick = 0`, `Freq = 60 / BPM`)
- `#BPMXX`: Defines a specific BPM index (historically stored only and unused)
  - Stored in `bpmDict[XX]`

**Note:** In this baseline implementation, **BPM change channels (03, 04, 08) were not detected**. Only `#BPMXX` in the header was parsed, while actual BPM changes were not processed from note data channels. *(Added in v1.5.0+ via `BmsTimeline`.)*

### Note Data Line Parsing (Lines Containing Colons)

**Format:** `#MMMCC:Data` or `#CC:Data`
- `MMM`: Measure number (3 digits, optional)
- `CC`: Channel number (2 digits)
- `Data`: Hexadecimal note data (read in pairs of 2 characters)

**Parsing steps:**

1. **Extract Measure and Channel**
   ```csharp
   // 5+ chars: measure + channel (e.g., 00116)
   if (channel.Length >= 5)
   {
       var measureStr = channel.Substring(0, channel.Length - 2);
       var channelNum = channel.Substring(channel.Length - 2);
       if (int.TryParse(measureStr, out int m))
       {
           measure = m;
       }
   }
   // 2 chars: channel only (no measure, treated as measure=0)
   else if (channel.Length >= 2)
   {
       var channelNum = channel.Substring(channel.Length - 2);
       measure = 0;
   }
   ```

2. **Channel Filtering (Important)**
   - Supported channels: `11, 12, 13, 14, 15, 16, 18`
   - **Exceptionally, channels `04` and `05` lines are also processed.**
   - Other channels (including BPM change channels `03`, `08` in this legacy doc) were ignored in the baseline implementation.
   - Note values `04`, `05` **(within processed lines)** are recognized as OPEN/CLOSE notes and mapped to lane 9.

3. **Note Data Parsing** (`ParseNoteData()`)
   - Reads data 2 characters at a time to extract note values
   - `00` is an empty slot and ignored
   - For each note:
     - **Tick calculation**: `tick = measure + (i / objLength)`
     - **Time calculation**: Calls `CalculateTime(tick, dataList)`
     - **Note type check**: Converts note values (`01, 02, 03, 04, 05`) via `NoteTypeMapping` to `NoteType`
     - **Lane mapping**: Uses `LaneMapping` to map BMS channel to game lane
     - **OPEN/CLOSE notes**: Forced to lane 9

**Lane mapping:**
```text
BMS Channel -> Game Lane
16 -> 0
11 -> 1
12 -> 2
13 -> 3
14 -> 4
15 -> 5
18 -> 6
Note value 04/05 -> 9 (OPEN/CLOSE notes: only in processed channels)
```

**Note type mapping:**
```text
BMS Note Value -> NoteType
01 -> Normal (Normal note)
02 -> Long (Hold start)
03 -> HoldEnd (Hold end)
04 -> Open (Open note)
05 -> Close (Close note)
```

---

## Tick Calculation

**Location:** `BmsParser.ParseNoteData()`

```csharp
// Calculate tick: measure + position within measure (0.0 ~ 1.0)
var tick = (float)measure + ((float)(i / 2) / objLength);
```

**Explanation:**
- `measure`: Measure number (integer)
- `i`: Index in data string (read 2 chars at a time, so `i / 2` is the slot index)
- `objLength`: Total slots in measure (`data.Length / 2`)
- `tick`: Floating-point value in measure units
  - e.g., first slot of measure 1 = `1.0`
  - e.g., middle slot of measure 1 = `1.5`
  - e.g., last slot of measure 2 = `2.999...`

---

## Time Calculation Logic

**Location:** `BmsParser.CalculateTime()`

Core logic converting a BMS note position (`tick`) into actual time (seconds).

### Basic Concept

- In BMS, note position is expressed by `measure` and `position within measure`
- `tick = measure + (position within measure / measure length)`
- e.g., midpoint of measure 1 = `1.5` tick
- **1 measure = 4 beats** (4/4 time signature baseline)

### BPM Handling

```csharp
// Base BPM setting (#BPM header)
var bpm = float.Parse(value);
var freq = 60f / bpm; // Whole-note-based (not quarter note)
// freq = duration of 1 beat in seconds
```

**Important:** In this formula, `freq` is `60f / bpm` (1 beat / quarter note in seconds, multiplied by `4f` per measure).

### Time Calculation Algorithm

**1. When there is no BPM data:**
```csharp
if (dataList.Count == 0)
{
    return tick * 0.4f; // Default time calculation (1 measure = 4 beats)
}
```

**2. When there are no BPM changes:**
```csharp
var data = dataList.FindAll(d => d.Tick < tick);
if (data.Count == 0)
{
    // Use the first BPM if there are no BPM changes
    var firstBpm = dataList[0];
    time = tick * 4f * firstBpm.Freq; // 1 measure = 4 beats
    return time;
}
```

**3. When there are BPM changes:**

The baseline implementation uses the following loop:

```csharp
// Find BPM changes earlier than current tick
var data = dataList.FindAll(d => d.Tick < tick);

// Traverse in reverse to accumulate time per BPM segment
for (var j = data.Count - 1; j >= 0; j--)
{
    var obj = data[j];
    var offset = 0f;
    var freq = obj.Freq;
    
    // Calculate offset from previous BPM change point
    if (j - 1 >= 0)
    {
        var prevObj = data[j - 1];
        offset = prevObj.Tick - obj.Tick;
    }
    
    // Last segment goes up to current tick
    else
    {
        offset = tick - obj.Tick;
    }
    
    // Convert offset to beat units to calculate time
    time += offset * 4f * freq;
}
```

**Concrete example (reference):**
```text
Base BPM: BASE_BPM (freq = 60/BASE_BPM)
Mid BPM: FAST_BPM (freq = 60/FAST_BPM)

If a note is at measure 3.5:
- Initial segment: accumulated time in base BPM segment
- Subsequent segment: accumulated time in changed BPM segment
- Total time: sum of each segment's time
```

**Note:** In this legacy baseline, BPM changes were only handled at measure granularity; BPM changes on note data channels (03, 04, 08) were not detected.

---

## Hold Note Length Calculation

**Location:** `BmsParser.CalculateHoldNoteLengths()`

After parsing completes, hold note lengths are computed.

### Normal Hold Notes (02-03 Pairs)

1. Group notes by lane
2. Sort chronologically
3. In each lane:
   - When a `02` (hold start) note is found
   - Find the next `03` (hold end) note in the same lane
   - `Length = endNote.Time - note.Time`
   - Store in `note.Length`
   - `03` notes are removed afterward

**Important:** `09` notes are not treated as holds. Only `02-03` pairs are processed as holds.

### Event Hold Notes (04-05 Pairs)

1. Processed only on lane 9 (all OPEN/CLOSE notes use lane 9)
2. When a `04` (OPEN) note is found
3. Find the next `05` (CLOSE) note in the same lane
4. `Length = closeNote.Time - openNote.Time`
5. Store in `openNote.Length`
6. `05` notes are removed afterward

### Removing End Notes

```csharp
// Remove HoldEnd and Close notes after length calculation (so they are not displayed in-game)
notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
```

Hold end notes (`03`, `05`) are used only for calculating length and are not displayed in the actual game.

---

## Saving Parsed Results

**Location:** `sxtg2-mod/Main/Main.BmsBootstrap.cs` → `ScanAndParseBmsFiles()`, `sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs` → `ParseAndInjectBms(...)`

```csharp
// Store parsed notes for custom chart injection
sxtg2.Processors.CustomChartInjector.SetParsedBmsNotes(parsedNotes);
```

The parsed note list is stored in `CustomChartInjector` and later injected into the game's `SXGTData`.

**`ParsedNote` structure:**
```csharp
public class ParsedNote
{
    public float Time { get; set; }        // Time (seconds)
    public int Lane { get; set; }          // Game lane (0-6, 9)
    public NoteType NoteType { get; set; } // Note type
    public float Length { get; set; }      // Hold note length (seconds)
    public string OriginalNoteValue { get; set; } // Original note value (01, 02, 03, etc.)
}
```

---

## Current Implementation Limitations

*(Historical limitations prior to v1.5.0/v1.6.0)*

### 1. No BPM Change Channel Support
- Channels 03, 04, 08 (BPM change channels) were not detected
- Only parsed `#BPMXX` in headers, using only base BPM in practice
- Did not support per-measure BPM changes

### 2. Single BMS File Used
- At startup (`Main.ScanAndParseBmsFiles`), the **first discovered BMS** is set as the "default chart".
- However, in actual play, the `TextHook/ManagerPlayHook` path can **re-locate/re-parse and overwrite with a track-based BMS**.
  - So it is not "always only the first file", and **ultimately changes based on the track selected when entering play**.

### 3. Limited Scan Scope
- Initial scan searches only `hwa` root + 1-level album folders with `TopDirectoryOnly` (non-recursive).
- TrackId-based search (`TextHook`) can search more broadly in a separate way, still prioritizing exact filename (`trackId.*`) + fallback.

### 4. Unsupported BMS Extensions
- STOP channels, BGA channels, etc. were not processed
- Only note channels were processed

### 5. File Encoding
- No special encoding detection in early builds (later builds enforce explicit UTF-8)
- UTF-8 or Shift-JIS recommended
- Korean filenames or comments could cause encoding issues in older builds

---

## Related Documents

- [GAME_LOGIC.md](GAME_LOGIC.md): Game logic analysis and note creation process
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md): Implementation details and hooking process
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): Comprehensive reference document
