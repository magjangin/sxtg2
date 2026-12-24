[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PLAY_OVERLAY.md) · [English](PLAY_OVERLAY.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/PLAY_OVERLAY.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/PLAY_OVERLAY.md)

> This is a translation of the Korean document.

# Play Overlays (JudgmentBar / KeyViewer)

Describes the two overlays drawn with IMGUI (`OnGUI`) over the play scene. Because they draw directly in MelonLoader's `OnGUI` callback without touching the game's UI canvas, they do not interfere with the original UI hierarchy.

- Implementation: `sxtg2-mod/Features/JudgmentBarFeature.cs`, `sxtg2-mod/Features/KeyViewerFeature.cs`
- Entry point: `OnUpdate()` / `OnGUI()` in `sxtg2-mod/Main/Main.cs`
- Visibility: `EnableJudgmentBar`, `EnableKeyViewer` in `SaveCustomKey/config.txt` (see `01-user-guide/INSTALL_AND_LAYOUT.md` Section 6 for full config details)

Both overlays update and render only when `AutoPlayHook.IsPlayScene` is true and the game is not paused (`ManagerPlay.Instance.isOnPause`). This flag is evaluated by `Main.UpdatePlaySceneState()` via `ConfigValueParser.IsPlaySceneName()`, excluding the `PlayLoading` scene.

---

## 1) JudgmentBar

Leaves a tick on the scale for each hit's actual timing error (ms) and displays the last hit's value as text.

### Data Source

When a note judgment is finalized, the game broadcasts the result to every `PlayWidget`:

```text
RG_PS_Judgement.TryJudgeShortNote(judgeTime, note)
  judgeTime -= userData.adjustSync / 1000      // Apply user sync offset
  -> ManagerPlay.WidgeInvoke(pw => pw.OnGetJudge((EJudges)i, note.timing - judgeTime))
```

`FastSlowMeter_OnGetJudge_Patch` hooks `OnGetJudge(EJudges, float)` as a Postfix to receive the **judgment grade (`EJudges`)** and **error (seconds)**. Thus, the ms shown on screen is the exact value the game used for judgment, with sync offset already applied.

The sign convention matches vanilla `FastSlowMeter` — **positive = FAST (early hit)**, negative = SLOW.

### Judgment Ranges Vary by Difficulty

Colors and ticks are not hardcoded constants; they follow the actual judgment ranges injected by the game. `ManagerPlay.Set()` passes per-difficulty `JudgeBalancer.BalanceList[(int)lv]` via `RG_PS_Judgement.SetJudgeRange()`, and `JudgmentBar.RefreshJudgeRange()` reads `ManagerPlay.Instance.judgeModule.JudgeRange` in ms on scene entry and song start (`ManagerPlay.FetchBMSToModules` Postfix). On scene transitions, `JudgmentBar.Reset()` clears history and ranges.

| Difficulty | BLUESTAR | WHITESTAR | YELLOWSTAR | REDSTAR |
| --- | --- | --- | --- | --- |
| Comet | 72ms | 119ms | 170ms | 204ms |
| Nova | 54ms | 102ms | 153ms | 204ms |
| SuperNova / Quasar | 36ms | 85ms | 136ms | 187ms |

On frames before the judge module is ready, SuperNova/Quasar values are used as fallback.

### Display Rules

- Tick color: matches the game's judgment grade — BLUESTAR blue / WHITESTAR white / YELLOWSTAR yellow / REDSTAR red
- Background boxes: overlays BLUESTAR / WHITESTAR / YELLOWSTAR boundaries
- Total bar span: auto-scaled to the REDSTAR boundary (= max judgeable error)
- Text: `+32.4 ms · BLUESTAR (FAST)` format (1 decimal place)
- Ticks and text fade out gradually over 1.5 seconds.
- The newest judgment is brighter and longer for 0.12 s, then returns to its grade color (v1.7.0). Its position never moves.
- Placement: vertical bar on left (`x=60`) when `JudgmentBarVertical=1`; horizontal bar centered when `0`
- Shape: `JudgmentBarShape` selects `0` (rectangle bar), `1` (pill/capsule), or `2` (triangle/diamond).
  - 100% backward compatible with legacy `JudgmentBarCapsule=1`.
  - Triangle shape generates an anti-aliased diamond mask texture (`GetTriangleTexture`) widest at center (0ms) and tapering to points at both ends (±MaxMs).
  - `JudgmentBarRangeShape` (`-1` = follow track, `0` = rectangle, `1` = pill, `2` = triangle) lets inner grade range boxes (BLUESTAR/WHITESTAR/YELLOWSTAR) match or differ from the track bar.
- Side placement: `JudgmentBarSide` selects `Left` (left screen edge, 60px margin), `Right` (right screen edge, 60px margin), or `Center` (default — vertical bar on left as before, horizontal bar centered). When a vertical bar is on `Right`, hit text labels automatically attach to the left of the bar so they stay on screen.

### Future Plan: Cumulative Per-Grade Judgment Counter

**Planned**: Add a widget displaying real-time cumulative counts of all 4 grades (BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR) during play (toggled via an `EnableJudgmentBar`-style option).

- Data is already accumulated in vanilla: `RG_PS_Judgement.JudgeCount` (`sxtg2/RhythmGame.Play/RG_PS_Judgement.cs`) is of type `JudgeCounter` (`sxtg2/JudgeCounter.cs`, `int[4]` array), incremented via `JudgeCount.AddJudge(j)` in `JudgeDivergence()` on each note judgment. Readable per grade via `JudgeCount[(int)EJudges.BLUESTAR]`, etc.
- Vanilla includes `RedStarCounter` (`sxtg2/RhythmGame.Play/RedStarCounter.cs`, inherits `PlayWidget`, `"Red : N"` text) for REDSTAR (miss) only, with no live widgets for BLUESTAR/WHITESTAR/YELLOWSTAR — the new widget extends this concept to all 4 grades.
- Likely drawn in `OnGUI` like `JudgmentBar`, either reusing `FastSlowMeter_OnGetJudge_Patch` (same file, hooking `RG_PS_Judgement.JudgeDivergence`) or reading `RG_PS_Judgement.Instance.JudgeCount` every frame.

### Precision Limit (Vanilla Game Behavior)

`ManagerPlay.CurTime` is computed from `Time.time` rather than an audio clock (`CurTime = Time.time - SumPausedTime - playSceneStartTime`), and key input is polled in `Update`. Consequently, judgment timestamps are quantized to frame intervals (~16.7ms at 60fps). Displayed ms values are exact in the sense of "matching the game's own judgment," not sub-frame physical accuracy.

### Preventing Duplicate Registration (`BindingFlags.DeclaredOnly`)

`OnGetJudge` is broadcast to **all `PlayWidget` instances** via `WidgeInvoke`. Previously, because `JudgeTextViewer` did not override the 2-argument version, the inherited base method `PlayWidget.OnGetJudge(EJudges, float)` was also matched, allowing a single hit to register multiple times. In v1.5.0, `BindingFlags.DeclaredOnly` was added to `FastSlowMeter_OnGetJudge_Patch.TargetMethods` so only `FastSlowMeter.OnGetJudge(EJudges, float)` is hooked once.

---

## 2) KeyViewer

Displays real-time input state for the 7 lanes at the bottom center of the play scene.

### Lane Layout

From left to right on screen: `LT LL L GATE R RR RT` (`SixtarInput.RhythmGame_*`). This differs from the internal `LaneIndex` order; KeyViewer follows the visual on-screen order.

### Key Labels

Reads actual `KeyCode` bindings from `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()`, so remapping keys in game settings updates the labels automatically. On scene change, `KeyViewer.Reset()` clears the cache and reloads on the next poll.

Labels are abbreviated such as `Alpha1` → `1`, `Space` → `SPC`, `LeftShift` → `LSFT`, and unbound lanes (`KeyCode.None`, e.g., unused GATESUB) display a dimmed `-`.

### Input Detection

`KeyViewer.Poll()` in `Main.OnUpdate()` polls `Input.GetKey()` directly. It does not use `ManagerPlay.LaneTouchStates` because that array does not update while paused (`isOnPause`) or while the gate is closed (`gear.IsGateOpened == false`), leaving keys stuck false. A key viewer should reflect raw physical input.

### Display Rules and Color Customization

- A key lights up at once when pressed. On release it dims at once, then the rest of the glow fades over 0.12 s (v1.7.0).
- Box size `44×44`, spacing `6`, `56px` above screen bottom
- Custom colors configurable in `config.txt`:
  - `KeyViewerPressedColor`: Normal note key pressed background (default `#26BFD9D9` / cyan)
  - `KeyViewerNormalColor`: Unpressed background (default `#141414A6` / semi-transparent dark)
  - `KeyViewerGatePressedColor`: Center GATE key pressed background (default `#FF4081E6` / magenta)
- Supported color formats:
  - HEX codes: `#00FFCC`, `#26BFD9D9`
  - RGBA numbers: `255,128,0`, `0.15,0.75,0.85,0.85`
  - **Korean color names**: `시안` (cyan), `마젠타` (magenta), `노랑` (yellow), `빨강` (red), `파랑` (blue), `초록` (green), `흰색` (white), `검정` (black), `주황` (orange), `보라` (purple), `분홍` (pink), `하늘색` (sky blue), `민트` (mint), etc.
- Because KeyViewer draws after JudgmentBar in render order, KeyViewer appears on top if they overlap. (With default coordinates, they only overlap with a vertical bar below `868×500` or with a horizontal bar below `224px` window height.)
