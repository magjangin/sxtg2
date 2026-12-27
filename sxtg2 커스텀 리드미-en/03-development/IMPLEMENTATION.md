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
6. [BGA/BGM Replacement Implementation](IMPLEMENTATION_PART2.md#bgabgm-replacement-implementation)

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

---

## Continued in Part 2

- [IMPLEMENTATION_PART2.md](IMPLEMENTATION_PART2.md)
