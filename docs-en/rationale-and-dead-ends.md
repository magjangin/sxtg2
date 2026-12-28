[한국어](../docs/rationale-and-dead-ends.md) · [English](rationale-and-dead-ends.md) · [日本語](../docs-ja/rationale-and-dead-ends.md) · [简体中文](../docs-zh-CN/rationale-and-dead-ends.md)

> This is a translation of the Korean document.

# sxtg2 Design Rationale and Dead Ends

> Updated 2026-12-17. Collects design intent, cautions, failed attempts, and crash notes left in code comments along with their current locations (`file:line`).
> Line numbers reflect this update. After large edits, re-locate with `grep`.
> (Citations to `.cursor\skills\...` and pre-split line numbers in `GameplayHooks.cs` / `ModHelpers.cs` from earlier editions no longer exist and have been removed.)

## 1. Design Intent and Workaround Rationale

### Patch Registration and Config Reloading
- `sxtg2-mod\Main\Main.cs:15` — `[assembly: HarmonyDontPatchAll]` + `SafePatcher`: patches each class individually so one failing class does not block the rest. Removing this line applies every hook twice.
- `sxtg2-mod\Main\SafePatcher.cs:49` — Harmony wraps the real cause inside `InnerException`, so it is unwrapped when logging.
- `sxtg2-mod\Main\Main.cs:65` — On startup, logs a warning if `Application.unityVersion` is not `2020.3.9f1` (version guard only; does not block). The IL2CPP retail version is handled in the successor repository.
- `sxtg2-mod\Main\Main.cs:127` — Reloads config on every play scene entry. Retrying reloads a Play scene with the same name, which rising-edge scene-name comparison would miss.
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:267` — The max-score constant `1000000f` is an IL literal rather than a field, so it can only be changed via Transpiler. Even when using the default value, it always patches (`:282`) so live config reloads take effect.

### Custom Note Skins (`CustomNoteSkinFeature.cs`)
- `:20` — Since no real skin named "custom" exists in game assets, `userData.noteSkin` never stores a custom ID and instead writes the base skin (`Default`) ID. Whether custom notes are active is tracked by `CustomNotes` in `config.txt`.
- `:133` — Handled in a Finalizer so no custom ID remains even if the original method throws.
- `:264` — Final safeguard: restores the base skin right before `SaveUserData`.

### Charts and Audio
- `sxtg2-mod\Processors\CustomChartInjector.cs:107` — Unpaired long notes (`Length <= 0f`) are downgraded to short notes. Incomplete `HoldNote` objects repeatedly throw `NullReferenceException` in `RG_PS_Judgement.CheckHoldTick`.
- `sxtg2-mod\Loaders\BmsParser.cs` (`FindBaseBpm`) — Clamps minimum BPM to `1`. Near-zero BPM causes tick counts to explode in `FinishHoldNote`, leading to OOM.
- `sxtg2-mod\Hooks\AudioHooks.cs:340` — Clears `_isLoading` immediately if creating the BGM request fails. Leaving it set causes `CheckBGMStart` to block BGM startup forever.

## 2. Dead Ends (Failed Attempts)

Always check the referenced locations before trying these approaches again.

### Lane Cover (Sudden / Hidden / Fade)
- `sxtg2-mod\Hooks\LaneCoverHook.cs:31~33` — Computing the judgment line from the prefab anchor reference placed it lower than the real line (canvas y `-435` vs. actual ~`-180`), making notes completely invisible (2026-10-11 in-game test). Measured instead as "note graphic position − remaining fall distance", recomputing bounds every frame and skipping masking on failure.
- `sxtg2-mod\Hooks\LaneCoverHook.cs:392~393` — Because the note root rect is a tiny point, attaching `RectMask2D` directly caused Unity to cull all children ("blind" bug). Solved by expanding the root rect vertically and shifting its pivot accordingly.
- Hiding entire notes via alpha could not clip only half of a hold body crossing the cover boundary and was discarded (`LaneCoverHook.cs:27~28`).

### Config File
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:139` — Called from scene-transition callbacks, so an uncaught exception breaks other subscribers.
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:220~229` — Resetting to defaults before reading succeeds wipes the config if the file is locked by an editor during save. Only reset after a successful read.
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:267` — Rewriting the entire file during per-song reloads could overwrite a half-saved file, so normalization is only performed at startup.

### BMS Parsing
- `sxtg2-mod\Loaders\BmsParser.Notes.cs` (`ParseNoteData`) — Without restricting data lines to `#mmmcc:`, header lines ending in two characters like `#TITLE Vol.11: 0101` were parsed as channels and spawned ghost notes (fixed in v1.6.0).
- Truncating 3-character STOP/BPM keys to 2 characters dropped stops and BPM changes — `BmsTimeline.DefinitionTokenWidth` now selects token width matching the definitions (fixed in v1.6.0).

### Patch Target Collection
- `sxtg2-mod\Features\JudgmentBarFeature.cs:434` — `AccessTools.TypeByName("FastSlowMeter")` resolved short names to `RhythmGame.Play.FastSlowMeter` too, matching the same method twice. Without deduplication, each hit was recorded twice on the judgment bar.
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:170` — Inherited `PlayWidget.OnGetJudge` is matched once per subtype, so the target list yields each method at most once.

### Build, Install, and Path Constraints
- Because it uses a legacy csproj, VS MSBuild + `/p:Platform=x64` is required instead of `dotnet build`. Calling MSBuild from Git Bash rewrites `/p:` flags into paths and fails with `MSB1008`, so run it from PowerShell.
- If `{Game Install Folder}\hwa\` is missing, BMS/media discovery fails (`Main.OnInitializeMelon` creates it on startup).
