[한국어](../../sxtg2%20커스텀%20리드미/03-development/IMPLEMENTATION.md) · [English](IMPLEMENTATION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/IMPLEMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/IMPLEMENTATION.md)

> This is a translation of the Korean document.

# Implementation Details

This document explains the implementation details and hooking flow of the **`sxtg2` mod (current solution/build target)**.

## Table of Contents

1. [Hooking Strategy](#hooking-strategy)
2. [Type Extraction Implementation](#type-extraction-implementation)
3. [Note Injection Implementation](#note-injection-implementation)
4. [Constructor Invocation Implementation](#constructor-invocation-implementation)
5. [Field Assignment Implementation](#field-assignment-implementation)
6. [BGA/BGM Replacement Implementation](#bgabgm-replacement-implementation)

---

## Hooking Strategy

### Using Harmony Patches

The mod uses the Harmony library to hook game methods.

**Initialization pattern:**
```csharp
public static void Initialize()
{
    if (_isInitialized) return;
    
    var harmony = new Harmony("sxtg2.HookName");
    var targetType = TypeFinderHelper.FindType("TargetType");
    var targetMethod = targetType.GetMethod("TargetMethod");
    var postfix = new HarmonyMethod(typeof(HookClass).GetMethod("PostfixMethod"));
    
    harmony.Patch(targetMethod, postfix: postfix);
    _isInitialized = true;
}
```

### Key Hook Points

1. **`SXGTData` constructor**
   - Purpose: Store the `SXGTData` instance
   - Location: `SXGTDataHook.SXGTDataConstructorPostfix`
   - Behavior: Stores instance only; actual processing runs later

2. **`ManagerPlay` methods**
   - `set_bms`: When chart data is set
   - `FetchBMSToModules`: When BMS file is loaded
   - `GetPatternFromDir`: When pattern is loaded
   - Location: `ManagerPlayHook`
   - Behavior: Triggers original note removal and custom chart injection

3. **Text setters (`UnityEngine.UI.Text`, `TMPro.TextMeshProUGUI`)**
   - Purpose: Detect `"커스텀 차트"` text and auto-inject BMS
   - Location: `TextHook.TextSetterPrefix`
   - Behavior: Automatically loads and injects BMS file when `"커스텀 차트"` is detected in PlayLoading scene

4. **`ManagerMusicSelect` methods**
   - `ChangeTrackCursor`: When track selection changes
   - `ChangeLevelCursor`: When difficulty selection changes
   - Location: `ManagerMusicSelectHook`
   - Behavior: Injects thumbnail and `demo.ogg` when a custom track is selected

5. **Scene load events**
   - Purpose: Detect scene changes and trigger automatic analysis
   - Location: `SceneDetector.OnSceneLoaded`
   - Behavior: Automatically analyzes and injects `TrackData` when `MusicSelect` loads

---

## Type Extraction Implementation

### Extracting Actual Types from `laneData`

**Location:** `SXGTDataHook.ClearAllNotes()`

**Steps:**

1. **Access `laneData`**
   ```csharp
   var laneDataField = sxgtDataType.GetField("laneData", ...);
   var laneData = laneDataField.GetValue(sxgtDataInstance);
   ```

2. **Inspect notes in each lane**
   ```csharp
   for (int lane = 0; lane <= 9; lane++)
   {
       var noteList = itemProp.GetValue(laneData, new object[] { lane });
       var itemProperty = noteList.GetType().GetProperty("Item");
       
       for (int i = 0; i < beforeCount; i++)
       {
           var note = itemProperty.GetValue(noteList, new object[] { i });
           var actualType = note.GetType();  // Extract actual type
           
           // Save per type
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

3. **Store types**
   ```csharp
   private static Type _shortNoteType = null;
   private static Type _holdNoteType = null;
   ```

4. **Type accessor methods**
   ```csharp
   public static Type GetShortNoteType()
   {
       return _shortNoteType ?? _actualNoteType;
   }
   
   public static Type GetHoldNoteType()
   {
       return _holdNoteType ?? _actualNoteType;
   }
   ```

---

## Note Injection Implementation

### Injection Process

**Location:** `CustomChartInjector.InjectBmsNotesToLaneData()`

**Step 1: Verify actual note type**
```csharp
// Use actual note type extracted from laneData
var actualNoteType = Hooks.SXGT.SXGTDataHook.GetActualNoteType();
if (actualNoteType != null)
{
    noteDataType = actualNoteType;
}

// **Optimization (2025.12)**: 
// Cache Enum types and values (SHORT, HOLD, RED, etc.) in NoteFactory to avoid repeated Reflection (Assembly.GetTypes).
CustomChartInjector.CacheEnums(actualNoteType);
```

**Step 2: Verify actual generic type of `laneData`**
```csharp
var noteList = itemProp.GetValue(laneData, new object[] { lane });
var noteListType = noteList.GetType();
Type actualListElementType = null;

if (noteListType.IsGenericType)
{
    var genericArgs = noteListType.GetGenericArguments();
    if (genericArgs.Length > 0)
    {
        actualListElementType = genericArgs[0];  // T of List<T>
    }
}
```

**Step 3: Create and add notes**
```csharp
foreach (var parsedNote in notes)
{
    // Create appropriate type depending on note type
    var gameNote = CreateGameNote(parsedNote, noteDataType);
    
    // Add to laneData (automatically upcast)
    addMethod.Invoke(noteList, new object[] { gameNote });
}
```

---

## Constructor Invocation Implementation

### Finding Constructors by Type

**Location:** `CustomChartInjector.CreateGameNote()`

**Step 1: Check note type**
```csharp
bool isHoldNote = parsedNote.NoteType == BmsParser.NoteType.Long || 
                 parsedNote.NoteType == BmsParser.NoteType.Open;
```

**Step 2: Choose appropriate type**
```csharp
Type actualNoteType = noteDataType;
if (isHoldNote)
{
    var holdNoteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
    if (holdNoteType != null)
    {
        actualNoteType = holdNoteType;
    }
}
else
{
    var shortNoteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
    if (shortNoteType != null)
    {
        actualNoteType = shortNoteType;
    }
}
```

**Step 3: Prefer HoldNote constructor**
```csharp
if (isHoldNote && parsedNote.Length > 0f)
{
    var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
    
    // Find constructor accepting duration or tickTime
    var holdCtor = constructors.FirstOrDefault(c =>
    {
        var parameters = c.GetParameters();
        if (parameters.Length >= 5)
        {
            var lastParam = parameters[parameters.Length - 1];
            return lastParam.ParameterType == typeof(float) || 
                   lastParam.ParameterType == typeof(float[]);
        }
        return false;
    });
    
    if (holdCtor != null)
    {
        // Pass duration or tickTime to constructor
        var parameters = holdCtor.GetParameters();
        var paramValues = new List<object> { parsedNote.Time, nTypeValue, nColorValue, parsedNote.Lane };
        
        var lastParam = parameters[parameters.Length - 1];
        if (lastParam.ParameterType == typeof(float))
        {
            paramValues.Add(parsedNote.Length);  // pass duration
        }
        else if (lastParam.ParameterType == typeof(float[]))
        {
            paramValues.Add(tickTimeArray);  // pass tickTime
        }
        
        noteInstance = holdCtor.Invoke(paramValues.ToArray());
    }
}
```

**Step 4: Fall back to basic constructor**
```csharp
// Use basic constructor if no hold note constructor was found
if (noteInstance == null)
{
    var ctor2 = constructors.FirstOrDefault(c => c.GetParameters().Length == 2);
    if (ctor2 != null)
    {
        noteInstance = ctor2.Invoke(new object[] { parsedNote.Time, parsedNote.Lane });
    }
}
```

---

## Field Assignment Implementation

### Case-Insensitive Field Lookup

**Location:** `CustomChartInjector.FindFieldCaseInsensitive()`

```csharp
private static FieldInfo FindFieldCaseInsensitive(Type type, string fieldName)
{
    if (type == null || string.IsNullOrEmpty(fieldName))
        return null;

    // Try exact name first
    var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    if (field != null)
        return field;

    // Search case-insensitively
    var allFields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    return allFields.FirstOrDefault(f => 
        string.Equals(f.Name, fieldName, StringComparison.OrdinalIgnoreCase));
}
```

### Setting Fields

**Location:** `CustomChartInjector.SetNoteField()`

```csharp
private static void SetNoteField(object instance, Type type, string fieldName, object value)
{
    try
    {
        if (instance == null || type == null || value == null)
            return;

        // Find field case-insensitively
        var field = FindFieldCaseInsensitive(type, fieldName);
        if (field != null)
        {
            field.SetValue(instance, value);
        }
    }
    catch
    {
        // Ignore field assignment failure
    }
}
```

### Setting HoldNote Fields

```csharp
// duration
SetNoteField(noteInstance, actualNoteType, "duration", parsedNote.Length);

// tickTime array
var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
SetNoteField(noteInstance, actualNoteType, "tickTime", tickTimeArray);
SetNoteField(noteInstance, actualNoteType, "tickLength", tickTimeArray.Length);

// tickJudge array
var tickJudgeArray = new bool[tickTimeArray.Length];
SetNoteField(noteInstance, actualNoteType, "tickJudge", tickJudgeArray);

// state fields
SetNoteField(noteInstance, actualNoteType, "isFinished", false);
SetNoteField(noteInstance, actualNoteType, "isHeadJudged", false);
SetNoteField(noteInstance, actualNoteType, "elapsedTick", 0);
```

### Modifying `TrackData` Difficulty Fields (✅ Implemented)

**Location:** `TrackDataAnalyzer.SetDifficultyFields()`

**Purpose:**
- Reflect custom difficulties parsed from `track_info.txt` into the game's `TrackData` object
- Ensure proper difficulty display on the song select screen

**Steps:**

**Step 1: Parse difficulty info**
```csharp
// Parse track_info.txt in TrackInfoParser.cs
// e.g., "Difficulty: 7, 9, 11, 13" -> List<int> { 7, 9, 11, 13 }
private static List<int> ParseDifficulties(string value)
{
    var difficulties = new List<int>();
    var parts = value.Split(new[] { ',', '/' }, StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var part in parts)
    {
        string trimmed = part.Trim();
        if (int.TryParse(trimmed, out int difficulty))
        {
            difficulties.Add(difficulty);
        }
    }
    
    return difficulties;
}
```

**Step 2: Locate `TrackData` fields**
```csharp
// Find difficulty fields on TrackData via Reflection
// Primary target fields: Level, Level_LITE
string[] targetFieldNames = { "Level", "Level_LITE" };

foreach (var fieldName in targetFieldNames)
{
    FieldInfo field = trackDataType.GetField(fieldName, 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    
    if (field != null)
    {
        // Handle by field type
    }
}
```

**Step 3: Array type conversion and assignment**

Difficulty fields can have different element types:

```csharp
// A. String array (standard game format)
if (elementType == typeof(string))
{
    // Convert to 2-digit zero-padded strings: 7 -> "07", 11 -> "11"
    string[] difficultyArray = new string[parsedDifficulties.Count];
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray[i] = parsedDifficulties[i].ToString("D2");
    }
    
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  Difficulty array set: {field.Name} (String[]) = [{string.Join(", ", difficultyArray)}]");
}

// B. Numeric array (int[], byte[], short[], etc.)
else if (elementType == typeof(int) || elementType == typeof(byte) || elementType == typeof(short))
{
    Array difficultyArray = Array.CreateInstance(elementType, parsedDifficulties.Count);
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray.SetValue(Convert.ChangeType(parsedDifficulties[i], elementType), i);
    }
    
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  Difficulty array set: {field.Name} ({elementType.Name}[]) = [{string.Join(", ", parsedDifficulties)}]");
}
```

**Step 4: Handle additional difficulty fields**
```csharp
foreach (var field in fields)
{
    string fieldName = field.Name.ToLower();
    
    if ((fieldName.Contains("level") || fieldName.Contains("difficulty")) && 
        !targetFieldNames.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
    {
        // Apply same conversion logic
    }
}
```

**Execution timing:**
```text
// Automatically executed when MusicSelect scene loads
// SceneDetector -> MusicSelectAnalyzer -> TrackDataAnalyzer
// 1. Clone original TrackData in CloneAndModifyTrackData()
// 2. Modify difficulties in SetDifficultyFields()
// 3. Add modified TrackData back to TrackList
```

**Notes:**
- ⚠️ **Reference type semantics**: `TrackData` is a reference type, so modifying fields on the cloned object updates the list entry directly.
- ⚠️ **Array length**: Difficulty array length can differ from the original (e.g., 4 → 5).
- ⚠️ **Type safety**: `Convert.ChangeType()` supports various numeric types.
- ✅ **2-digit padding**: String arrays use `"07"`, `"09"` format compatible with game UI.

---

## BGA/BGM Replacement Implementation

### Play Startup Orchestration

**Location:** `CustomPlayStartupFlow.cs`

`OnPlaySceneStart(...)` in `ManagerPlayHook.PlayStart.cs` delegates the play startup sequence to `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)`:

1. Resolve currently selected custom track and album folder via `CustomPlayContext.TryResolveCurrentCustomTrack(...)`.
2. If vanilla track, clear selection state and pending `SXGTData` and exit.
3. If custom track, update current track state via `CustomTrackHelper.SetSelectedTrack(...)`.
4. Reload BMS right before play via `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)`.
5. Reset BGA/BGM replacement flags and pass `ManagerPlay.bgm` (if present) to `BGMPlayerHook`.
6. Call `BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)`.
7. Run `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`, during which `CustomChartInjector` updates `totalNotes` and `totalNoteWithTicks` from custom note counts.

### BGA Replacement

**Location:** `BGAPlayerHook.cs`

1. At startup (historically), `InitialMediaFileScanner.FindFirstBga(...)` scanned the first BGA in `hwa` root.
2. Play startup (`CustomPlayStartupFlow`) calls `ResetReplacementFlag()` to reset state.
3. `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` picks `*.mp4` from the current custom album folder.
4. `BgaVideoPlayerFinder.Find()` locates target `VideoPlayer` and sets:
   - `videoPlayer.url = "file://..."`
   - `videoPlayer.source = VideoSource.Url`
   - `videoPlayer.clip = null` (URL streaming)
5. On success, sets internal flag to prevent duplicate replacement.

**Synchronization (important):**
- After replacement, `BGABGMSyncHook.CheckAndSync()` in `Main.OnUpdate()` compares BGA/BGM playback times at a **short internal interval**.
- **Drift correction logic (Soft/Hard Sync)**:
  - **Small-to-medium drift**: **Soft Sync** adjusts `playbackSpeed` smoothly (avoids frame jumps).
  - **Large drift**: **Hard Sync** forces `time` to match (immediate sync).

### BGM Replacement

**Location:** `BGMPlayerHook.cs`

1. At startup (historically), `InitialMediaFileScanner.FindFirstBgm(...)` scanned the first BGM in `hwa` root.
2. Play startup (`CustomPlayStartupFlow`) calls `ResetReplacementFlag()` to reset state.
3. `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` picks an audio file from the current custom album folder (`*.ogg` → `*.mp3` → `*.wav`).
4. `BgmAudioSourceFinder.Find(_managerPlayBGM)` selects target `AudioSource` (prefers `ManagerPlay.bgm`, otherwise searches scene `AudioSource`s preferring playing/clip-holding sources).
5. `BGMPlayerHook.Playback.cs` coroutine loads and replaces asynchronously via `UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)`, then sets `audioSource.clip`, `loop`, and calls `Play()`.
6. Uses `_isLoading` flag during loading to prevent duplicate replacement.

## Text Hooking Implementation

### Detecting Text Assignment

**Location:** `TextHook.cs`

1. At startup, hooks the `text` property setter on `UnityEngine.UI.Text` and `TMPro.TextMeshProUGUI`.
2. Checks active scene when text is set.
3. Processes only in Play/Loading scenes (scene name contains `"Play"` or `"Loading"`).
4. Detects `"커스텀 차트"` text.
5. `FindCurrentTrackId()` retrieves the selected Track ID from `ManagerMusicSelect.currentSelectedTrack.ID`.
6. Calls `LoadAndInjectBmsForTrack()` (album folder by DisplayName → BMS lookup → `BmsParser.ParseBmsFile()` → `CustomChartInjector.SetParsedBmsNotes()`).

**Code example:**
```csharp
public static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    string currentScene = SceneManager.GetActiveScene().name;
    bool isPlayLoadingScene = currentScene.Contains("Play") || 
                             currentScene.Contains("Loading");
    
    if (isPlayLoadingScene && __0.Contains("커스텀 차트"))
    {
        string trackId = FindCurrentTrackId();
        LoadAndInjectBmsForTrack(trackId);
    }
    
    return true;
}
```

## Scene Detection Implementation

**Location:** `sxtg2-mod/Features/SceneDetector/`

1. Subscribes to `SceneManager.sceneLoaded` at startup.
2. Calls `OnSceneLoaded()` when a scene loads.
3. When `MusicSelect` is detected, calls `MusicSelectAnalyzer.AnalyzeMusicSelectScene()` after a short delay.
4. Periodically polls active scene as a fallback in case events fail to fire.

## Steam Update Blocking Implementation

### Steam Manifest Lock

**Location:** `SteamManifestLock.cs`

- **Purpose**: Prevent Steam from auto-updating the game and breaking mod compatibility.
- **Process**: Resolves `steamapps` above `Application.dataPath`, locates `appmanifest_1802720.acf`, and adds `FileAttributes.ReadOnly` if not already set.
- **Note**: To update manually later, clear the Read-Only attribute on the manifest file.

## `TrackData` Injection Implementation

**Location:** `TrackDataAnalyzer.cs` family

1. Clones the first `TrackData` in the `MusicSelect` scene via default constructor and copies all fields (including arrays and Dictionaries).
2. Parses `track_info.txt` via `TrackInfoParser.ParseTrackInfo()`.
3. Sets `DisplayName`, `Artist`, and difficulty fields.
4. Appends to `trackDatas`.

### `TrackData.DisplayName` (Field vs. Read)

- **Injection (write):** `ApplyTrackInfo()` in `sxtg2-mod/Features/TrackDataAnalyzer.Inject.cs` finds only the instance **field** `DisplayName` via `GetField` and calls `SetValue` (does not use a property setter). Verified at runtime on the target Sixtar Gate: STARTRAIL build.
- **Read:** `ReflectionHelper.GetFirstMemberValueSafe` tries **field first**, then **same-name property getter** for each candidate (`DisplayName`, `displayName`, `Title`).

**`txt` file format:**
```text
제목: <Song Title>
아티스트: <Artist Name>
난이도: 1,2,3
```
*(Korean labels `제목:`, `아티스트:`, `난이도:` or their English equivalents supported by `TrackInfoParser`.)*

## Thumbnail and Demo Injection Implementation

### Thumbnail Injection

**Location:** `ManagerMusicSelectHook.Thumbnail.cs`

1. Calls `ChangeTrackCursorPostfix()` on track selection change.
2. Confirms custom track (`CustomTrackHelper.IsCustomTrack()`).
3. `ThumbnailLoader.LoadThumbnail()` searches album folder (`thumb.png`, `thumbnail.png`, `jacket.png`, `{trackId}_thumb.png`, etc.), loads via `Texture2D.LoadImage()`, and creates a `Sprite`.
4. `FindFullsizeJacketImages()` selects `"Jacket Image"` components whose path contains `"Fullsize Jacket"`.
5. `ApplyThumbnailToImages()` assigns `targetImage.sprite = sprite`.

### Demo Music Injection

**Location:** `ManagerMusicSelectHook.Demo.cs` family

1. `ManagerMusicSelectHook.Demo.FileResolver.cs` finds `demo.*` in the custom album folder.
2. `ManagerMusicSelectHook.Demo.AudioSource.cs` locates the target `AudioSource`.
3. `ManagerMusicSelectHook.Demo.cs` loads via coroutine and plays it.
4. Preview side splits file selection, `AudioSource` lookup/mute, and async playback across `ManagerMusicSelectHook.Preview.FileResolver.cs`, `.Preview.AudioSources.cs`, and `.Preview.Audio.cs`.

---

## Key Code Locations

### Type Extraction
- `SXGTDataHook.ClearAllNotes()`: Extracts actual types from `laneData`
- `SXGTDataHook.GetShortNoteType()`: Returns `ShortNote` type
- `SXGTDataHook.GetHoldNoteType()`: Returns `HoldNote` type
- `SXGTDataHook.ExtractNoteDataTypeFromLaneData()`: Extracts `Note` type from `laneData`

### Note Creation
- `CustomChartInjector.CreateGameNote()`: High-level game note creation flow
- `CustomChartInjector.NoteConstructors.cs`: Short/Hold constructor selection and invocation
- `CustomChartInjector.NoteEnums.cs`: Caches game enum types/values
- `CustomChartInjector.FindFieldCaseInsensitive()`: Case-insensitive field lookup
- `CustomChartInjector.SetNoteField()`: Field assignment
- `CustomChartInjector.GenerateTickTimeArray()`: Generates `tickTime` array

### Hooking
- `SXGTDataHook.SXGTDataConstructorPostfix`: Hooks `SXGTData` constructor
- `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`: Executes original note removal and injection
- `ManagerPlayHook.SetBmsPostfix`: Hooks `set_bms`
- `ManagerPlayHook.FetchBMSToModulesPostfix`: Hooks `FetchBMSToModules`
- `ManagerPlayHook.GetPatternFromDirPostfix`: Hooks `GetPatternFromDir`

### Key File Groups
- **`SXGTDataHook.cs` family**: Core `SXGTData` constructor hook and chart injection trigger (`SXGTDataHook.NoteTypeExtraction.cs` extracts types; `CustomChartInjector` updates note counts).
- **`TrackDataAnalyzer.cs` family**: `TrackData` analysis, multi-album support, difficulty fields.
- **`BGMPlayerHook.cs` family**: Album-based BGM lookup and async `UnityWebRequest` loading.
- **`PauseMethodHelper.cs` family**: Sets custom thumbnail on `RG_PS_Pause.jacketImage` in `ManagerPlay.PauseGame()` Postfix; `SetEyecatchImage()` updates `"Eyecatch Image"` from album folder / `hwa` root.
- **`ManagerMusicSelectHook.Preview.cs` family**: Custom track preview playback (`demo`/`music` files).
- **`SteamManifestLock.cs`**: Sets Steam manifest file read-only to prevent auto-updates.

---

## Assembly Attributes

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**Location**: `sxtg2-mod/Main/` (entry: `Main.cs`)

## DLL References

### MelonLoader Related
- **MelonLoader.dll**: `{Game Install Folder}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: `{Game Install Folder}\MelonLoader\net35\0Harmony.dll`

### Unity Engine Related
All Unity DLLs are located under `{Game Install Folder}\Sixtar Gate STARTRAIL_Data\Managed\`:

- **UnityEngine.dll**
- **UnityEngine.CoreModule.dll**
- **UnityEngine.AudioModule.dll** (BGM replacement)
- **UnityEngine.VideoModule.dll** (BGA replacement)
- **UnityEngine.UnityWebRequestModule.dll**
- **UnityEngine.UnityWebRequestAudioModule.dll** (BGM streaming)
- **UnityEngine.UnityWebRequestTextureModule.dll** (thumbnail loading)
- **UnityEngine.InputLegacyModule.dll** (ESC key detection)
- **UnityEngine.ImageConversionModule.dll** (thumbnail loading)
- **UnityEngine.UI.dll** (text hooking)

**Project file**: `sxtg2-mod/sxtg2.csproj`

---

## Related Documents

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md): Game logic analysis and note creation process
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md): BMS file parsing details
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): Comprehensive reference document
