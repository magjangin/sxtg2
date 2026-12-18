[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/TROUBLESHOOTING.md) · [English](TROUBLESHOOTING.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/01-user-guide/TROUBLESHOOTING.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/01-user-guide/TROUBLESHOOTING.md)

> This is a translation of the Korean document.

# Troubleshooting (Collection) - sxtg2

`DOCUMENTATION.md` also covers troubleshooting, but since real-world cases grow quickly, they are separated into this dedicated document.

## 1) Custom Chart Is Not Injected

### Check 1: Does the `hwa` folder exist?

- Currently `sxtg2` does not automatically create the `hwa` folder in older builds.
- Without `{Game Install Folder}\hwa\`, BMS/media lookup fails.

### Check 2: Is the `"커스텀 차트"` text detected during play loading?

- `TextHook` attempts track-based BMS parsing when it detects the `"커스텀 차트"` string in Play/Loading scenes.
- Check the log for `[TextHook] '커스텀 차트' 텍스트 감지!`.

### Check 3: Is final injection called in the play startup hook?

- Check `ManagerPlayHook` logs for `set_bms` / `FetchBMSToModules` / `GetPatternFromDir` calls.
- Afterwards, `[SXGTDataHook] ProcessPendingNoteRemovalAndInjection 호출됨` must appear for actual injection to proceed.

## 2) Hold Notes Are Broken (Length 0, Missing `tickTime`)

- Possible causes
  - End note missing for 02-03 (or 04-05) in BMS
  - HoldNote constructor selection failed, leaving `duration`/`tickTime` unset
- What to check
  - Check "missing end-note statistics" printed at initialization (`Main.ScanAndParseBmsFiles`)
  - Check `CustomChartInjector` logs to confirm whether the HoldNote `duration`/`tickTime` constructor succeeded

## 3) BGA/BGM Is Not Replaced

- `BGAPlayerHook` / `BGMPlayerHook` attempt a one-time replacement in the play startup hook.
- If replacement is late or fails:
  - BGA: `VideoPlayer` may not have been found yet (since it is not called again later, failing to find it at play start means it will not be replaced)
  - BGM: Failed to select the target `AudioSource`, or load failed (`UnityWebRequest` error)

## 4) BGA and BGM Keep Drifting Out of Sync

- `BGABGMSyncHook` checks at a **short baseline interval** and compensates in two ways depending on the drift magnitude:
  - **Small-to-medium drift**: **Soft Sync** adjusting playback speed (smooth, no stutter)
  - **Large drift**: **Hard Sync** forcing the time to match
- Synchronization does not run if either BGA or BGM is not currently playing.

## 5) Score / Clear Sound Is Wrong

- Score and song-end judgment for custom charts work by reflecting injected note counts into `SXGTData.totalNotes` / `totalNoteWithTicks`. No `MaxScore` adjustment hook is used for this.
- Clear sounds are played using the game's original logic without mod replacement.
- **(Fixed 2026-07-18) Clear sound playing mid-song**: Caused by `totalNotes`/`totalNoteWithTicks` retaining the donor track's note counts instead of the custom chart's. Fixed `CustomChartInjector` to recalculate these values from the actually injected notes right after injection. See `02-systems/SCORE_SYSTEM.md` for details.
  - What to check: Confirm the log prints `[CustomChartInjector] 노트 개수 재계산 완료: totalNotes=..., totalNoteWithTicks=...` and that the numbers match the custom BMS chart rather than the donor track.
  - If a warning says the `totalNotes`/`totalNoteWithTicks` fields could not be found, a game update may have renamed those fields (`ReflectionMemberNames.SXGTDataMembers`).
- **(2026-07-18) Clear sound replacement code removed**: After fixing the root cause above, verified in-game that `Clear_FullCombo`/`Clear_Normal` play at the proper timing. Accordingly, removed the `KeyBlue_Tam` substitution and `SoundObject.Play`/`PlayAndDestroy` hooks.
