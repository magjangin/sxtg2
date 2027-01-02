[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/INSTALL_AND_LAYOUT.md) · [English](INSTALL_AND_LAYOUT.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/01-user-guide/INSTALL_AND_LAYOUT.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/01-user-guide/INSTALL_AND_LAYOUT.md)

> This is a translation of the Korean document.

# Installation and Folder Layout Guide (sxtg2)

This document explains "what goes where" based on **minimal rules + actual code search scope**.

## 1) Installation (`Mods`)

- Build output: `sxtg2-mod\bin\Debug\sxtg2.dll`
- Install location: `{Game Install Folder}\Mods\sxtg2.dll`
- `build.bat` automatically copies to the path above (if your game path differs, only change `GAME_PATH` at the top; the repo path is resolved from the batch file location).

## 2) `hwa` Folder (Required)

Currently `sxtg2` does not automatically create the `hwa` folder (note: `Main.OnInitializeMelon` in newer builds creates it on startup, or create it manually if absent).  
Please create the folder directly at:

- `{Game Install Folder}\hwa\`

## 3) Recommended Folder Layout (Album Folders)

`sxtg2` treats **first-level subfolders under `hwa` as "album folders"** and uses them for `DisplayName`/`trackId`-based track matching.

Example:

```text
{Game Install Folder}\hwa\
  \Album_A\
    trackinfo.txt
    <trackId>.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
  \Album_B\
    ...
  \(root files - optional)\
    any.bms
    any.mp4
    any.ogg
```

## 4) Resource File Rules (Summary)

### BMS

- Extensions: `.bms`, `.bme`, `.bml`
- Initial scan (for stats/defaults) checks only the `hwa` root + album folders (1 level).
- At play time, track-based lookup tries album-folder matching first.

### BGA

- Extension: `.mp4`
- Album folder first; falls back to `hwa` root if absent.

### BGM

- Extensions: `.ogg`, `.mp3`, `.wav`
- Priority: OGG → MP3 → WAV (first file in folder)

### Preview

- `demo.ogg` first; falls back to `music.ogg` if absent (with per-extension fallbacks)
- Implementation reference: `ManagerMusicSelectHook.Preview.cs`.

### TrackInfo (`txt`)

- Track metadata such as title, artist, and difficulty can be provided per album folder.
- See `sxtg2-mod/Loaders/TrackInfoParser.cs` and `sxtg2-mod/Features/TrackDataAnalyzer.cs`.

## 5) `CustomNotes` Folder (Optional, Custom Note Skins)

- Path: `{Game Install Folder}\CustomNotes\`
- Created automatically on mod initialization if missing (`CustomNoteSpriteLoader` in `Loaders/CustomNoteLoaders.cs`).
- Can be disabled with `CustomNotes=0` in `config.txt` (reverts to vanilla notes without deleting PNGs). See Section 6.
- **Selecting from the in-game Inventory** (v1.4.0): If at least one note PNG exists, a `"Custom Notes"` entry appears at the end of Inventory → Note Settings → Note Skin list. Highlighting it equips it (`CustomNotes=1`), and moving to another skin unequips it (`CustomNotes=0`). The mod updates the `CustomNotes` line in `config.txt` automatically.
  - Custom notes are **layered on top of the `Default` skin**. Notes without a PNG (e.g., white notes) and hit effects use `Default`.
  - The game save (`noteSkin`) always stores `Default`, so uninstalling the mod will not break your save.
  - Adding `Thumbnail.png` sets the list slot icon (square recommended; not used as a note sprite). Otherwise a question-mark icon is shown.
  - Turning on `CustomNotes=1` manually in `config.txt` still overlays on top of whatever skin is currently equipped, as before.
- Filename rules (case-insensitive, PNG only):
  - `Blue.png`, `Red.png` — Main notes. Keeps vanilla sprite if missing (no fallback)
  - `Gate.png` — Gate note. Falls back to `Blue.png` if missing
  - Tail notes (hold ends): Searches `RedTail`/`TailRed`, `BlueTail`/`TailBlue`, `GateTail`/`TailGate` first, then shared `Tail`/`TailNote`. Leaves vanilla if none exist (no fallback)
  - Hold bodies: Searches `RedHold`/`HoldRed`, `BlueHold`/`HoldBlue`, `GateHold`/`HoldGate` first, then shared `Hold`/`HoldTexture`. Leaves vanilla if none exist (no fallback)
- Implementation: `Loaders/CustomNoteLoaders.cs` (`CustomNoteSpriteLoader`, `NoteRendererRecovery`), `Hooks/GameplayHooks.cs` (`NoteSpriteHook`), `Features/CustomNoteSkinFeature.cs` (inventory entry).
- For the full flow, see the "Note Skins (Custom Sprites)" section of `02-systems/NOTE_SYSTEM.md`.

## 6) `SaveCustomKey` Folder (Mod Config File)

- Path: `{Game Install Folder}\SaveCustomKey\config.txt`
- On mod initialization, `SaveCustomKeyConfig.Initialize()` (`Helpers/ModHelpers.cs`) creates and reads the folder and config file. Settings are reloaded at game startup and **every time you enter a play scene**, so editing and saving while the game is running takes effect from the next song (including retries). It does not change mid-song.
- Value formats are flexible: `1`/`0`, `true`/`false`, `on`/`off`, `켜짐`/`꺼짐` are all recognized. Lines starting with `#` or `//` are comments. Numeric fields may end with `%`.
- **The file is divided into category sections (`# ===== [Name] =====`)** (v1.4.0). Legacy flat-list files are reorganized into sections on game launch with values preserved, leaving the original as `config.txt.bak`. Even if already sectioned, missing entries are filled with defaults in the same way (at game launch only — never rewritten during per-song reloads). Custom comments remain only in `.bak`.
- Unknown setting names are ignored with a warning log. Out-of-range or non-numeric values also log a warning and keep their default.

### [Play]

| Key | Default | Description |
| --- | --- | --- |
| `AutoPlay` | `0` | Auto play |
| `AllPerfect` | `0` | Forces all judgments to BLUESTAR |
| `BlockSave` | `1` | Blocks best score / leaderboard saving |
| `MaxScore` | `1000000` | Score cap (max score baseline). Alias `ScoreLimit`. IL patch is applied only when not `1000000` (`02-systems/SCORE_SYSTEM.md` "Score Cap Configuration") |

### [JudgmentBar]

| Key | Default | Description |
| --- | --- | --- |
| `EnableJudgmentBar` | `1` | Shows real-time judgment bar. Alias `JudgmentBar` |
| `JudgmentBarVertical` | `1` | Judgment bar orientation (1 = vertical, 0 = horizontal) |
| `JudgmentBarShape` | `0` | Judgment bar shape (0 = rectangle, 1 = pill capsule, 2 = triangle). Legacy `JudgmentBarCapsule=1` also maps to capsule |
| `JudgmentBarRangeShape` | `-1` | Inner range box shape (-1 = follows judgment bar shape) |
| `JudgmentBarSide` | `Center` | Side placement (`Left`/`Right`/`Center`). Alias `JudgmentBarPosition` |

### [KeyViewer]

| Key | Default | Description |
| --- | --- | --- |
| `EnableKeyViewer` | `1` | Shows real-time key viewer. Alias `KeyViewer` |
| `KeyViewerPressedColor` | `#26BFD9D9` | Color when pressed. Supports `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A`, Korean color names (e.g., `시안`, `마젠타`) |
| `KeyViewerNormalColor` | `#141414A6` | Color when unpressed |
| `KeyViewerGatePressedColor` | `#FF4080E6` | Color when GATE key (center lane 4) is pressed |

### [Note Sway] / [Note Speed Chaos]

| Key | Default | Description |
| --- | --- | --- |
| `NoteSway` | `0` | Notes sway side-to-side like snowflakes while falling. Alias `EnableNoteSway` |
| `NoteSwayAmplitude` | `12` | Sway amplitude (pixels) |
| `NoteSwaySpeed` | `0.8` | Sway speed (cycles per second) |
| `NoteSwayDamping` | `1` | Dampens sway as notes approach the judgment line |
| `NoteSwayDampingTime` | `0.4` | Seconds before reaching judgment line to start damping |
| `NoteSpeedChaos` | `0` | [Challenge] Gives each note a different scroll speed. Alias `EnableNoteSpeedChaos` |
| `NoteSpeedChaosMin` | `0.6` | Minimum speed multiplier (1 = normal speed) |
| `NoteSpeedChaosMax` | `1.8` | Maximum speed multiplier (swapped if smaller than Min) |
| `NoteSpeedChaosPerLane` | `0` | 1 = per lane, 0 = per note speed variation |

`NoteSway` and `NoteSpeedChaos` have zero effect on judgment (judgment only checks timing). See "Note Sway Effect" and "Note Speed Chaos" in `02-systems/NOTE_SYSTEM.md`.

### [Custom Note Skin]

| Key | Default | Description |
| --- | --- | --- |
| `CustomNotes` | `1` | Replaces note skins with PNGs in `CustomNotes` (0 = vanilla notes). Alias `EnableCustomNotes`. Updated automatically when selecting "Custom Notes" in inventory (Section 5) |

### [Sudden / Hidden]

All positions are measured with **judgment line = 0%, top screen edge where notes spawn = 100%**.

| Key | Default | Description |
| --- | --- | --- |
| `Sudden` | `0` | [Challenge] Hard cover percentage from top (%, 0–90). Notes appear late. Alias `SuddenPlus` |
| `Hidden` | `0` | [Challenge] Hard cover percentage near judgment line (%, 0–90). Notes vanish before hitting. Alias `HiddenPlus` |
| `LaneCoverSoftness` | `24` | Blur width along the cover edge (pixels, 0 = razor sharp) |

- If `Sudden + Hidden` exceeds 90, `Hidden` is reduced.

### [Fade In / Fade Out]

| Key | Default | Description |
| --- | --- | --- |
| `FadeIn` | `0` | [Challenge] Fade In: falling notes gradually appear (1 = on) |
| `FadeInStart` | `100` | Position (%) where appearance starts. 100 = from screen edge |
| `FadeInLength` | `20` | Span (%) over which notes fade from transparent → opaque |
| `FadeOut` | `0` | [Challenge] Fade Out: notes approaching judgment line gradually disappear (1 = on) |
| `FadeOutStart` | `20` | Position (%) where disappearance starts |
| `FadeOutLength` | `20` | Span (%) over which notes fade from opaque → transparent. Defaults (20, 20) vanish right at the judgment line |

- Example: `FadeIn=1`, `FadeInStart=70`, `FadeInLength=30` → top 30% (70–100%) is invisible, fading in from 70% to become fully opaque at 40%. `FadeOut=1`, `FadeOutStart=40`, `FadeOutLength=30` → fades out starting at 40% and vanishes completely at 10%.
- When Sudden (or Hidden) is also enabled on the same side, **whichever boundary covers more is used**. Example: `Sudden=30` (hides above 70%) + `FadeInStart=90`, `FadeInLength=30` → notes emerge transparently at 70% and become fully visible at 60%.
- If length exceeds start position, it ends at the judgment line (0%).
- If the combined visible region across Sudden/Hidden/Fade is narrower than 10%, Fade In/Out is disabled with a warning. If Fade Out starts before Fade In finishes (notes never reach full opacity), only a warning is logged.

### [Custom Song Marathon] / [Diagnostics]

| Key | Default | Description |
| --- | --- | --- |
| `CustomMarathon` | `0` | Custom Song Marathon: Enter on result screen starts the next custom song immediately, returning to list after playing every song once (Section 7). Alias `EnableCustomMarathon` |
| `CustomMarathonAutoNext` | `0` | Seconds on result screen before auto-advancing during marathon (0 = only when Enter is pressed) |
| `LaneCoverDebug` | `0` | Draws Sudden/Hidden/Fade guide lines on screen (red = judgment line, cyan = cover edge, lime = fade end) |
| `SmokeTest` | `0` | Unattended check. Set to 1 and start the game: with the sound muted it plays one custom song by itself through to the result screen and logs `[SmokeTest] PASS`/`FAIL`. Nothing is saved. Set it back to 0 afterwards (read only at game start) |

- **`Sudden`/`Hidden`/`FadeIn`/`FadeOut` reset to 0 (off) every time the game starts.** When the mod loads, it resets both in-memory values and those lines in `config.txt` to 0 (preserving all other lines, comments, encoding, and line endings). Fade positions and lengths (`FadeInStart`, etc.) are preserved, so toggling `FadeIn=1` after launching applies from the next song for that session.
- For JudgmentBar/KeyViewer display rules and behavior, see `02-systems/PLAY_OVERLAY.md`.
- The game's own custom key bindings are managed via `UserAccountModule.Instance.userData.customKeySetting` (inside save data, `GameSetting/KeyPresetSetting.cs`), separate from this folder. File-based key preset export/import is not yet implemented.

## 7) Custom Song Marathon (`CustomMarathon=1`)

A mode that plays custom songs consecutively **exactly once each**, without going Result → Song List → Select Next Song.

1. Set `CustomMarathon=1` in `config.txt` and start any custom song from the song list.
2. The top of the result screen shows marathon progress and the next song title. **Enter = immediately start next song**, **Esc = stop and return to list**.
3. **Order is randomized.** The song you pick first is #1, and the remaining custom songs are shuffled fresh at each marathon start with no repeats (the result screen previews the next song plus two more). Once every custom song has been played once, the final result screen shows completion and pressing Enter returns to the song list.
4. Difficulty (Comet–Quasar) and play style remain as initially chosen throughout.

- Retrying replays the same song without advancing the marathon index.
- Exiting to the song list from the in-game pause menu ends the marathon immediately.
- Setting seconds such as `CustomMarathonAutoNext=5` auto-advances from the result screen after 5 seconds (except on the final song).
- Starting an official song does not trigger marathon mode. Implementation: `Features/CustomMarathonFeature.cs`.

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
- **MelonLoader.dll**: `{Game Install Folder}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: `{Game Install Folder}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine Related
All Unity DLLs are located under `{Game Install Folder}\Sixtar Gate STARTRAIL_Data\Managed\`:

- **UnityEngine.dll**: Unity Engine core
- **UnityEngine.CoreModule.dll**: Unity Core module
- **UnityEngine.AudioModule.dll**: Audio module (BGM replacement)
- **UnityEngine.VideoModule.dll**: Video module (BGA replacement)
- **UnityEngine.UnityWebRequestModule.dll**: Web request module
- **UnityEngine.UnityWebRequestAudioModule.dll**: Audio web request module (BGM streaming)
- **UnityEngine.UnityWebRequestTextureModule.dll**: Texture web request module (thumbnail loading)
- **UnityEngine.InputLegacyModule.dll**: Input module (ESC key detection)
- **UnityEngine.ImageConversionModule.dll**: Image conversion module (thumbnail loading)
- **UnityEngine.UI.dll**: Unity UI module (text hooking)

**Project file reference**: `sxtg2-mod/sxtg2.csproj`
