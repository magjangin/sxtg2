[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](LANE_EXTRACTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/LANE_EXTRACTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/LANE_EXTRACTION.md)

> This is a translation of the Korean document.

# Per-Lane Extraction (`laneData`) Details - sxtg2

This document explains the logic for **extracting, analyzing, and removing notes per lane (0–9)** from `SXGTData.laneData` directly in code terms. *(Historical reference covering `NoteDataExtractor` and `SXGTDataHook`, which were later refactored/consolidated.)*

---

## Table of Contents
1. [What is `laneData`?](#1-what-is-lanedata)
2. [Per-Lane Access — Common Reflection Pattern](#2-per-lane-access--common-reflection-pattern)
3. [Per-Lane "Extraction" (Read/Analyze) — `NoteDataExtractor`](#3-per-lane-extraction-readanalyze--notedataextractor)
4. [Per-Lane "Type Extraction" (Actual Type/Constructor Cache) — `SXGTDataHook`](LANE_EXTRACTION_PART2.md#4-per-lane-type-extraction-actual-typeconstructor-cache--sxgtdatahook)
5. [Per-Lane "Removal" (`Clear`/`RemoveAt`) — `SXGTDataHook.ClearAllNotes`](LANE_EXTRACTION_PART2.md#5-per-lane-removal-clearremoveat--sxgtdatahookclearallnotes)
6. [Why Is the Lane Range 0–9?](LANE_EXTRACTION_PART2.md#6-why-is-the-lane-range-09)
7. [Debugging Checklist](LANE_EXTRACTION_PART3.md#7-debugging-checklist)
8. [Performance Optimization Tips](LANE_EXTRACTION_PART3.md#8-performance-optimization-tips)
9. [Summary](LANE_EXTRACTION_PART3.md#9-summary)

---

## 1) What is `laneData`?

### Structure Overview

The `laneData` field inside `SXGTData` is the core data structure that **categorizes and stores all game notes by lane**.

**Type**: `Dictionary<int, List<NoteType>>`
- **Key (`int`)**: Lane number (0–9, 10 lanes total)
- **Value (`List`)**: List of all note objects placed in that lane

### Visual Representation

```text
laneData
├─ [0] -> List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] -> List<Note> { ShortNote(200ms), ... }
├─ [2] -> List<Note> { ... }
├─ ...
└─ [9] -> List<Note> { ... }
```

### Key Points

1. **Type Polymorphism**
   - The declared list element type is the base type (`Note`)
   - Actual instances are **derived types** such as `ShortNote`, `HoldNote`
   - Therefore, check the real type at runtime with `note.GetType()`

2. **Lane Number Meaning**
   - 0–9: Physical lane positions in the game
   - Each lane has an independent note sequence
   - In BMS, `y` in `#xxx1y` corresponds to a lane number

3. **Chronological Ordering**
   - Notes within each lane are generally sorted ascending by `timing`
   - Since this is not guaranteed in all cases, sort explicitly when needed

---

## 2) Per-Lane Access — Common Reflection Pattern

### Why Is Reflection Needed?

Game code may be obfuscated or differ across builds, so exact type/field names cannot be bound statically. Dynamic access via **runtime Reflection** is essential.

### Common Access Pattern (Step-by-Step)

```csharp
// Step 1: Obtain laneData field
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: Get actual laneData object (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: Find Dictionary's indexer property (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: Get note list for a specific lane
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

### Step-by-Step Breakdown

| Step | Purpose | Caveat |
|------|---------|--------|
| 1 | Obtain `laneData` field metadata | Field name may be obfuscated |
| 2 | Extract actual Dictionary object from instance | `null` check required |
| 3 | Access Dictionary `[]` operator | `Item` property is C#'s internal indexer implementation |
| 4 | Look up List by lane number | May throw if lane key is absent |

### Usage Locations

This pattern is used repeatedly across the project (historically):

| File | Method | Purpose |
|------|--------|---------|
| `Helpers/Finders/NoteDataFinder.cs` | `GetLaneNotes(...)` | Query note list for a specific lane |
| `NoteDataExtractor.cs` | `ExtractNoteData(...)` | Iterate all lanes and extract note info |
| `SXGTDataHook.cs` | `ClearAllNotes(...)` | Iterate all lanes, clear notes, and cache types |

### Why Not Access Directly?

```csharp
// ❌ Impossible (type names obfuscated / unknown at compile time)
var laneData = sxgtData.laneData;
var notes = laneData[0];

// ✅ Possible (runtime Reflection)
var noteList = itemProp.GetValue(laneData, new object[] { 0 });
```

---

## 3) Per-Lane "Extraction" (Read/Analyze) — `NoteDataExtractor`

**File**: `sxtg2-mod/Processors/NoteDataExtractor.cs` *(removed in cleanup)*

### Purpose

Iterates over notes in all lanes **without modifying** original `laneData`, extracting only needed fields into analysis data.

### Target Fields

Extracts the following fields from each note:

| Field Name | Type | Meaning |
|------------|------|---------|
| `timing` | float/double | Note timing |
| `nType` | int/enum | Note type (Short=0, Hold=1, etc.) |
| `nColor` | int/enum | Note color / lane info |

### Execution Flow (Based on Code)

```csharp
// File: sxtg2-mod/Processors/NoteDataExtractor.cs
public static List<NoteInfo> ExtractNoteData(object laneData, Type noteDataType)
{
    var notes = new List<NoteInfo>();
    
    try
    {
        if (laneData == null || noteDataType == null)
            return notes;

        // 1. Get Item property from laneData
        var laneDataType = laneData.GetType();
        var itemProp = laneDataType.GetProperty("Item");

        // 2. Extract notes from each lane (0~9)
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 3. Get lane's note list
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList != null)
                {
                    // 4. Check note count via Count property
                    var countProperty = noteList.GetType().GetProperty("Count");
                    if (countProperty != null)
                    {
                        var count = (int)countProperty.GetValue(noteList);
                        
                        // 5. Access each note via Item[index]
                        for (int i = 0; i < count; i++)
                        {
                            var itemProperty = noteList.GetType().GetProperty("Item");
                            if (itemProperty != null)
                            {
                                // 6. Get individual note object
                                var note = itemProperty.GetValue(noteList, new object[] { i });
                                if (note != null)
                                {
                                    // 7. Extract note field values (call ExtractNoteInfo)
                                    var noteInfo = ExtractNoteInfo(note, noteDataType, lane);
                                    if (noteInfo != null)
                                    {
                                        notes.Add(noteInfo);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore per-lane extraction failure
            }
        }
    }
    catch (Exception ex)
    {
        MelonLogger.Warning($"[NoteDataExtractor] Note extraction failed: {ex.Message}");
    }

    return notes;
}

// Extract individual note info (helper method)
private static NoteInfo ExtractNoteInfo(object note, Type noteDataType, int lane)
{
    try
    {
        // Search both public and private fields using BindingFlags
        var timingField = noteDataType.GetField("timing", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nTypeField = noteDataType.GetField("nType", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nColorField = noteDataType.GetField("nColor", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        var timing = timingField != null ? (float)timingField.GetValue(note) : 0f;
        var nType = nTypeField != null ? nTypeField.GetValue(note) : null;
        var nColor = nColorField != null ? nColorField.GetValue(note) : null;

        return new NoteInfo
        {
            Timing = timing,
            Lane = lane,
            NoteType = nType,  // Actual code uses NoteType
            NoteColor = nColor // Actual code uses NoteColor
        };
    }
    catch
    {
        return null;
    }
}
```

### Key Characteristics (Actual Implementation)

1. **Parameter Difference**
   - Draft doc: `ExtractNoteData(object sxgtData, Type noteDataType)`
   - **Actual code**: `ExtractNoteData(object laneData, Type noteDataType)`
   - ⚠️ The first argument receives **`laneData` itself**, not `sxgtData`!

2. **Non-Destructive Read**
   - Does not modify original `laneData`
   - Allows analysis without affecting game logic

3. **Per-Lane Isolation**
   - Error in one lane does not block processing other lanes
   - Handled independently with `try-catch` (silently skipped without log spam)

4. **Type Mismatch Handling**
   - `noteDataType` parameter specifies which type to inspect for fields
   - If the wrong type is passed, fields are not found and defaults (`0` or `null`) are returned

5. **`BindingFlags` Usage**
   - `Public | NonPublic | Instance` accesses private fields too
   - Handles obfuscated fields

### Failure Cases and Solutions

| Symptom | Cause | Solution |
|---------|-------|----------|
| All `timing` values are 0 | `noteDataType` mismatch | Replace with actual note type (`note.GetType()`) |
| Only specific lanes fail | Lane is empty or null | Expected behavior (empty lanes skipped) |
| Has `Count` but `Item` access fails | Collection is not `List` | Use another access method (`GetEnumerator`, etc.) |

### Usage Example

```csharp
// ⚠️ Note: Must pass laneData object directly
// First extract laneData from sxgtData
var laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var laneData = laneDataField.GetValue(sxgtDataInstance);

// Call NoteDataExtractor
var extractedNotes = NoteDataExtractor.ExtractNoteData(laneData, actualNoteType);

// Check note count per lane
var laneNoteCounts = extractedNotes.GroupBy(n => n.Lane)
                                   .ToDictionary(g => g.Key, g => g.Count());

// Check timing range
if (extractedNotes.Count > 0)
{
    var timingRange = new {
        Min = extractedNotes.Min(n => n.Timing),
        Max = extractedNotes.Max(n => n.Timing)
    };
    
    // Breakdown by type (NoteType is object, so compare via ToString())
    MelonLogger.Msg($"Total extracted notes: {extractedNotes.Count}");
    MelonLogger.Msg($"Timing range: {timingRange.Min}ms ~ {timingRange.Max}ms");
}
```

---

---

## Continued in Part 2

- [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)
- [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)
