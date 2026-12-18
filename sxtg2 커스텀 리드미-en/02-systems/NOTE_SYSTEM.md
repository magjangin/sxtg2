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

## Note Statistics

```csharp
public static void LogNoteStatistics(List<ParsedNote> notes)
{
    var total = notes.Count;
    var normal = notes.Count(n => n.NoteType == NoteType.Normal);
    var hold = notes.Count(n => n.NoteType == NoteType.Long);
    var open = notes.Count(n => n.NoteType == NoteType.Open);
    
    MelonLogger.Msg($"=== Note Statistics ===");
    MelonLogger.Msg($"Total notes: {total}");
    MelonLogger.Msg($"Normal: {normal}");
    MelonLogger.Msg($"Hold: {hold}");
    MelonLogger.Msg($"Open: {open}");
    
    // Per-lane statistics
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"Lane {group.Key}: {group.Count()}");
    }
}
```

---

## Note Debugging

```csharp
public static void LogNoteDetails(object note)
{
    var type = note.GetType();
    
    MelonLogger.Msg($"=== {type.Name} ===");
    
    // Key fields
    var timing = GetField(note, "timing");
    var lane = GetField(note, "targetLane");
    var nType = GetField(note, "nType");
    var nColor = GetField(note, "nColor");
    
    MelonLogger.Msg($"Timing: {timing}");
    MelonLogger.Msg($"Lane: {lane}");
    MelonLogger.Msg($"Type: {nType}");
    MelonLogger.Msg($"Color: {nColor}");
    
    // Additional hold note info
    if (type.Name.Contains("HoldNote"))
    {
        var duration = GetField(note, "duration");
        var tickTime = GetField(note, "tickTime") as float[];
        
        MelonLogger.Msg($"Duration: {duration}");
        MelonLogger.Msg($"TickTime Length: {tickTime?.Length}");
        
        if (tickTime != null && tickTime.Length > 0)
        {
            MelonLogger.Msg($"First Tick: {tickTime[0]}");
            MelonLogger.Msg($"Last Tick: {tickTime[tickTime.Length - 1]}");
        }
    }
}
```

---

## Note Skins (Custom Sprites)

While the sections above cover converting and injecting BMS data into game note objects, this section covers a separate feature that replaces the **visual skin** of already-spawned notes (originally ported from `InventoryPopup`, `H:\source\repos\InventoryPopup`).

### Hook Point

Hooks the Postfix of `RhythmGame.NoteGenerator.Generate(LaneIndex, Note)` and processes the returned `RG_NoteObject`. Because `Assembly-CSharp` is not referenced directly, it receives `object` and accesses `RectTransform` fields via Reflection.

```csharp
// Actual fields on RhythmGame.RG_NoteObject (from decompilation)
[SerializeField] private RectTransform shortNote;    // Main note body
[SerializeField] private RectTransform holdTexture;   // Hold body
[SerializeField] private RectTransform tailNote;      // Hold tail
```

### Processing Sequence (`NoteSpriteHook` in `Hooks/GameplayHooks.cs`)

If `CustomNotes=0` in `config.txt`, all steps below are skipped (including `SetNativeSize` in renderer recovery, keeping behavior identical to vanilla). Since config reloads on play scene entry, changes take effect from the next song.

1. Read the `gameObject` name (e.g., `_Blue(Clone)`, `Default_Blue(Clone)`) from the `Generate` return value (`RG_NoteObject`) to extract the note type (`Blue`/`Red`/`Gate`) (`CustomNoteSpriteLoader.ExtractNoteType`). Because `(Clone)` is appended, it checks case-insensitively for `_blue`/`_red`/`_gate` rather than splitting on underscore indices.
2. Fetch `shortNote`/`tailNote`/`holdTexture` via Reflection and replace `Image.sprite`.
   - `shortNote`: no fallback (only Gate falls back to Blue)
   - `tailNote`/`holdTexture`: searches `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → shared name; leaves vanilla if absent
3. Call `NoteRendererRecovery.RecoverNoteRenderer` (`Image.SetNativeSize()` + `SetAllDirty()`) to fix UI not refreshing immediately after sprite swap.

### Sprite Source

`CustomNoteSpriteLoader` reads `{Game Install Folder}\CustomNotes\*.png`, creates sprites with `Sprite.Create`, and caches them by filename (case-insensitive). See `01-user-guide/INSTALL_AND_LAYOUT.md` Section 5 for folder rules. `Thumbnail.png` is excluded from note matching and used only for the inventory slot icon.

Sample images are in [`note-skins/`](../../sxtg2%20커스텀%20리드미/02-systems/note-skins/). `blue.png`/`red.png` are base head sprites, while `눈송이` (snowflake), `왓카` (WACCA), and `컬러풀` (colorful) are complete skin examples (red/blue pairs).

### Inventory Note Skin Entry (`Features/CustomNoteSkinFeature.cs`, Added 2026-10-12)

Game note skins come from `Util.items["NoteSkin"]` parsed from the `InventoryItem` CSV, and selecting one stores its ID in `userData.noteSkin`. During gameplay, that ID resolves the note prefab folder (`Util.GetNoteSkinDir` → `Rhythm Game Part/PlayScene/NoteSkin/{ID}/`) and hit effects (`Lane.PlayShortEffect(noteSkinName)` → Animator state name). Thus, leaving a non-vanilla ID in `userData.noteSkin` causes null prefabs and missing effects—even after uninstalling the mod.

- **Adding the entry**: `Setter_NoteSkin.OnInitialize` Prefix appends ID `sxtg2Custom` to the end of the list if any note PNGs exist. Name and description are answered only for `NoteSkin_sxtg2Custom_*` keys in `CSVParser.GetLocalizedString` Prefix (KR/JP/EN). Thumbnail uses `InventoryItemInfo.GetThumbnailSprite` Prefix (`Thumbnail.png`, falling back to vanilla's question-mark icon).
- **Equipped state stored in config**: When the cursor lands on custom, vanilla writes `userData.noteSkin = "sxtg2Custom"`, and `ChangeCursorDelta` Finalizer immediately restores base skin `Default` while writing `CustomNotes=1` to `config.txt`. Moving to another skin writes `CustomNotes=0`. Thus saves always retain only valid skin IDs. As extra safeguards, `UserAccountModule.SaveUserData` Prefix and `Util.GetNoteSkinDir` Prefix also convert any custom ID back to `Default`.
- **Re-opening inventory**: Vanilla `OnInitialize` moves the cursor to `userData.noteSkin` (`Default`). The `ChangeCursorDelta(0)` call during this does not touch `CustomNotes` (via an initializing flag), and Postfix moves the cursor to the custom entry using the same sequence as vanilla (`SelectIndex` → `ChangeCursorDelta(0)`) if custom is equipped.
- **Preview**: `InventoryPopup.RefreshNoteGenerate(string)` Prefix swaps the custom ID to `Default` so prefabs load, then applies `NoteSpriteHook.ApplyCustomSkin` (the same function used in gameplay) only to notes where `RG_NoteObject.SetTiming` is called under that inventory's `currentGear`. Opening inventory (parameterless call) displays custom if equipped.
- **Song-select confirm window**: `ConfirmWindow.RefreshItemInfo` Postfix updates the note slot icon and name to custom when equipped.
- Because the base skin is `Default`, notes without PNGs (such as white notes) and hit effects use `Default`. Manually setting `CustomNotes=1` in `config.txt` with another skin equipped (without going through inventory) still layers on top of that skin as before.

---

## Note Sway Effect (`NoteSway`, Added 2026-07-27)

A purely visual effect where notes sway left and right like snowflakes as they fall. Enabled via `NoteSway` in `SaveCustomKey/config.txt` (off by default). Implemented by `NoteSwayHook` in `Hooks/GameplayHooks.cs`.

### Why Sway the Root

Vanilla `RG_NoteObject.CalculatePosition(curTime)` fixes `x` at `0` and only sets `y` on children:

```csharp
shortNote.anchoredPosition = new Vector3(0f, num, 0f);
if (Duration != 0f)
{
    holdMask.sizeDelta        = (x, num2 - num);           // length = tailY - headY
    holdMask.anchoredPosition = (0, num + (num2-num)/2);   // center
    holdTexture.anchoredPosition = (0, -holdMask.y + 450); // compensate mask shift
    tailNote.anchoredPosition = (0, num2);
}
```

Because a hold body is a **single `RectTransform` rectangle**, it cannot bend into an S-curve. Therefore, instead of moving children, we shift the entire **root `RectTransform`** of `RG_NoteObject`.

- Head, body, and tail move together as a single rigid bar (users confirmed newer official game versions also animate as a rigid bar).
- Moving only `holdMask` along `x` shifts `holdTexture` relative to it, making the pattern slide backward (vanilla does that exact compensation along `y`). Moving the root moves mask and texture together, avoiding this issue.
- The game does not touch the root's `x`. `ForceSetPosition` is the only method touching the root and has **no callers** in the current build, so capturing `x` on first observation as `BaseX` is safe.

### Sway Formula

```text
offset = amplitude * sin(curTime * speed * 2π + phase)
```

- `curTime` is song playback time (not `Time.time`), so pausing pauses sway too.
- `phase` is `Mathf.Repeat(Timing * 12.9898f, 2π)` — distributes phase per note deterministically so retries produce the same trajectory.
- With `NoteSwayDamping` enabled, amplitude converges to 0 starting `NoteSwayDampingTime` seconds before reaching the judgment line, so notes flutter high up and align cleanly when hit.

### Relationship to Judgment

Judgment in `RG_PS_Judgement.TryJudgeShortNote` compares only `Note.timing` against time without checking screen position. Thus, regardless of amplitude, this effect has **zero impact on judgment accuracy**.

### Caution

If the `Lane` prefab has `RectMask2D`, notes swaying outside the lane at large amplitudes will be clipped. Since this is prefab-configured and cannot be checked from code, start from the default (`12px`) and tune visually.

State (`BaseX`/`Phase`) is cached by note instance ID and cleared via `NoteSwayHook.Reset()` on scene transitions.

---

## Note Speed Chaos (`NoteSpeedChaos`, Added 2026-07-27)

A **challenge** feature giving each note a different scroll-speed multiplier. Enabled via `NoteSpeedChaos` in `SaveCustomKey/config.txt` (off by default). Implemented by `NoteSpeedChaosHook` in `Hooks/GameplayHooks.cs`.

### Why "Challenge"

Vanilla positioning uses the same `noteSpeed` for all notes:

```csharp
y = Max((Timing - curTime) * noteSpeed * 2.5f, 0f)
```

Giving each note a different multiplier causes **notes to overtake one another**. For example, giving a 10s note `1.8x` and a 12s note `0.6x` puts the later note lower on screen. This is intentional to raise reading difficulty, but note that it is **different from proper SV (scroll velocity changes)**.

Proper SV constructs a single cumulative distance function `F(t)` for the chart and computes `y = (F(Timing) - F(curTime)) * 2.5f`. Because `F` is monotonically increasing, order never flips; slope 0 stops scrolling and negative slope reverses. Since custom charts did not use BPM changes at the time, SV was not implemented here.

### Hold Handling

Since vanilla stores `tailY - headY` in `holdMask.sizeDelta.y`, the same multiplier is applied to head and length, and the tail is recomputed as `head + length`. Fast holds look stretched; slow holds look stubby. Because the mask moves, `holdTexture` compensation (`-holdMask.y + holdTextureYOffset`) is reapplied in the same way so the texture doesn't slide backward.

### Adjusting Note Pre-Generation Time

`NoteGenerator.CheckNoteGenerate` spawns notes at a fixed lead time **regardless of speed**:

```csharp
private readonly float notePreGenerateTime = 3f;
if (_curTime + notePreGenerateTime >= note.timing) { Generate(...); }
```

Slow notes (multiplier < 1) would already be mid-screen when spawned and pop out of thin air. Therefore, `NoteGenerator.Start` Postfix extends `notePreGenerateTime` to `3 / minMultiplier`. Even though `private readonly`, it is an instance field so Reflection `SetValue` succeeds.

### Multiplier Assignment

- `NoteSpeedChaosPerLane=0`: Uses `Timing` as seed for a different multiplier per note (total chaos)
- `NoteSpeedChaosPerLane=1`: Uses parent `NoteGroup` (lane) instance ID as seed for a different multiplier per lane. Within a lane, note order is preserved, keeping charts readable.

Seed-based and deterministic, so retries produce the same pattern. If `Min > Max`, the two values are swapped on config load.

### Relationship to Judgment

Like `NoteSway`, judgment only compares `Note.timing` against time, so **accuracy itself is unaffected**. Increased difficulty comes purely from reading.

---

## Sudden / Hidden (`LaneCover`, Added 2026-10-11)

A challenge feature enabled via `Sudden` (top cover %) and `Hidden` (judgment-line cover %) in `config.txt`. Does nothing if both are 0. Implemented by `LaneCoverHook` in `Hooks/GameplayHooks.cs` (`NoteGenerator.Generate` Postfix).

### Why Clipping Instead of Alpha

Hiding whole notes via transparency cannot hide "only the half outside the boundary" when a hold body crosses the cover edge. Instead, each spawned note root receives a `RectMask2D` whose `padding` leaves only the visible band (infinite horizontally, `[hiddenEdge, suddenEdge]` vertically). Unity intersects it automatically with the hold body's existing `holdMask`. `softness` (= `LaneCoverSoftness`) blurs the boundary. Available because the game runs Unity 2020.3 (`RectMask2D.padding`/`softness`).

### Boundary Calculation

- `CalculatePosition` sets child `y` to `(Timing - curTime) * noteSpeed * 2.5`, so note root local `y = 0` is the judgment line—more precisely `shortNote`'s anchor reference (`rect.yMin + rect.height * Lerp(anchorMin.y, anchorMax.y, pivot.y)`).
- Percentages (%) are measured in **actual screen pixels**: judgment line to the screen edge where notes enter = 100%. Because the gear renders in perspective inside a `ScreenSpaceCamera` canvas (`Gear Layer` z = 1256, `Lane Group` scale 2.5), measuring in canvas coordinates caused 100% to end around screen `y ≈ 206px` instead of the screen edge (`Sudden=30%` actually hid ~57% of the lane on screen). Distance along the lane yielding the target projected screen `y` is now found via binary search (once per lane per frame, `TryGetLaneDistances`).
- `RectMask2D` applies padding in root canvas coordinates (`Clipping.FindCullAndClipWorldRect`), so bounds are converted into that space. If a lane is not vertical (horizontal component dominates), masking is skipped with a one-time warning.
- **Padding is recalculated every frame** (`RG_NoteObject.CalculatePosition` Postfix, assigned only when changed). Initially computed once at spawn, the first notes spawned 3 seconds early during the lane-opening animation, measuring the judgment line far too low (canvas y `-435` vs actual `-180`) and hiding all notes (2026-10-11 in-game test). If calculation fails on any frame, it leaves notes uncovered (better than invisible).
- Judgment line is measured as **"current `shortNote` graphic center − remaining fall distance (`anchoredPosition.y`)"** rather than anchor reference, because this game's note prefabs have a different anchor reference (canvas y `-435`, lane bottom) from the actual hit line (`~ -180`).
- **Vertically expanding the note root rect** (`TryExpandRootRect`): `RectMask2D.PerformClipping` **culls all children** if the clip band does not overlap the mask object's own rect (confirmed by decompiling `UnityEngine.UI`). Because the note root rect was a tiny point at lane bottom, it failed to overlap the band and hid all notes (the real cause of the "blind" bug). Expanding height to `20000` while shifting pivot to `anchor - (oldHeight / newHeight) * (anchor - oldPivot)` keeps child anchor positions intact. Skipped without masking if root/child anchors stretch vertically or the root draws a graphic itself.
- Notes are not reparented into a container because when the gate opens, `RG_PS_Judgement` calls `GetComponent<Animator>().Play("Note Appearance")` on every direct child of the GATE lane `NoteGroup`.
- With `LaneCoverDebug=1`, draws the computed judgment line (red), old anchor judgment line (yellow), cover edges (cyan), and fade-end positions (lime) on screen.

### Fade In / Fade Out (`FadeIn*` / `FadeOut*`, Added 2026-10-12)

Settings consist of toggle + start position + length (`FadeIn`/`FadeInStart`/`FadeInLength`, `FadeOut`/`FadeOutStart`/`FadeOutLength`), and rules combining them with Sudden/Hidden into four lane positions reside in `Helpers/LaneCoverBand.cs` (Unity-independent, tested by `sxtg2.LogicTests`). Positions run from judgment line = 0% to screen edge = 100%.

```text
100 ── FarEdge     Invisible above this (whichever is lower: Sudden edge / FadeIn start)
       FarOpaque   Fades transparent -> opaque down to here (FadeInStart - FadeInLength)
       (fully visible span)
       NearOpaque  Fades opaque -> transparent starting here (FadeOutStart)
0 ──── NearEdge    Invisible below this (whichever is higher: Hidden edge / FadeOut end)
```

- When Sudden and Fade In are both enabled on the same side, whichever covers more determines the outer edge, while where notes become fully opaque follows the Fade setting (if Fade In starts in the Sudden-covered region, notes emerge transparent at the Sudden edge). Same for Hidden and Fade Out.
- Fade uses `softness` on the same `RectMask2D`. Unity 2020.3's `UI/Default` shader multiplies alpha at inward distance `d` from the clip edge by `saturate(2d / (softness + 4*pixel))`, ramping alpha 0 → 1 across **`softness/2`** inside the edge. Thus `softness` is set to twice the fade span (in mask canvas units).
- Fade-end positions are also converted from screen pixel ratios via binary search (`LaneDistances.NearOpaque`/`FarOpaque`).
- Because `softness` takes **one shared value** for top and bottom, each note uses the width of whichever edge is closer to its head (`shortNote` center). Since the head is near at most one edge at a time, head fade-in/out is exact; hold bodies long enough to span both edges simultaneously may show the closer edge's blur width at the far edge (updating when the head crosses mid-lane).
- Edges without fade use `LaneCoverSoftness` as before. `Apply` only assigns padding/softness when values change.
- Because perspective stretches upper (farther) percentages into much larger canvas units, `softness` is capped at `20000`.
- Config validation (`SaveCustomKeyConfig.Validate`): disables Fade In/Out if the visible span (`FarEdge - NearEdge`) is under 10%. Logs a warning only if `FarOpaque < NearOpaque` (Fade Out starts before Fade In completes).

### Relationship to Judgment / How to Verify

Since judgment checks time only, accuracy is unaffected. When applied to the first note, a `[LaneCover]` log prints once (including judgment line, screen `y` of edges and fade ends, and note shader), and if the judgment line shifts significantly, `[LaneCover]` logs up to 4 times per scene. If a note uses a custom shader that does not support UI clipping, it may not clip visibly on screen even though logs appear.
