[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](GAME_LOGIC.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/GAME_LOGIC.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/GAME_LOGIC.md)

> This is a translation of the Korean document.

# Game Logic Analysis

This document analyzes the actual game logic of **Sixtar Gate: STARTRAIL**. It explains the real game type hierarchy, note creation process, type extraction method, execution timing, and more.

## Table of Contents

1. [Game Type Hierarchy](#game-type-hierarchy)
2. [`laneData` Structure](#lanedata-structure)
3. [Note Creation Process](#note-creation-process)
4. [Type Extraction Process](#type-extraction-process)
5. [Execution Timing](#execution-timing)
6. [Key Method Call Sequence](#key-method-call-sequence)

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

## Execution Timing

### BMS File Injection Timing

**✅ Right timing: When `"커스텀 차트"` text is detected in the PlayLoading scene**
```csharp
// Auto-detected in TextHook.TextSetterPrefix
private static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    // Handle only in Play/Loading scenes
    if (currentScene.Contains("Play") || currentScene.Contains("Loading"))
    {
        if (__0.Contains("커스텀 차트"))
        {
            // Find and inject BMS file based on Track ID
            LoadAndInjectBmsForTrack(trackId);
        }
    }
}
```

**Duplicate injection guard (in code):**
- `TextHook` keeps a `_bmsInjected` flag, limiting **BMS parsing/setup to once** even if `"커스텀 차트"` text is set multiple times in the same scene.
- `SceneDetector` resets this flag via `TextHook.ResetInjectionFlag()` on scene transitions.

### Original Note Removal Timing

**❌ Wrong timing: Immediately after `SXGTData` constructor**
```csharp
// Problem: notes are not fully initialized yet
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    ClearAllNotes(__instance);  // ❌ Too early!
}
```

**✅ Right timing: When `ManagerPlayHook` methods are called**
```csharp
// When ManagerPlayHook.set_bms is called
private static void SetBmsPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ Right timing
}

// When ManagerPlayHook.FetchBMSToModules is called
private static void FetchBMSToModulesPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ Right timing
}

// When ManagerPlayHook.GetPatternFromDir is called
private static void GetPatternFromDirPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ Right timing
}
```

### Thumbnail and Demo Injection Timing

**✅ Right timing: When track selection changes in MusicSelect scene**
```csharp
// ManagerMusicSelectHook.ChangeTrackCursorPostfix
private static void ChangeTrackCursorPostfix(object __instance, int delta)
{
    // Inject thumbnail and demo.ogg if it's a custom track
    InjectThumbnailAndDemo(__instance);
}
```

### Execution Order

```text
1. SXGTData constructor called
   └─ SXGTDataHook.SXGTDataConstructorPostfix
      └─ Store instance only (do not remove yet)

2. ManagerPlay.set_bms called
   └─ ManagerPlayHook.SetBmsPostfix
      ├─ (If custom track) Re-locate/re-parse BMS via TextHook.LoadAndInjectBmsForTrack(...)
      ├─ Attempt 1-time media replacement via BGAPlayerHook / BGMPlayerHook
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ Remove original notes (ClearAllNotes) + cache types/constructors
         ├─ Inject custom chart (InjectBmsNotesToLaneData)
         └─ Update totalNotes / totalNoteWithTicks
```

---

## Key Method Call Sequence

### MusicSelect Scene → Track Injection

```text
1. MusicSelect scene loads
   ↓
2. SceneDetector.OnSceneLoaded (detects scene change)
   └─ MusicSelectAnalyzer.AnalyzeMusicSelectScene (short delay)
      ├─ Find ManagerMusicSelect instance
      ├─ Copy first TrackData from trackDatas list
      ├─ TrackInfoParser.ParseTrackInfo() (parse txt file)
      │  ├─ Parse title
      │  ├─ Parse artist
      │  └─ Parse difficulties
      ├─ Set TrackData fields
      │  ├─ Set DisplayName (SetValue on instance field `DisplayName`, `TrackDataAnalyzer.Inject`)
      │  ├─ Set Artist
      │  └─ Set Level / Level_LITE arrays
      └─ Add to trackDatas list
   ↓
3. Track selection changed (ManagerMusicSelectHook.ChangeTrackCursorPostfix)
   ├─ Check currently selected track
   └─ Inject thumbnail if custom track
   ↓
4. PlayPreview called (game internal)
   └─ ManagerMusicSelectHook.PlayPreviewPrefix (hook)
      ├─ Verify custom track
      ├─ Block original preview playback (return false)
      └─ Play custom music
         ├─ Find and mute BGM source
         ├─ Find music file in album folder
         │  ├─ Priority 1: demo.ogg, demo.mp3, demo.wav
         │  └─ Priority 2: music.ogg, music.mp3, music.wav
         └─ Async load and play via coroutine
```

### Game Start → Note Creation

```text
4. PlayLoading scene
   ↓
5. TextHook.TextSetterPrefix (detects text assignment)
   └─ When "커스텀 차트" text is detected
      ├─ Get ManagerMusicSelect.currentSelectedTrack.ID
      ├─ Find BMS file in hwa folder (by Track ID)
      ├─ Call BmsParser.ParseBmsFile()
      └─ Set CustomChartInjector.SetParsedBmsNotes()
   ↓
6. ManagerPlay.FetchBMSToModules() or GetPatternFromDir()
   ↓
7. SXGTReader.ReadBMSFile()
   ↓
8. SXGTData constructor called
   ├─ Initialize laneData
   ├─ Add original notes
   └─ SXGTDataHook.SXGTDataConstructorPostfix (hook)
      └─ Store instance (do not remove)
   ↓
9. ManagerPlay.set_bms(SXGTData)
   └─ ManagerPlayHook.SetBmsPostfix (hook)
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ Remove original notes
         │  ├─ Extract actual types from laneData
         │  └─ Store ShortNote/HoldNote types
         └─ Inject custom chart
            ├─ Create notes per type
            │  ├─ ShortNote: use GetShortNoteType()
            │  └─ HoldNote: use GetHoldNoteType()
            └─ Add to laneData
```

### Detailed Note Creation Flow

```text
CreateGameNote(parsedNote, noteDataType)
├─ Check note type (Normal vs Long/Open)
├─ Choose type
│  ├─ Normal -> ShortNote type
│  └─ Long/Open -> HoldNote type
├─ Find constructor
│  ├─ Hold note: prefer constructor accepting duration/tickTime
│  └─ Normal note: basic constructor
├─ Invoke constructor
│  ├─ ShortNote: (timing, targetLane)
│  └─ HoldNote: (timing, nType, nColor, targetLane, duration) or (timing, targetLane)
├─ Set fields
│  ├─ nType, nColor
│  └─ Hold note: duration, tickTime, tickLength, tickJudge, etc.
└─ Return
```

---

## Key Takeaways

### 1. Type Structure
- **Base type**: `RhythmGame.Note`
- **Derived types**: `RhythmGame.ShortNote`, `RhythmGame.HoldNote`
- **`laneData`**: `Dictionary<int, List<Note>>` (uses base type)

### 2. Type Extraction
- **Timing**: After `SXGTData` constructor, before removing original notes
- **Method**: Check actual type with `note.GetType()`
- **Storage**: Cached per type in static variables

### 3. Note Creation
- **Normal notes**: Use `ShortNote` type
- **Hold notes**: Use `HoldNote` type
- **Constructors**: Pass `duration` or `tickTime` to hold note constructor

### 3-1. Note Color Rules (in Code)
- Lane 9 (OPEN/CLOSE) → `OPEN`
- Lanes 4, 5 → `RED`
- Others → `BLUE`

### 4. Execution Timing
- **Original note removal**: When `ManagerPlayHook` methods are called
- **Custom chart injection**: Immediately after original note removal

### 4-1. Score / Song-End Count Update (Current Code)
- `CustomChartInjector` counts injected notes.
- Updates `SXGTData.totalNotes` and `totalNoteWithTicks`.
- Direct `MaxScore` / `targetBestScore` adjustments are not used.

> Note: `NumberInterpolatorHook` is disabled/removed in the current codebase.

### 5. `tickTime` Generation Rules
- First tick: `timing + 0.188s`
- Interval: `0.094s`
- Last tick: before `timing + duration`

### 6. BGA/BGM Synchronization (Current Code)
- After replacement, `BGABGMSyncHook` measures the BGA/BGM time difference on a short internal interval and applies Soft Sync (speed adjustment) or Hard Sync (forced seek) based on the drift threshold.

---

## Tech Stack and DLL References

### Project Settings

- **Target Framework**: .NET Framework 4.7.2
- **Project File**: `sxtg2-mod/sxtg2.csproj`

### Assembly Attributes

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**Location**: `sxtg2-mod/Main/` (entry: `Main.cs`)

### DLL References

#### MelonLoader Related
- **MelonLoader.dll**: MelonLoader framework
  - Path: `{Game Install Folder}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: Harmony patching library
  - Path: `{Game Install Folder}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine Related
All Unity DLLs are located under `{Game Install Folder}\Sixtar Gate STARTRAIL_Data\Managed\`:

- **UnityEngine.dll**: Unity Engine core
- **UnityEngine.CoreModule.dll**: Unity Core module
- **UnityEngine.AudioModule.dll**: Audio module
- **UnityEngine.VideoModule.dll**: Video module
- **UnityEngine.UnityWebRequestModule.dll**: Web request module
- **UnityEngine.UnityWebRequestAudioModule.dll**: Audio web request module
- **UnityEngine.UnityWebRequestTextureModule.dll**: Texture web request module
- **UnityEngine.InputLegacyModule.dll**: Input module
- **UnityEngine.ImageConversionModule.dll**: Image conversion module
- **UnityEngine.UI.dll**: Unity UI module

**Project file reference**: `sxtg2-mod/sxtg2.csproj`

---

## Related Documents

- [BMS_PARSING.md](BMS_PARSING.md): BMS file parsing details
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md): Implementation details and hooking process
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): Comprehensive reference document
