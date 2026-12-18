[한국어](../../sxtg2%20커스텀%20리드미/02-systems/SCORE_SYSTEM.md) · [English](SCORE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/SCORE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/SCORE_SYSTEM.md)

> This is a translation of the Korean document.

# Score System

As of: 2026-07-27

## Current Role

Adjusts note-count-based scoring and song-end judgment while playing custom charts, and allows configuring the score cap (max score baseline) via the config file.

## Current Code Paths

- `Hooks/SXGT/SXGTDataHook.Pending.cs`
- `Processors/CustomChartInjector.cs` (`AccumulateNoteCounts` / `ApplyNoteCountsToSxgtData`)
- `Hooks/GameplayHooks.cs` (`JudgeScoreMaxHook` — score cap Transpiler)
- `Helpers/ModHelpers.cs` (`SaveCustomKeyConfig.MaxScore`)

## Application Timing

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> CustomChartInjector.InjectBmsNotesToLaneData
       -> (Accumulated via AccumulateNoteCounts while injecting notes per lane)
       -> ApplyNoteCountsToSxgtData (once at the end, overwrites totalNotes / totalNoteWithTicks)
```

## Current Adjustment Targets

- `SXGTData.totalNotes` / `SXGTData.totalNoteWithTicks` (added 2026-07-18)
- Original `Clear_FullCombo`/`Clear_Normal` sound playback (no mod replacement)

## Known Root Cause and Fix (2026-07-18)

Custom tracks are created by cloning a donor `TrackData` directly, and `SXGTReader.ReadBMSFile()` populated `totalNotes`/`totalNoteWithTicks` (the note-count values used for scoring and song-end judgment) from the donor chart. Even though `CustomChartInjector` replaced `laneData` (the note list) with the custom chart, those count fields were never updated.

- `RG_PS_Judgement.JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)`
- Song-end check in `RG_PS_Judgement`: `elapsedNote >= bms.totalNoteWithTicks`

Because both values were computed using the donor track's note count instead of the custom chart being played, whenever the custom chart had more or fewer notes than the donor, scores drifted wildly regardless of accuracy or the song was treated as finished mid-chart, playing `Clear_FullCombo`/`Clear_Normal` at the wrong time.

The earlier `SXGTData.maxScore` **field** adjustment had no effect because the decompiled vanilla judgment formula never reads that field. That adjustment file and its callers have since been removed. To actually change the score cap, use the Transpiler approach in the "Score Cap Configuration" section below.

**Fix**: While `CustomChartInjector` injects notes into lanes, it counts successfully injected notes directly (excluding lanes 9/10 just like vanilla, and adding `tickLength` for hold notes) and overwrites `SXGTData.totalNotes`/`totalNoteWithTicks` immediately after injection completes.

**Follow-up verification (2026-07-18)**: Verified in-game that `Clear_FullCombo`/`Clear_Normal` play normally at actual song end after this fix. Consequently, deleted the `KeyBlue_Tam` substitution workaround and `SoundObject.Play`/`PlayAndDestroy` hook code. Vanilla clear sounds now play untouched.

## Score Cap Configuration (Added 2026-07-27)

The max score baseline can be changed via `MaxScore` in `SaveCustomKey/config.txt`.

- Implementation: `JudgeScoreMaxHook` in `Hooks/GameplayHooks.cs` (Harmony **Transpiler**)
- Targets: `RhythmGame.Play.RG_PS_Judgement.Update()`, `RG_PS_Judgement.CalculateJudgeScore(float)`

The max score constant `1000000f` is hardcoded as an IL literal inside those two methods rather than in the `SXGTData.maxScore` field. Therefore, modifying fields via Reflection (the old `maxScore` workaround) has no effect; only a Transpiler rewriting IL works.

```text
Update()               : JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)
CalculateJudgeScore()  : JudgeScore = Mathf.Min(JudgeScore, 1000000f)
```

Instead of baking a new constant in place of `Ldc_R4 1000000f`, the Transpiler replaces it with a `Call` to `JudgeScoreMaxHook.GetMaxScore()`. The stack effect is identical and safe, and it always reads the latest config value regardless of config load and Harmony patch order. Because only `opcode`/`operand` of the `CodeInstruction` are changed, labels and exception blocks stay intact.

Operating conditions and safeguards:

- If `MaxScore` is the default `1000000`, `Prepare()` returns `false` and **does not attach the patch at all**. Users who leave the setting alone keep untouched game IL.
- Calling `SaveCustomKeyConfig.EnsureInitialized()` inside `Prepare()` ensures the config value is read properly even if MelonLoader applies patches before `OnInitializeMelon()`.
- If the max score constant is not found in a target method (e.g., after a game update), a warning is logged and the original IL is returned untouched.

Caution: This setting changes **only in-play judgment score calculation**. Full-combo/max-score displays on the result and music select screens (`score >= 1000000` checks in `Util.cs`, `ManagerResult.cs`, `ManagerMusicSelect.cs`) use separate hardcoded constants and remain unchanged. Setting a cap higher than `1000000` can skew max-score display on those screens, so keeping `BlockSave=1` enabled is recommended.

## Removed Adjustments

`ManagerPlay.targetBestScore` adjustment has been removed.

This field was confirmed to be `Int32` in the target game build, and old code assigning `-1f` caused the warning:

```text
Object of type 'System.Single' cannot be converted to type 'System.Int32'.
```

Current code does not modify this field.

## Removed Related Code

- `NumberInterpolatorHook`
- Diagnostic hooks in `SXGTReaderHook`
- `Hooks/Audio/AudioSourceHook.cs` (2026-07-18, used to scan `KeyBlue_Tam`, became obsolete after fixing the root cause)

## Caution

Score cap removal is intended for offline custom play only. Take care not to mix it with online leaderboards or official records.
