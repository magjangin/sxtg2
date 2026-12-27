[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](GAME_LOGIC.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/GAME_LOGIC.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/GAME_LOGIC.md)

> This is a translation of the Korean document.

# Game Logic Analysis

This document analyzes the actual game logic of **Sixtar Gate: STARTRAIL**. It explains the real game type hierarchy, note creation process, type extraction method, execution timing, and more.

## Table of Contents

1. [Game Type Hierarchy](#game-type-hierarchy)
2. [`laneData` Structure](#lanedata-structure)
3. [Note Creation Process](#note-creation-process)
4. [Type Extraction Process](#type-extraction-process)
5. [Execution Timing](GAME_LOGIC_PART2.md#execution-timing)
6. [Key Method Call Sequence](GAME_LOGIC_PART2.md#key-method-call-sequence)

---

## Game Type Hierarchy

### `Note` Type Hierarchy

The game uses the following note type hierarchy:

```text
RhythmGame.Note (base class)
├── RhythmGame.ShortNote (normal note)
└── RhythmGame.HoldNote (hold note)
```

### `ShortNote` Class

**Purpose**: Normal note (BMS value `01`)

**Key fields**:
- `timing` (`float`): Note timing (seconds)
- `nType` (`NoteType`): `SHORT`
- `nColor` (`NoteColor`): `BLUE` or `RED`  
  - **Code rule**: Lanes 4, 5 → `RED`, others → `BLUE`
- `targetLane` (`int`): Lane number (0–9)
- `referObject` (`GameObject`): Referenced game object
- `luckyScore` (`int`): Lucky score
- `nAction` (`NoteAction`): Note action

**Constructor**:
- `ShortNote(float timing, int targetLane)`: Basic constructor
- Sets `nType` and `nColor` fields after construction

### `HoldNote` Class

**Purpose**: Hold note (BMS values `02-03`, `04-05`)

**Key fields**:
- `timing` (`float`): Note timing (seconds)
- `nType` (`NoteType`): `HOLD`
- `nColor` (`NoteColor`): `BLUE`, `RED`, or `OPEN`  
  - **Code rule**:
    - OPEN/CLOSE (lane 9) → `OPEN`
    - Lanes 4, 5 → `RED`
    - Others → `BLUE`
- `targetLane` (`int`): Lane number (0–9)
- `duration` (`float`): Hold duration (seconds) ⭐ **Important**
- `tickTime` (`float[]`): Tick timing array ⭐ **Important**
- `tickLength` (`int`): Tick count
- `tickJudge` (`bool[]`): Tick judgment array
- `isFinished` (`bool`): Completion flag
- `isHeadJudged` (`bool`): Head judged flag
- `elapsedTick` (`int`): Elapsed tick count
- `referObject` (`GameObject`): Referenced game object
- `luckyScore` (`int`): Lucky score
- `nAction` (`NoteAction`): Note action

**Constructor options**:
1. `HoldNote(float timing, int targetLane)` + field assignment
2. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float duration)`
3. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float[] tickTime)`

**Important**: When creating a hold note, you must **pass `duration` or `tickTime` to the constructor**!

---

## `laneData` Structure

### Type Definition

```csharp
laneData: Dictionary<int, List<RhythmGame.Note>>
```

- **Key**: Lane number (0–9)
- **Value**: List of notes in that lane
- **Generic type**: `List<Note>` (base type)

### Type Compatibility

**Important**: Derived types (`ShortNote`, `HoldNote`) can be added to `List<Note>`!

```csharp
// Valid: derived types upcast automatically to base type
List<Note> noteList = ...;
noteList.Add(new ShortNote(...));  // ✅ Valid
noteList.Add(new HoldNote(...));    // ✅ Valid
```

### Checking Actual Runtime Type

To inspect the real note type in `laneData`:

```csharp
var noteList = laneData[0];  // List<Note>
var firstNote = noteList[0];
var actualType = firstNote.GetType();  // Actual type: ShortNote or HoldNote
```

---

## Note Creation Process

### Creating `ShortNote`

**Step 1: Call constructor**
```csharp
var note = new ShortNote(timing, targetLane);
```

**Step 2: Set fields**
```csharp
note.nType = NoteType.SHORT;
note.nColor = NoteColor.BLUE;  // or RED
```

**Note (code-based color rules):**
- Lanes 4, 5 → `RED`
- Lane 9 (OPEN/CLOSE) → `OPEN` (`HoldNote`)
- Others → `BLUE`

**Step 3: Add to `laneData`**
```csharp
laneData[lane].Add(note);
```

### Creating `HoldNote`

**Method 1: Pass `duration` to constructor (recommended)**
```csharp
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, duration);
// tickTime is generated automatically inside the constructor
```

**Method 2: Pass `tickTime` to constructor**
```csharp
var tickTimeArray = GenerateTickTimeArray(timing, duration);
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, tickTimeArray);
```

**Method 3: Basic constructor + field assignment**
```csharp
var note = new HoldNote(timing, targetLane);
note.nType = NoteType.HOLD;
note.nColor = NoteColor.BLUE;
note.duration = duration;
note.tickTime = GenerateTickTimeArray(timing, duration);
note.tickLength = note.tickTime.Length;
note.tickJudge = new bool[note.tickLength];
note.isFinished = false;
note.isHeadJudged = false;
note.elapsedTick = 0;
```

### Generating `tickTime` Array

**Rules**:
- First tick start: `timing + 0.188s`
- Tick interval: `0.094s`
- Last tick: before `timing + duration`

**Example**:
```text
timing = 91.500s
duration = 1.500s

First tick: 91.688s (91.500 + 0.188)
Tick interval: 0.094s
Ticks: 91.688, 91.782, 91.876, ..., 92.813
Last tick: 92.813s (before 91.500 + 1.500 = 93.000)
```

---

## Type Extraction Process

### Extracting Actual Types from `laneData`

**Step 1: Access during `SXGTData` constructor call**
```csharp
// Hook SXGTData constructor
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    var laneData = __instance.laneData;
    // At this point laneData contains original notes
}
```

**Step 2: Inspect notes in each lane**
```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = laneData[lane];
    for (int i = 0; i < noteList.Count; i++)
    {
        var note = noteList[i];
        var actualType = note.GetType();  // Extract actual type
        
        // Store per type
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

**Step 3: Find constructors per type**
```csharp
// ShortNote constructors
var shortNoteConstructors = _shortNoteType.GetConstructors();

// HoldNote constructors
var holdNoteConstructors = _holdNoteType.GetConstructors();
```

### Creating Notes by Type

**Normal note (`Normal`) → `ShortNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

**Hold note (`Long`, `Open`) → `HoldNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

---

---

## Continued in Part 2

- [GAME_LOGIC_PART2.md](GAME_LOGIC_PART2.md)
