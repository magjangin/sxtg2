[한국어](../sxtg2%20커스텀%20리드미/CURRENT_STATUS.md) · [English](CURRENT_STATUS.md) · [日本語](../sxtg2%20커스텀%20리드미-ja/CURRENT_STATUS.md) · [简体中文](../sxtg2%20커스텀%20리드미-zh-CN/CURRENT_STATUS.md)

> This is a translation of the Korean document.

# Current Status

As of: 2026-12-17 (v1.6.2)

> **Repository Notice:** This repository (`magjangin/sxtg2`) is exclusively for the **legacy Mono build (Unity `2020.3.9f1`)**.  
> The current successor repository supporting versions after the game's switch to IL2CPP on 2026-11-06 is **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**.

## 2026-12-17: v1.6.2 Full-Course 5-Pass Audit & Stabilization

- Pass 1: Prevented BGM loader coroutine `_isLoading` lockups, restored menu BGM on preview failure, added per-album folder exception isolation, deduplicated judgment-bar and all-perfect patch targets, and added startup Unity version guard.
- Pass 2: Added `.gitattributes` (CRLF checkout for batch files), script-relative paths in `build.bat`/`build-release.bat`, grade-name-based judgment resolution (`BLUESTAR`, etc.), marathon auto-advance exception guards, and file size in BMS cache keys.
- Pass 3: Isolated BMS file I/O exceptions and capped cache at 64 entries, cleaned up `.tmp` on `AtomicFile` failure, destroyed sprites on re-init and disabled jacket mipmaps, added null guards in `CustomChartInjector`, and added 3 logic tests (26 total).
- Pass 4: Prevented native `AudioClip` leaks for custom BGM, isolated exceptions in `UpdatePlaySceneState` and cleared media flags on scene exit, and added null / divide-by-zero / `OnGUI` guards in `GameplayHooks`, `LaneCoverHook`, and `NoteVisualHooks`.
- Pass 5: Prevented native `AudioClip` leaks and enabled streaming for song-select previews, deterministic sorting for BMS lookup, defensive guards for marathon/custom skin/judgment bar, and synchronized `v1.6.2` version and docs.
- Verified up to Release x64 build with 0 warnings and all 26 logic tests passing. **In-game execution was not tested.**

## 2026-12-17: v1.6.1 Config, Audio, and Marathon Safety

- Blocked `NaN`/`Infinity` config values, switched comma-separated RGBA color parsing to `TryParse`, added preview null guards, cleaned up marathon result references, and enforced explicit UTF-8 for BMS/track info. 23 logic tests passed.

## 2026-12-17: v1.6.0 STOP & 3-Digit BPM Support + 2 Parser Bug Fixes

- Fixed 3-character STOP/BPM key data splitting errors and header lines being parsed as notes (`BmsParser`).
- 23 logic tests passed; Release x64 build verified. In-game execution was not tested.

## Current Conclusion

Released through v1.6.2 for legacy Mono (5-pass full-course audit, stabilization, resource leak prevention, 26 logic tests). The v1.5.0 note below reflects the conclusion at that time: Completed v1.5.0 audit, stabilization, and release cleanup for legacy Mono. After merging PR #8 (patch isolation, custom song record protection, BMS speed/time-signature changes, bottleneck cleanup), verified code/performance fixes, removal of legacy diagnostic hooks, 21 regression tests passing, and Release x64 build.

## Verified State (v1.5.0)

- `dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release`: 21 passed (0 failed)
- `MSBuild` `Release|x64` build succeeded (`sxtg2-mod\bin\Release\sxtg2.dll`, 0 errors)
- Cleaned up unneeded tracked artifacts (`list_managed_games.txt`, `clean.bat`, `release/`, `tools/merge_partial_classes.py`)

## 2026-11-30 Update: v1.5.0 Patch Isolation, BMS Speed/Meter Changes, Stabilization, and Release Cleanup

- **PR #8 integration and improvements**:
  - Per-class patch isolation with `SafePatcher` (`[assembly: HarmonyDontPatchAll]`).
  - Double-blocked custom song leaderboard/record saving via `CustomPlayState` + `ManagerResult.trackData` checks.
  - `BmsParser.BmsTimeline`: added `#mmm02` time signature changes, `#mmm03`/`#mmm08` BPM changes, 2-pass build supporting `#BPMxx` definitions after `#mmm08`, `data.Trim()`, deterministic same-beat tie-breaking, minimum BPM clamped to `>= 1f`, cumulative timeline table + binary search `O(log B)`. Removed unused `ParseBmsFile(string)`.
- **Gameplay/overlay/resource fixes**:
  - `CustomChartInjector`: downgraded incomplete long notes (`Length <= 0f`) to `ShortNote` (skipped incomplete `Open` notes) to prevent `CheckHoldTick` `NullReferenceException`.
  - `Main`: excluded `PlayLoading` from `IsPlayScene`, hid JudgmentBar/KeyViewer while `ManagerPlay.Instance.isOnPause`, and called `JudgmentBar.Reset()` on scene transitions.
  - `JudgmentBarFeature`: added `BindingFlags.DeclaredOnly` to `TargetMethods` (eliminated duplicate registration), called `Destroy` when clearing texture cache, moved `RefreshJudgeRange()` to song start (`FetchBMSToModules`) and scene load.
  - `GameplayHooks`: restored `BaseX` when `NoteSwayHook` damping ends, converted `LaneCoverHook`'s `ClipResult`/`LaneDistances` to `readonly struct` + cached `LaneCover`, aligned `AutoPlayHook`'s `judgeInputEnabled`/`initialized` and cached fields, and used lazy binding in `SafeReflect` to prevent `.cctor` `TypeInitializationException`.
  - `CustomMarathonFeature`: stopped writing `CUSTOM_<hash>` to `lastSelectedSongIndex`, removed LINQ allocations in `UpcomingAfter`, added exception/null guards to scene transition lambdas.
  - `AudioHooks` / `MusicSelectFeature` / `CustomNoteLoaders`: used `new Uri(Path.GetFullPath(...)).AbsoluteUri`, called `Destroy` on `Texture2D` when `LoadImage` fails, removed the 4 Shii diagnostic hooks from 2026-08-03 (`OpenConfirmWindowPostfix`, `InstantiateOperatorCharacterPostfix`, `OperatorCharacterHook`, `ManagerResultHook`).
  - `ModHelpers`: changed `_logLevelEntry` to `MelonPreferences_Entry<int>`, separated `JudgmentBarShape` range validation (`0..2`), added atomic save (`AtomicFile`) in `SetCustomNotesFromInventory`, added existence guard in `RewriteConfigValues`, removed dead `ModLog` code.
  - Build: added `$(GamePath)` support to `sxtg2.csproj`, fixed `/p:Platform=x64` in `build.bat` / `build-release.bat`.

## 2026-10-12 Update: Inventory Custom Note Skin, Fade In/Out, Sectioned Config File (v1.4.0)

- **Inventory "Custom Notes" entry** (`Features/CustomNoteSkinFeature.cs`): If note PNGs exist in `CustomNotes`, an entry appears at the end of the in-game Inventory note skin list; selecting it writes `CustomNotes=1` and switching to another skin writes `CustomNotes=0` to `config.txt`. Because the game resolves note prefabs and hit effects by skin ID, `userData.noteSkin` never retains a custom ID and stores the base `Default` skin (so saves stay intact even if the mod is removed). Handles localized names (KR/JP/EN), thumbnail (`Thumbnail.png`), preview notes, and the song-select confirm window display. Details: `02-systems/NOTE_SYSTEM.md` ("Inventory Note Skin Entry").
- **Fade In / Fade Out** (separated from Sudden/Hidden per user request): `FadeIn` (enable), `FadeInStart` (start position %, default 100), `FadeInLength` (transparent → opaque span %, default 20), `FadeOut`, `FadeOutStart` (start position, default 20), `FadeOutLength` (default 20). Positions are 0% at the judgment line to 100% at the screen edge. Rules for combining with Sudden/Hidden live in `Helpers/LaneCoverBand.cs` (on the same side, whichever boundary covers more wins). Uses `softness` on the same `RectMask2D` set to twice the fade length (shader reaches alpha 1 at `softness/2` inside the edge). Because `softness` is shared top and bottom, each note uses the width of whichever edge is closer to its note head — long hold bodies spanning both edges at once may show a different blur width at the far edge. Like `Sudden`/`Hidden`, `FadeIn`/`FadeOut` reset to 0 on every game launch while keeping positions/lengths. Disables fade if the visible span is under 10%. (Replaced the length-only `SuddenFade`/`HiddenFade` approach built earlier the same day before release.)
- **Sectioned config file** (per user request "split up the config file"): Split `config.txt` into 10 `# ===== [Section] =====` blocks (Play, JudgmentBar, KeyViewer, NoteSway, NoteSpeedChaos, Custom Note Skin, Sudden/Hidden, Fade In/Out, Custom Song Marathon, Diagnostics). Legacy-format files are migrated with values preserved on startup, leaving the original as `config.txt.bak`. Missing entries are filled in the same way (startup only — skipped during per-song reloads to avoid overwriting a file being saved in an editor). Unknown keys emit a warning.
- Refactoring: Merged four separate per-setting maintenance points (read if-else chain, default template, missing-entry append, reload diff snapshot) into a single `SaveCustomKeyConfig.Sections` table (key, alias, comment, reader, writer). Adding a new setting takes one row. Single-line updates use `RewriteConfigValues` (shared by startup reset of Sudden/Hidden/Fade and inventory `CustomNotes` saves). Extracted `NoteSpriteHook.ApplyCustomSkin` for both gameplay and preview notes.
- **Verification**: `dotnet build` succeeded (0 warnings), 12 `sxtg2.LogicTests` passed (5 added for `LaneCoverBand`). Verified target hook signatures (field/parameter names) in the installed `Assembly-CSharp.dll` via `ilspycmd`. Ran `BuildConfigText` from the built DLL against the user's current values to verify generated output (values preserved, `JudgmentBarCapsule` → `JudgmentBarShape`).
- **In-game check (08:53 run log)**: `config.txt` converted to sectioned format and `config.txt.bak` created with values intact (only diff vs `.bak` was `JudgmentBarCapsule` → `JudgmentBarShape`/`JudgmentBarRangeShape` and new fade entries), 0 warnings/errors. Confirmed "Custom Notes" entry in inventory and `CustomNotes=0/1` save logs on cursor move. **Unverified**: preview note appearance, confirm window display, Fade In/Out visuals.
- Reset `CustomMarathon` to 0 in the user's `config.txt` per user request (Sudden/Hidden/Fade/Marathon all off; code defaults also all off).
- Note (existing behavior): Startup log prints "config load complete" twice because `JudgeScoreMaxHook` reads early via `EnsureInitialized()` during patching and `Main.OnInitializeMelon` reads again via `Initialize()`. Results are identical, left as-is.

## 2026-10-11 Fix: Randomized Custom Song Marathon Order (v1.3.1)

- User intent: Marathon should run "not in a fixed order, but randomized without repeats." v1.3.0 used the song list order (cycling from the picked song) → kept the picked song as #1 and shuffled the remaining songs with Fisher–Yates (`System.Random`) at every marathon start. No duplicates guaranteed as before via ID dedupe + single-pass progression. Startup log prints `Order (random): ...` (in Korean).
- **Verification**: `dotnet build` succeeded (0 warnings), 7 `sxtg2.LogicTests` passed. Whether order shuffles in-game is **unverified**.

## 2026-10-11 Update: Sudden/Hidden, Custom Song Marathon (v1.3.0)

- **Sudden/Hidden** (`Sudden`/`Hidden`, %, default 0): Attaches `RectMask2D` to each note root to clip the top of the lane (Sudden) or near the judgment line (Hidden). Uses clipping instead of alpha so hold bodies are also half-clipped at the boundary. Softens edges with `LaneCoverSoftness` (default 24px). Lane length is measured from judgment line to screen edge. Details: `02-systems/NOTE_SYSTEM.md` ("Sudden / Hidden" section).
- **Custom Song Marathon** (`CustomMarathon`, default 0): Starting a custom song makes Enter on the result screen immediately start the next custom song instead of returning to song select (`ManagerResult.BackToMusicSelect` Prefix → opens `PlayLoading` scene directly following the same sequence as `MoveToPlayLoadingScene`). Returns to song select after playing every custom song once. Esc on the result screen (unused by vanilla) aborts; exiting to song select from pause also aborts. `CustomMarathonAutoNext` enables auto-advance after N seconds. Vanilla's play count server request (`IncreaseTrackPlayCount`) is skipped in marathon. New file: `Features/CustomMarathonFeature.cs`.
- Added both feature entries to the user's game folder `config.txt` (`CustomMarathon=1`, `Sudden=0`, `Hidden=0`).
- **Verification**: `dotnet build` succeeded (0 warnings), 7 `sxtg2.LogicTests` passed, deployed to game `Mods/` (Debug build). In-game verification **incomplete** — to check: (1) with `Sudden=30`, notes appear at 30% from the top and hold bodies clip at the boundary, `[LaneCover]` log on first note; (2) Enter on custom song result screen loads next custom song, returning to list after last song completes, Esc abort.
- **1st in-game feedback**: Reported "doesn't follow next song name, seems random" → logs confirmed order was normal (`il vento d'oro` → `Lovely`, next `MARENOIA`, each loading its `music.ogg`/`video.mp4`). Diagnosed as UI confusion from not seeing upcoming order, so added: (1) up to 2 upcoming songs after next on the result screen, (2) `"마라톤 n/N · <song>"` banner on the loading screen, (3) full order logged at start. "Sudden/Hidden not working" was because config had `Sudden=0`/`Hidden=0` (off) — set 30/20 for testing.
- **2nd feedback**: Turning on 30/20 made notes completely invisible ("blind"). Logs showed the shader (`UI/Default`) supports clipping, and the judgment line at creation time was way below the real position (created during lane-opening animation) → recalculated padding every frame instead of once at spawn, referenced shortNote parent space for judgment line, disabled cover on calculation failure, added judgment-line movement log. In-game re-check **incomplete**.
- **3rd feedback**: Still blind. Logs showed the judgment line wasn't moving (refuted animation hypothesis). Decompiled `UnityEngine.UI` to find the real cause: `RectMask2D.PerformClipping` culls all children if the clip band doesn't overlap the mask's own rect → note root rect (a point at lane bottom) didn't overlap the band, hiding everything. Fix: stretched root rect vertically and adjusted pivot (keeping child positions unchanged), measured judgment line as graphic center − remaining fall distance, used the mask's actual canvas (via reflection) and `mask.canvasRect`, added `LaneCoverDebug` overlay + hierarchy diagnostic logs. → **In-game verified** (user: "works great now", debug line matches actual judgment line).
- **4th adjustment**: Diagnostic logs showed the gear sits at `z = 1256` inside a perspective camera canvas, so "100%" in canvas coordinates ended around screen y 206px instead of the screen edge (`Sudden=30%` actually hid ~57% of the screen lane). Switched ratios to actual screen pixels projected through the camera. Hierarchy diagnostic logging gated behind `LaneCoverDebug=1`. → Confirmed via in-game log: judgment line y 484, Sudden edge y 145, Hidden edge y 387 (matched prediction), 0 failure warnings.
- **Reset Sudden/Hidden at startup** (user request): On mod load, resets `Sudden`/`Hidden` to 0 and rewrites those two lines in `config.txt` to 0 (since config reloads per song, the file itself must be rewritten). Raising them after launch applies for that session. Cleaned user config to `LaneCoverDebug=0`, `Sudden=0`, `Hidden=0`.
- **Marathon in-game verification status**: Verified 1 → 2 → 3 consecutive transitions (23:26 session, wrapping from end of list back to start, each song loading chart/BGM/BGA properly). Esc abort, completion banner, auto-advance, and pause abort remain **unverified**.
- **Open issue**: User reported "chart feels slightly off" (specific symptoms unverified). None of the 15 charts use time signature changes (`02`), BPM changes (`03`/`08`), or STOP (`09`), so lack of parser speed-change support is not the cause.

## 2026-10-11 Update: Toggle Custom Note Skins (`CustomNotes`) (v1.2.0)

- **Added**: Toggle note skin replacement via `CustomNotes` in `config.txt` (alias `EnableCustomNotes`, default 1). When 0, `NoteSpriteHook.GeneratePostfix` exits immediately, skipping both sprite replacement and renderer recovery (`SetNativeSize`) so behavior matches vanilla. Reloaded on play scene entry like other settings, taking effect from the next song without restarting.
- If missing in an existing `config.txt`, `AppendSectionsMissingFrom` appends it automatically. Added `CustomNotes=1` directly to the user's game folder `config.txt`.
- Also updated documentation: Fixed outdated Section 6 in `INSTALL_AND_LAYOUT.md` stating "config is loaded once at startup" (changed in v1.1.0 to reload per play scene entry).
- **Verification**: `dotnet build` succeeded (0 warnings), 7 `sxtg2.LogicTests` passed, deployed to game `Mods/`. In-game verification **incomplete** — setting `CustomNotes=0` and entering a song should restore default notes.

## 2026-10-11 Fix: Note Skins (`CustomNotes`) Not Applying to Any Notes (v1.2.0)

- **Symptom**: Note skin feature ported from InventoryPopup on 2026-07-18 was not visible in-game. Startup logs showed PNGs in `CustomNotes` loaded properly (`blue`, `red`), yet all in-game notes remained default sprites.
- **Cause**: Right after porting (`14fe077`), rules matched InventoryPopup, but in v0.1.3 commit (`12348f5`) when merging into `Loaders/CustomNoteLoaders.cs`, the matching rules changed and regressed:
  - `ExtractNoteType` changed from checking whether the note name contains `_blue` to slicing between the first and second underscores. Actual note names look like `_Blue(Clone)`, extracting `Blue(Clone)`, which matched no PNG so `shortNote` was always null.
  - Tail/hold body lookup changed from documented rules (`BlueTail`/`TailBlue`/`Tail`/`TailNote`, `BlueHold`/...) to `blue_tail`/`tailNote`, and fell back to the main note sprite instead of keeping vanilla.
  - Gate → Blue fallback was also dropped.
- **Fix**: Restored `CustomNoteSpriteLoader` matching rules to the InventoryPopup original and documented rules (`INSTALL_AND_LAYOUT.md` Section 5). Note type is detected by case-insensitive containment of `_blue`/`_red`/`_gate`, and tail/hold search follows `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → shared name, leaving vanilla intact if none exist. `NoteSpriteHook` now passes the already-extracted note type. Updated implementation file paths in docs to the merged files.
- **Verification**: `dotnet build` succeeded (0 warnings), 7 `sxtg2.LogicTests` passed, deployed to game `Mods/`. In-game verification **complete** (user confirmed) — since `CustomNotes` currently has only `blue.png`/`red.png`, LL/RR (blue), gate (blue fallback), and LT/RT (red) notes change, while L/R (white) notes and hold tails/bodies stay default.

## 2026-08-03 Update: MusicSelect Confirm Window Enter Flow & Shii Character Investigation

- **Investigated**: Traced the actual method chain invoked when pressing Enter (`SixtarInput.A`, keyboard `KeyCode.Return`) on the Music Select screen via diagnostic Harmony hooks in-game.
- **Confirmed call chain**:
  ```text
  InputListenerForPC.Update()
   -> ManagerMusicSelect.<GetKeyMap>b__77_6() (keymap delegate)
   -> ManagerMusicSelect.OpenConfirmWindow(bool willFetchKey = true)
   -> ConfirmWindow.ActiveCharacterLayer(willFetchKey)
   -> characterLayer.SetActive(willFetchKey)
  ```
  The single `willFetchKey` parameter of `OpenConfirmWindow` simultaneously controls whether `FetchKeyMap()` is called, `Startable`, and `ActiveCharacterLayer` (when called with `false` in the tutorial flow, the confirm window opens with Shii hidden — `ManagerMusicSelect.cs:209`).
- **Shii character findings**: Under `confirmWindow.characterLayer` ("Operator Layer" object), a Live2D Cubism model `SHII_MODEL_211103` always exists as a child (pre-placed in the editor, not `Instantiate`d at runtime). `ActiveCharacterLayer` simply toggles it with `SetActive`; once active, eye blinking and physics sway are driven internally by Live2D SDK's `CubismUpdateController` gathering `ICubismUpdatable` components (`CubismEyeBlinkController`, `CubismPhysicsController`, `CubismExpressionController`, etc.) in `LateUpdate()` — independent of game logic.
- **Actual asset location**: Located in Unity `Resources`, not AssetBundles. `Assets/Resources/L2DCharacter/SHII_MODEL_211103/` contains `.moc3`/`.model3n`/textures and `IDLE`/`CLEAR_1`/`CLEAR_1_JP_0~2`/`CLEAR_2_FC`/`CLEAR_2_PB`/`CLEAR_IDLE`/`FAILED`/`FAILED_IDLE` motion files. Compiled into `resources.assets`, with instances in both `level8` (MusicSelect scene) and `level12` (Result scene) — used for clear/fail reactions on the result screen as well as the confirm window.
  (Note: `ManagerMusicSelect.instantiateOperatorCharacter(opCharID, opCharLayer)` uses `Resources.Load<GameObject>("Rhythm Game Part/Operators/" + opCharID)`, which appears to be a separate loader from Shii's actual path (`L2DCharacter/...`) and was never logged during this investigation — Shii does not go through this path.)
- **Diagnostic hooks added (removed in v1.5.0)**: `ManagerMusicSelectHook.OpenConfirmWindowPostfix` (+`LogCharacterLayer`/`LogHierarchy`), `InstantiateOperatorCharacterPostfix`, `OperatorCharacterHook` (`SetUp`/`ShowDialogue`), and `ManagerResultHook` in `Features/MusicSelectFeature.cs` were removed in v1.5.0.
- **Verification**: `dotnet build` succeeded (0 warnings), deployed to game `Mods/`, all findings confirmed via in-game logs.

## Planned: Custom Shii Live2D Model Replacement

- Planning to replace Shii (`SHII_MODEL_211103`, `Assets/Resources/L2DCharacter/SHII_MODEL_211103/`) on the confirm/result screens with another Live2D model.
- Because the model is pre-placed on `ConfirmWindow.characterLayer` at the scene level rather than dynamically loaded via `Resources.Load`, replacement requires either (a) replacing the resource files directly under the same folder structure/filenames or (b) hooking to swap the object referenced by `ConfirmWindow.characterLayer` with another prefab. Keeping the `.moc3`/texture/motion file set and replacing contents via (a) appears to be the simplest route without code changes.
- Not yet started — investigation only.

## 2026-08-03 Update: Triangle JudgmentBar Shape & Custom Grade Range Box Extensions

- **Added**:
  - `JudgmentBarShape` (0 = rectangle bar, 1 = pill capsule, 2 = triangle/diamond bar, default 0) — 100% backward compatible with legacy `JudgmentBarCapsule=1`.
  - Triangle shape generates an anti-aliased diamond/isosceles-triangle mask texture (`GetTriangleTexture`) widest at center (0ms baseline) and tapering to points at both ends (±MaxMs).
  - `JudgmentBarRangeShape` (-1 = follow track bar shape, 0 = rectangle, 1 = pill, 2 = triangle, default -1) — applies the chosen shape uniformly or independently to inner judgment range boxes (`BLUESTAR`/`WHITESTAR`/`YELLOWSTAR`) as well as the background track.
  - `JudgmentBarSide` (`Left`/`Right`/`Center`, default `Center`) — pins the judgment bar to the left/right screen edge (60px margin) or keeps default placement (vertical = left, horizontal = center).
  - **KeyViewer color customization (`KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor`)**: Configurable pressed, normal, and center GATE-pressed background colors. Supports `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A` values, and **Korean color names** (`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘색`, `민트`, etc.) via `ParseColorSetting`.
  - **Result scene operator layer logging (`ManagerResultHook`)**: Detailed diagnostic logging of operator fields, `Operator Layer` / `characterLayer`, Live2D model (`SHII_MODEL_211103`), and `OperatorCharacter` hierarchy (`LogHierarchy`) on entering `RhythmGame.Result.ManagerResult`.
- **Verification**: `dotnet build` succeeded (0 warnings), 6 `sxtg2.LogicTests` passed, `Mods/sxtg2.dll` deployed. Label stays inside screen bounds (`labelOnLeftOfBar` branch).
- Capsule shape is implemented via `GetCapsuleTexture(w, h)` in `JudgmentBarFeature.cs`, generating and caching per-size alpha mask textures (stadium shape, radius = `min(w, h) / 2`, 1px anti-aliasing via pixel-center-to-segment distance). Center line and hit ticks always remain thin straight lines.
- **Bug fix**: Existing `config.txt` files lacked `JudgmentBarCapsule`/`JudgmentBarSide` and the mod failed to append them automatically (they were missing from `AppendSectionsMissingFrom` — only `MaxScore`/`NoteSway`/`NoteSpeedChaos` were registered). Added both keys so they are automatically appended on next launch.
- **Verification**: `dotnet build` succeeded (0 warnings), 6 `sxtg2.LogicTests` passed, deployed to `Mods/sxtg2.dll`. In-game verification **incomplete** — need to play and verify capsule shape, left/right placement, and auto-append on existing `config.txt`.
- Details: `02-systems/PLAY_OVERLAY.md`, `01-user-guide/INSTALL_AND_LAYOUT.md`

## Planned: Cumulative Per-Grade Judgment Counter (BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR)

- Planned widget showing real-time cumulative counts of all 4 judgment grades during gameplay, similar to `JudgmentBar` (toggled via an `EnableJudgmentBar`-style setting).
- Data is already accumulated in vanilla `RG_PS_Judgement.JudgeCount` (`sxtg2/RhythmGame.Play/RG_PS_Judgement.cs`), of type `JudgeCounter` (`sxtg2/JudgeCounter.cs`, `int[4]` array), incremented via `JudgeCount.AddJudge(j)` in `JudgeDivergence()` on every note judgment. Directly readable by grade such as `JudgeCount[(int)EJudges.BLUESTAR]`.
- Vanilla has `RedStarCounter` (`sxtg2/RhythmGame.Play/RedStarCounter.cs`, inherits `PlayWidget`, `"Red : N"` text) for REDSTAR (miss) only, with no live widgets for BLUESTAR/WHITESTAR/YELLOWSTAR — the new widget extends this to all 4 grades.
- Likely to be drawn via `OnGUI` like `JudgmentBar`, either reusing `FastSlowMeter_OnGetJudge_Patch` (same file, hooking `RG_PS_Judgement.JudgeDivergence`) or reading `RG_PS_Judgement.Instance.JudgeCount` each frame.
- Details (code locations, implementation direction): see "Future Plan: Cumulative Per-Grade Judgment Counter" in `02-systems/PLAY_OVERLAY.md`.

## 2026-07-27 Update: Note Speed Chaos (`NoteSpeedChaos`)

- **Added**: Challenge feature giving each note a different scroll-speed multiplier (`NoteSpeedChaosHook`). `NoteSpeedChaosPerLane` chooses between "per note" (total chaos) and "per lane" (preserves order within each lane). Off by default.
- Notes overtaking one another is **intended behavior**. Unlike true SV (based on a cumulative distance function), SV is not implemented because custom songs do not use BPM changes.
- For holds, the same multiplier is applied to head and length, and the tail is recomputed as `head + length`, stretching the body proportionally. Since the mask moves, `holdTexture` compensation is also reapplied.
- Because `NoteGenerator` spawns notes at a fixed 3 seconds early regardless of speed, notes with multipliers below 1 would pop into existence mid-screen. Resolved by extending `notePreGenerateTime` to `3 / minMultiplier` in `NoteGenerator.Start` Postfix (a `private readonly` instance field writable via reflection).
- **Verification**: `dotnet build` succeeded (0 warnings), 6 logic tests passed, deployed to game `Mods/`. In-game verification **incomplete** — need to playtest whether the default multiplier range (0.6–1.8) feels right.
- Details: `02-systems/NOTE_SYSTEM.md` ("Note Speed Chaos"), `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 6)

## 2026-07-27 Update: Note Sway Effect (`NoteSway`)

- **Added**: Visual effect where notes sway side-to-side like snowflakes as they fall. `NoteSwayHook` in `Hooks/GameplayHooks.cs` shifts the **root RectTransform**'s `x` in `RG_NoteObject.CalculatePosition` Postfix. Enabled via `NoteSway` in config (off by default).
- Why push the root instead of children (`shortNote`/`holdMask`/`tailNote`): a hold body is a single RectTransform and cannot curve into an S-shape, and shifting only `holdMask` slides `holdTexture` oppositely. Moving the root moves head, body, and tail as one rigid unit (user confirmed newer game versions also animate as a rigid bar).
- Sway follows a sine wave over song time, with phase seeded deterministically by `Timing` so each note sways independently and retries follow the exact same trajectory. With damping enabled, amplitude converges to 0 near the judgment line.
- Judgment only compares against `Note.timing`, so this effect has zero impact on accuracy.
- **Verification**: `dotnet build` succeeded (0 warnings), 6 logic tests passed, deployed to game `Mods/`. In-game verification **incomplete** — if the `Lane` prefab has `RectMask2D`, large amplitudes may clip notes, which cannot be checked from code alone and needs visual adjustment.
- Details: `02-systems/NOTE_SYSTEM.md` ("Note Sway Effect"), `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 6)

## 2026-07-27 Update: Configuring Score Cap via Config File

- **Added**: Allows specifying the max score cap via `MaxScore` in `SaveCustomKey/config.txt`. A new Harmony Transpiler hook `JudgeScoreMaxHook` (`Hooks/GameplayHooks.cs`) replaces the hardcoded `1000000f` literal inside `RG_PS_Judgement.Update()` / `CalculateJudgeScore(float)`.
- Instead of baking a constant, replaces it with a `GetMaxScore()` call so the latest config value is always read regardless of config-load and patch order. If `MaxScore` is the default, `Prepare()` returns `false` and attaches no patch at all.
- Older `config.txt` files lacking `MaxScore` automatically get the default line appended at the end.
- **Verification**: `dotnet build` succeeded (0 warnings), 6 logic tests passed, deployed to game `Mods/`. Whether the in-game score cap actually changes is **unverified** — needs testing with a modified value.
- Details: `02-systems/SCORE_SYSTEM.md` ("Score Cap Configuration"), `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 6)

## 2026-07-26 Update: Play Scene KeyViewer (v0.1.4)

- **Added**: Overlay at the bottom-center of the play scene showing real-time input state for 7 lanes (`LT LL L GATE R RR RT`). New file `Features/KeyViewerFeature.cs`, invoked from `Main.OnUpdate()/OnGUI()`.
- Key labels are read from `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()`, so remapping keys in game settings is reflected automatically. Input is polled directly via `Input.GetKey()` — `ManagerPlay.LaneTouchStates` does not update while paused or when the gate is closed, making it unsuitable for a key viewer.
- `EnableKeyViewer` in `config.txt` was previously parsed as a dead flag with no consumer, and now works properly.
- **Verification**: `dotnet build` succeeded (0 warnings), display verified in-game.
- Details: `02-systems/PLAY_OVERLAY.md`, `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 6)

## 2026-07-26 Fix: JudgmentBar Mismatched Actual Game Judgments (v0.1.4)

- **Symptom**: Displayed ms values were accurate, but colors and labels did not match the actual judgment grade.
- **Cause**: JudgmentBar **hardcoded** `±30ms = Perfect` and `±70ms = Great`. Actual ranges are injected by `ManagerPlay.Set()` per difficulty via `JudgeBalancer.BalanceList[(int)lv]`, differing across Comet 72ms / Nova 54ms / SuperNova·Quasar 36ms (for BLUESTAR). Thus hardcoded thresholds matched no difficulty, and a 50ms BLUESTAR in Comet appeared as FAST/SLOW on the bar.
- **Fix**:
  - Instead of guessing tick color from error magnitude, use the `EJudges` value passed to `OnGetJudge` directly (BLUESTAR blue / WHITESTAR white / YELLOWSTAR yellow / REDSTAR red).
  - `JudgmentBar.RefreshJudgeRange()` reads `RG_PS_Judgement.JudgeRange` at runtime to scale background boxes and total bar width automatically to the difficulty.
  - Changed error text to 1 decimal place + grade name (`+32.4 ms · BLUESTAR (FAST)`), resolving the 1ms mismatch against the game's `Mathf.Floor` display caused by `F0` rounding.
- **Left unresolved**: `OnGetJudge` broadcasts to all `PlayWidget` instances via `WidgeInvoke`, and `JudgeTextViewer` did not override the 2-argument version, allowing a single hit to register twice. Visual bar rendering wasn't affected (identical values drew on top), but result-screen stats would need hooking `RG_PS_Judgement.TryJudgeShortNote` (once per note).
- **Verification**: `dotnet build` succeeded (0 warnings), verified grade colors display properly in-game.
- Details: `02-systems/PLAY_OVERLAY.md`

## 2026-07-18 Update: Ported Note Skin Feature from InventoryPopup Mod

- **Background**: Request to integrate the custom note sprite (skin) replacement feature from separate repo `H:\source\repos\InventoryPopup` into `sxtg2-mod`.
- **Ported**: Hook `RhythmGame.NoteGenerator.Generate` → apply PNG sprites from `CustomNotes` to `shortNote`/`tailNote`/`holdTexture` on the generated `RG_NoteObject` → force-refresh UI renderer. New files: `Loaders/CustomNoteSpriteLoader.cs`, `Hooks/Note/NoteSpriteHook.cs`, `Helpers/UI/NoteRendererRecovery.cs`.
- **Not ported**: Diagnostic code from `InventoryPopup` (indiscriminately hooking all public methods for logging, `NoteAnalyzer`/`SceneAnalyzer`/`UIRendererAnalyzer`, `Setter_NoteSpeed` hooks, etc.) was not ported as those were analysis tools. Hardcoded game path (`H:\Sixtar Gate STARTRAIL custom mode`) was replaced with an `Application.dataPath`-based dynamic path per `sxtg2` convention.
- **Verification**: `dotnet build` succeeded (0 warnings). In-game behavior not yet tested — needs testing with PNGs in `CustomNotes`.
- Details: `02-systems/NOTE_SYSTEM.md` ("Note Skins"), `02-systems/HOOK_SYSTEM.md` (`NoteSpriteHook`), `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 5, `CustomNotes` folder rules)

## 2026-07-18 Update: SaveCustomKey Folder Creation Logic

- Added automatic creation of `{Game Install Folder}\SaveCustomKey\` on mod initialization (`Helpers/SaveCustomKeyFolderHelper.cs`). No code yet reads/writes this folder — preparatory step for future custom key preset import/export.
- Details: `01-user-guide/INSTALL_AND_LAYOUT.md` (Section 6)

## 2026-07-18 Fix: "Error cleaning up scene detection mod" on Game Exit

- **Symptom**: Every time the game exited, `MelonLoader\Latest.log` logged a red ERROR line: `Operation is not valid due to the current state of the object.` during scene detection mod cleanup.
- **Root cause**: Stack trace revealed `InvalidOperationException` from `System.MulticastDelegate.RemoveImpl` → `SceneManager.remove_sceneLoaded`. A runtime-level quirk in Unity's legacy Mono runtime when unsubscribing static events during `OnApplicationQuit`, not a mod logic bug.
- **Assessment**: `SceneDetector.Cleanup()` was only called from `Main.OnApplicationQuit()`, and unsubscribing at process exit has no effect (`sceneLoaded` will never fire again). It was touching a fragile Mono internal path for zero benefit.
- **Fix**: Instead of lowering log level or swallowing exceptions, removed the pointless `Main.OnApplicationQuit()` and `SceneDetector.Cleanup()` completely.

## 2026-07-18 Fix: Custom Chart Score / Clear Sound Timing Bug

- **Symptom**: `Clear_FullCombo`/`Clear_Normal` played before a custom chart finished (or at odd times).
- **Root cause**: `SXGTData.totalNotes`/`totalNoteWithTicks` kept the donor (cloned) track's note counts, and `CustomChartInjector` only replaced `laneData` without updating those count fields. Because score calculation (`JudgeScore`) and song-end detection (`elapsedNote >= totalNoteWithTicks`) rely entirely on them, differing note counts between custom chart and donor track caused miscalculation.
- **Previous (ineffective) attempts**: Adjusting `maxScore`/`MaxScore` to `-1` was meaningless since the scoring formula never referenced it, and temporarily hooking clear sound to `KeyBlue_Tam` only masked the symptom.
- **Fix**: Made `CustomChartInjector` count successfully injected notes directly (excluding lanes 9/10, adding `tickLength` for hold notes) and overwrite `SXGTData.totalNotes`/`totalNoteWithTicks` right after injection. Verified in-game.
- **Follow-up**: After fixing the root cause, confirmed in-game that the `KeyBlue_Tam` workaround for `Clear_FullCombo`/`Clear_Normal` was no longer needed. Deleted the clear-sound replacement hooks on `SoundObject.Play`/`PlayAndDestroy` and removed the full `Resources` scan at boot.
- Details: `02-systems/SCORE_SYSTEM.md`, `01-user-guide/TROUBLESHOOTING.md` (Item 5)

## Recent Cleanup Details

- Removed unused/inactive C# files:
  - `NumberInterpolatorHook`
  - `CustomAlbumManager`
  - `DictionaryHelper`, `InitReport`, `ResourceManagerHelper`
  - `NoteGroupProcessor`, `NoteMatcher`, `NoteDataExtractor`
  - `Models/*`, `Manipulators/*`
- Removed diagnostic hooks:
  - `SXGTReaderHook.*`
  - `MusicSelectAnalyzer.Diagnostics`
  - `SXGTDataHook.Diagnostics`
- Removed initial diagnostic scan:
  - `InitialMediaFileScanner`
- Consolidated duplicate responsibilities:
  - Added `BmsFileResolver`
  - Unified BMS extensions and file selection rules
- Removed unnecessary warnings:
  - Removed `ManagerPlay.targetBestScore` adjustment
- 2026-07-18 dead-code cleanup:
  - Deleted `HighscoreMeterHook` and `SoundObjectClipAccessor`
  - Deleted ineffective `maxScore` adjustment in `SXGTDataHook.Score`
  - Deleted forced ESC pause invocation/search code
  - Kept only custom jacket application after vanilla `PauseGame`

## Current Core Flow

```text
MusicSelect
  -> TrackDataAnalyzer injects custom TrackData
  -> ManagerMusicSelectHook handles selected track / thumbnail / preview

PlayLoading / PlayStart
  -> TextHook or CustomPlayStartupFlow loads BMS
  -> BmsFileResolver selects BMS file
  -> BmsParser parses it
  -> CustomChartInjector prepares note generation

SXGTData / ManagerPlay
  -> SXGTDataHook removes original notes
  -> CustomChartInjector injects custom notes into laneData
  -> BGAPlayerHook/BGMPlayerHook replace media
  -> BGABGMSyncHook synchronizes BGA/BGM
```

## Remaining Caveats

- `"커스텀 차트"` text detection via `TextHook` is still a broad hook.
- `MusicSelectAnalyzer` still performs some full-scene searches.
- `FindObjectsOfType`-based lookups remain due to modding constraints, so hot-path frequency should continue to be monitored.
- Some detailed docs in `02-systems/` may still retain descriptions of older code.
