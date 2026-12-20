# Per-Lane Extraction (`laneData`) Details - sxtg2 (Part 3)

> [Back to main document](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)

## 7) Debugging Checklist

Step-by-step checklist to verify per-lane extraction and removal.

### 7.1) Verify Lane Access

- [ ] Was the `laneData` field found?
- [ ] Is `laneData` non-null?
- [ ] Was the Dictionary's `Item` property obtained?

```csharp
Logger.Debug($"laneData type: {laneData?.GetType().FullName ?? "null"}");
Logger.Debug($"laneData Keys count: {GetDictionaryKeyCount(laneData)}");
```

### 7.2) Verify Type Extraction

- [ ] Was `_actualNoteType` cached?
- [ ] Were `_shortNoteType` / `_holdNoteType` cached?
- [ ] Were all constructors cached?

### 7.3) Verify Note Removal

- [ ] Did note counts in every lane become 0?
- [ ] Are per-lane note count logs printed?
- [ ] Did `RemoveAt` fallback trigger if needed?

### 7.4) Verify `NoteDataExtractor`

- [ ] Does extracted note count match the original?
- [ ] Are `timing` values real non-zero values?
- [ ] Are `nType` / `nColor` valid?

### 7.5) Troubleshooting Flowchart

```text
Notes are not extracted properly
  ↓
Are all timings 0?
  ├─ Yes -> noteDataType mismatch
  │         -> Check actual type via note.GetType()
  └─ No  -> Is note count 0?
            ├─ Yes -> laneData access failed
            │         -> Check laneData for null
            │         -> Check Dictionary Item property
            └─ No  -> Only some lanes failing?
                      ├─ Yes -> Check per-lane exception logs
                      └─ No  -> Normal operation
```

### 7.6) Common Errors and Fixes

| Error Message | Cause | Fix |
|---------------|-------|-----|
| `NullReferenceException at laneData` | `laneData` field not found | Verify field name, check game version |
| `TargetInvocationException` | Constructor called with wrong parameters | Re-check constructor signature |
| `ArgumentOutOfRangeException` | Accessing non-existent lane | Check `Dictionary.ContainsKey` |
| `InvalidCastException` | Type cast failed | Check actual type, remove invalid cast |

---

## 8) Performance Optimization Tips

### 8.1) Reduce Redundant Reflection Calls

Cache `FieldInfo` outside loops instead of calling `GetField` per note.

### 8.2) Skip Empty Lanes

Check `Count == 0` and `continue` before iterating notes.

### 8.3) Parallel Processing (Use with Caution)

Only read-only analysis may be parallelized; **never mutate `laneData` in parallel**.

### 8.4) Memory Efficiency

Reuse `object[] indexArgs = new object[1];` across loop iterations instead of allocating a new array per call.

---

## 9) Summary

### Task Comparison Table

| Task | Class | Key Method | Mutates `laneData`? | Primary Purpose |
|------|-------|------------|---------------------|-----------------|
| **Type Collection** | `SXGTDataHook` | `ClearAllNotes` | ❌ (before read) | Runtime type caching |
| **Note Removal** | `SXGTDataHook` | `ClearAllNotes` | ✅ (modifies) | Delete original notes |
| **Note Analysis/Extraction** | `NoteDataExtractor` | `ExtractNoteData` | ❌ (read-only) | Stats / analysis |
| **Custom Note Injection** | `CustomChartInjector` | `InjectNotes` | ✅ (adds) | Add BMS notes |

### Core Principles

1. **Reflection Pattern**: All lane access uses Reflection + indexer pattern for obfuscation resilience.
2. **Type Extraction**: Types are extracted from real runtime objects automatically.
3. **Safe Removal**: 2-stage removal (`Clear` → `RemoveAt` fallback).
4. **Fixed Lane Range**: Lanes 0–9 correspond to BMS channels `#xxx11`–`#xxx1A`.
5. **Error Isolation**: Per-lane `try-catch` prevents one lane error from halting the rest.

### Overall Flow

```text
1. Song selection / loading
   ↓
2. SXGTData created (internal)
   ↓
3. Access laneData (Reflection)
   ↓
4. Collect type info (from first notes)
   ├─ Cache _shortNoteType
   ├─ Cache _holdNoteType
   └─ Cache constructors
   ↓
5. Remove original notes (Clear / RemoveAt)
   ↓
6. Inject custom notes (parsed BMS results)
   ├─ Create ShortNote -> add to lane
   └─ Create HoldNote -> add to lane
   ↓
7. Start gameplay
```

### Suggested Future Improvements

1. **Dynamic lane range**: Support >10 lanes dynamically if needed.
2. **Type validation**: Strengthen validation of cached type info.
3. **Performance profiling**: Identify and optimize bottlenecks.
4. **Error recovery**: Add retry logic if removal fails.
5. **Logging improvements**: Provide more detailed debug output.
