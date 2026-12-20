# Per-Lane Extraction (`laneData`) Details - sxtg2 (Part 2)

> [Back to main document](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)

## 4) Per-Lane "Type Extraction" (Actual Type/Constructor Cache) — `SXGTDataHook`

**File**: `sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs` *(consolidated into `GameplayHooks.cs`)*

### Why Is Type Extraction Needed?

Injecting custom notes requires:

1. **Exact note types**: Real classes for `ShortNote`, `HoldNote`, etc.
2. **Constructor signatures**: Constructor parameter layout for each type
3. **Field info**: Exact field names for `timing`, `lane`, `duration`, etc.

Because obfuscation/version differences hide this at compile time, we **sample real in-game note objects** at runtime.

### Type Extraction Strategy

```text
Notes in original chart
  -> Inspect actual runtime type (note.GetType())
  -> Inspect constructor parameters (GetConstructors())
  -> Cache info in static fields
  -> Reuse when creating custom notes
```

### Execution Flow (Based on Code)

```csharp
// ClearAllNotes method in SXGTDataHook.cs
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    try
    {
        MelonLogger.Msg("[SXGTDataHook] Starting original note removal");

        // 1. Obtain laneData field
        var laneDataField = sxgtDataType.GetField("laneData", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        if (laneDataField == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData field not found.");
            return;
        }

        var laneData = laneDataField.GetValue(sxgtDataInstance);
        if (laneData == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData is null.");
            return;
        }

        // 2. Obtain Dictionary Item property
        var itemProp = laneData.GetType().GetProperty("Item");
        if (itemProp == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData Item property not found.");
            return;
        }

        var stats = new NoteRemovalStats();

        // 3. Iterate lanes 0~9
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 4. Get note list for specific lane
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList == null) continue;

                // 5. Extract type info (before removal!)
                ExtractNoteTypesFromLane(noteList, lane, stats);

                // 6. Remove notes
                RemoveNotesFromLane(noteList, lane, stats);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SXGTDataHook] Lane {lane} failed: {ex.Message}");
            }
        }

        // 7. Log results
        MelonLogger.Msg($"[SXGTDataHook] Note removal complete: {stats.TotalRemoved} removed, " +
                       $"{stats.ClearedLanes} lanes cleared, " +
                       $"found note types: {string.Join(", ", stats.FoundNoteTypes)}");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"[SXGTDataHook] Note removal error: {ex.Message}");
    }
}
```

### Type Extraction Process

```csharp
// ExtractNoteTypesFromLane method
private static void ExtractNoteTypesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    var itemProperty = noteList.GetType().GetProperty("Item");
    if (itemProperty == null) return;

    MelonLogger.Msg("[SXGTDataHook] Starting note type extraction from laneData");

    for (int i = 0; i < beforeCount; i++)
    {
        // Optimization: stop once all needed types are found
        if (_shortNoteType != null && _holdNoteType != null)
        {
            break;
        }

        try
        {
            var note = itemProperty.GetValue(noteList, new object[] { i });
            if (note != null)
            {
                // Inspect actual note type
                var actualNoteType = note.GetType();
                stats.FoundNoteTypes.Add(actualNoteType.FullName);
                
                // Store type and find constructors
                StoreNoteTypeAndFindConstructors(actualNoteType);
                
                // Check if HoldNote
                if (IsHoldNote(note, actualNoteType))
                {
                    stats.HoldNoteCount++;
                }
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] Lane {lane} note {i} failed: {ex.Message}");
        }
    }
}

// StoreNoteTypeAndFindConstructors method
private static void StoreNoteTypeAndFindConstructors(Type actualNoteType)
{
    var typeName = actualNoteType.Name;
    
    // Detect ShortNote type (by name)
    if (typeName.Contains("ShortNote") || typeName.Contains("Short"))
    {
        if (_shortNoteType == null)
        {
            _shortNoteType = actualNoteType;
            _actualNoteType = actualNoteType; // Also set as default type
            
            // Find ShortNote constructor (timing, lane)
            _shortNoteConstructor = FindShortNoteConstructor(actualNoteType);
        }
    }
    // Detect HoldNote type
    else if (typeName.Contains("HoldNote") || typeName.Contains("Hold"))
    {
        if (_holdNoteType == null)
        {
            _holdNoteType = actualNoteType;
            
            // Find HoldNote constructors
            FindHoldNoteConstructors(actualNoteType);
        }
    }
    // Other note types
    else
    {
        // Store first discovered note type as default fallback
        if (_actualNoteType == null)
        {
            _actualNoteType = actualNoteType;
        }
    }
}
```

### Cached Information

| Variable | Type | Description | Example |
|----------|------|-------------|---------|
| `_actualNoteType` | `Type` | Base/default note type | `NoteData` or obfuscated name |
| `_shortNoteType` | `Type` | Short note type | `ShortNote` or obfuscated name |
| `_holdNoteType` | `Type` | Hold note type | `HoldNote` or obfuscated name |
| `_shortNoteConstructor` | `ConstructorInfo` | Short constructor | `ShortNote(float, int)` |
| `_holdNoteBasicConstructor` | `ConstructorInfo` | Hold basic constructor | `HoldNote(float, int)` |
| `_holdNoteDurationConstructor` | `ConstructorInfo` | Hold duration constructor | `HoldNote(float, int, int, int, float)` |
| `_holdNoteTickTimeConstructor` | `ConstructorInfo` | Hold tickTime constructor | `HoldNote(float, int, int, int, float[])` |

### Constructor Selection Logic

```csharp
private static void CacheHoldNoteConstructors(Type holdType)
{
    var constructors = holdType.GetConstructors();
    
    foreach (var ctor in constructors)
    {
        var parameters = ctor.GetParameters();
        
        // Distinguish by parameter count and type
        if (parameters.Length == 5)
        {
            var lastParamType = parameters[4].ParameterType;
            
            if (lastParamType == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, duration)
                _holdNoteDurationConstructor = ctor;
            }
            else if (lastParamType.IsArray && 
                     lastParamType.GetElementType() == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, tickTime[])
                _holdNoteTickTimeConstructor = ctor;
            }
        }
        else if (parameters.Length == 2)
        {
            // HoldNote(timing, lane) - basic constructor
            _holdNoteBasicConstructor = ctor;
        }
    }
}
```

### Why Type Extraction Matters

1. **Version Compatibility**
   - Automatically adapts if game updates rename types
   - Dynamic discovery without hardcoded type names

2. **Obfuscation Resilience**
   - Accurately obtains obfuscated class names at runtime
   - Can identify types structurally even if named `a`, `b`, `c`

3. **Correct Instantiation**
   - Creates notes of the exact type using cached constructors
   - Guarantees the exact object type expected by game code

### Type Extraction Failure Scenarios

| Situation | Outcome | Resolution |
|-----------|---------|------------|
| All lanes are empty | Type caching fails | Restart game and pick a song with notes |
| Missing specific type (e.g., Hold) | Constructor not cached for that type | Cannot inject Hold notes, Short only |
| Constructor signature changes | Instantiation fails due to param mismatch | Update constructor matching logic |

### Usage Example (in `CustomChartInjector`)

```csharp
// Create Short note using cached type info
if (_shortNoteConstructor != null)
{
    object shortNote = _shortNoteConstructor.Invoke(new object[] { 
        1000f,  // timing
        5       // lane
    });
    
    // Add to laneData[5]
    AddNoteToLane(sxgtData, 5, shortNote);
}

// Create Hold note using cached type info
if (_holdNoteDurationConstructor != null)
{
    object holdNote = _holdNoteDurationConstructor.Invoke(new object[] {
        2000f,  // timing
        1,      // nType (Hold)
        0,      // nColor
        3,      // lane
        500f    // duration
    });
    
    AddNoteToLane(sxgtData, 3, holdNote);
}
```

---

## 5) Per-Lane "Removal" (`Clear`/`RemoveAt`) — `SXGTDataHook.ClearAllNotes`

**File**: `sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs` *(consolidated into `GameplayHooks.cs`)*

### Purpose

**Completely removes** original notes to prepare a clean slate for custom note injection.

### Removal Strategy (2-Stage Safe Removal)

```csharp
// RemoveNotesFromLane method
private static void RemoveNotesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    // Stage 1: Attempt removal with Clear method
    var clearMethod = noteList.GetType().GetMethod("Clear");
    if (clearMethod != null)
    {
        clearMethod.Invoke(noteList, null);
        
        // Verify after removal
        int afterCount = (int)countProp.GetValue(noteList);

        if (afterCount == 0)
        {
            // Clear succeeded
            stats.TotalRemoved += beforeCount;
            stats.ClearedLanes++;
        }
        else
        {
            // Clear failed - fall back to RemoveAt
            MelonLogger.Warning($"[SXGTDataHook] Lane {lane}: Clear failed " +
                              $"({beforeCount} -> {afterCount}), attempting forced RemoveAt");
            ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
        }
    }
    else
    {
        // No Clear method - use RemoveAt directly
        ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
    }
}

// Stage 2: Forced removal using RemoveAt
private static void ForceRemoveNotesWithRemoveAt(object noteList, 
    PropertyInfo countProp, int beforeCount, NoteRemovalStats stats)
{
    var removeAtMethod = noteList.GetType().GetMethod("RemoveAt");
    if (removeAtMethod != null && countProp != null)
    {
        int currentCount = beforeCount;
        
        // ⚠️ Important: repeatedly remove index 0 (not from the back!)
        while (currentCount > 0)
        {
            removeAtMethod.Invoke(noteList, new object[] { 0 });
            currentCount = (int)countProp.GetValue(noteList);
        }
        
        stats.TotalRemoved += beforeCount;
        stats.ClearedLanes++;
    }
}
```

### Differences from Draft Documentation

| Aspect | Draft Doc | Actual Code |
|--------|-----------|-------------|
| Removal direction | From back (`i = count-1; i >= 0`) | **Repeat from front (`RemoveAt(0)`)** |
| Removal loop | `for` loop | **`while` loop + re-check `Count`** |
| Stats collection | None | **Uses `NoteRemovalStats` object** |
| Logging | Brief | **Detailed step-by-step logging** |

### Why Repeat `RemoveAt(0)`?

```csharp
// ✅ Actual code style - repeat RemoveAt(0)
while (currentCount > 0)
{
    removeAtMethod.Invoke(noteList, new object[] { 0 });  // Always remove first element
    currentCount = (int)countProp.GetValue(noteList);     // Re-check remaining count
}

// Why this is safer:
// - Always removes index 0, so out-of-range index is impossible
// - Verifies removal via Count on every iteration
// - Prevents infinite loops (breaks if Count stops changing or reaches 0)
```

### Why 2-Stage Removal?

| Stage | Method | Purpose | Potential Failure |
|-------|--------|---------|-------------------|
| 1 | `Clear()` | Remove all elements at once (fast) | When collection is read-only or custom-implemented |
| 2 | `RemoveAt()` | Remove elements one by one (safe) | If `RemoveAt` itself is missing or throws |

### Why Removal Order Matters

```csharp
// ❌ Removing from back (proposed in draft)
for (int i = count - 1; i >= 0; i--)
{
    list.RemoveAt(i);  // Safe but more complex
}

// ✅ Actual implementation - repeat from front (simpler and safer)
while (count > 0)
{
    list.RemoveAt(0);  // Always remove first
    count = list.Count; // Re-verify actual count
}
```

### `NoteRemovalStats` Class

```csharp
// Tracks note removal statistics
private class NoteRemovalStats
{
    public HashSet<string> FoundNoteTypes { get; set; } = new HashSet<string>();
    public int TotalRemoved { get; set; } = 0;
    public int ClearedLanes { get; set; } = 0;
    public int HoldNoteCount { get; set; } = 0;
}
```

### Overall Lane Removal Flow

```csharp
// Called from ProcessNoteRemovalAndInjection
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    MelonLogger.Msg("[SXGTDataHook] Starting original note removal");

    var laneDataField = sxgtDataType.GetField("laneData", 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    var laneData = laneDataField.GetValue(sxgtDataInstance);
    var itemProp = laneData.GetType().GetProperty("Item");

    var stats = new NoteRemovalStats();

    // Iterate lanes 0~9
    for (int lane = 0; lane <= 9; lane++)
    {
        try
        {
            var noteList = itemProp.GetValue(laneData, new object[] { lane });
            if (noteList == null) continue;

            // 1. Extract types (before removal!)
            ExtractNoteTypesFromLane(noteList, lane, stats);

            // 2. Remove notes
            RemoveNotesFromLane(noteList, lane, stats);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] Lane {lane} failed: {ex.Message}");
        }
    }

    // 3. Log summary
    MelonLogger.Msg($"[SXGTDataHook] Note removal complete:");
    MelonLogger.Msg($"  - Total removed: {stats.TotalRemoved}");
    MelonLogger.Msg($"  - Cleared lanes: {stats.ClearedLanes}");
    MelonLogger.Msg($"  - Discovered types: {string.Join(", ", stats.FoundNoteTypes)}");
    MelonLogger.Msg($"  - Hold notes: {stats.HoldNoteCount}");
}
```

### Removal Failure Cases and Solutions

| Symptom | Cause | Solution |
|---------|-------|----------|
| Notes remain after `Clear` | Read-only collection | Automatic `RemoveAt` fallback runs |
| `RemoveAt` also fails | Collection is immutable | Check game version; adjust `laneData` access |
| Only some lanes aren't cleared | Different collection type on certain lanes | Check per-lane logs and handle that lane |
| Exception during removal | Attempting removal mid-state-change | Move hook timing (after loading completes) |

### Verifying Removal

```csharp
// Check lane state after removal
private static void VerifyAllLanesCleared(object sxgtData)
{
    bool allCleared = true;
    
    for (int lane = 0; lane <= 9; lane++)
    {
        object noteList = GetNoteListForLane(sxgtData, lane);
        int count = GetCount(noteList);
        
        if (count > 0)
        {
            Logger.Warning($"Lane {lane} still has {count} notes");
            allCleared = false;
        }
    }
    
    if (allCleared)
    {
        Logger.Info("✓ All lanes successfully cleared");
    }
}
```

---

## 6) Why Is the Lane Range 0–9?

### Fixed Lane Range

In the code, lane numbers use a **hardcoded range**:

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // Per-lane processing
}
```

**Used in**:
- `NoteDataExtractor.cs` (`ExtractNoteData`, historical)
- `SXGTDataHook.cs` (`ClearAllNotes`, historical)
- [`CustomChartInjector.cs`](../../sxtg2-mod/Processors/CustomChartInjector.cs) — note injection

### Rationale for Lane Range

| Reason | Explanation |
|--------|-------------|
| **Game Spec** | Most rhythm games use 5–10 lanes |
| **BMS Standard** | BMS supports up to 36 channels, but actual notes fit within 10 lanes |
| **Safe Range** | Fixing 0–9 covers most charts |
| **Performance** | Iterating only 10 lanes keeps overhead minimal |

### If Expanding Beyond 10 Lanes Is Needed

If the game uses more than 10 lanes:

```csharp
// Determine lane range dynamically
private static int GetMaxLaneCount(object sxgtData)
{
    var laneData = GetLaneDataDictionary(sxgtData);
    
    // Inspect actual lane keys via Dictionary.Keys
    var keysProperty = laneData.GetType().GetProperty("Keys");
    var keys = keysProperty.GetValue(laneData);
    
    int maxLane = 0;
    foreach (object key in (IEnumerable)keys)
    {
        int lane = (int)key;
        if (lane > maxLane) maxLane = lane;
    }
    
    return maxLane;
}
```

### BMS and Lane Mapping

| BMS Channel | Meaning | `laneData` Lane |
|-------------|---------|-----------------|
| `#xxx11` | Player 1, Lane 1 | 0 |
| `#xxx12` | Player 1, Lane 2 | 1 |
| `#xxx13` | Player 1, Lane 3 | 2 |
| `#xxx14` | Player 1, Lane 4 | 3 |
| `#xxx15` | Player 1, Lane 5 | 4 |
| `#xxx16` | Player 1, Lane 6 | 5 |
| `#xxx17` | Player 1, Lane 7 | 6 |
| `#xxx18` | Player 1, Lane 8 | 7 |
| `#xxx19` | Player 1, Lane 9 | 8 |
| `#xxx1A` | Player 1, Lane A (10th) | 9 |

---

