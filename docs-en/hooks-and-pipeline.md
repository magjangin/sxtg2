[한국어](../docs/hooks-and-pipeline.md) · [English](hooks-and-pipeline.md) · [日本語](../docs-ja/hooks-and-pipeline.md) · [简体中文](../docs-zh-CN/hooks-and-pipeline.md)

> This is a translation of the Korean document.

# sxtg2 Core Hook Signatures and Injection Pipeline

> Baseline version: `v1.6.2` (2026-12-17, Sixtar Gate: STARTRAIL legacy Mono, Unity `2020.3.9f1`).

## 1. MelonLoader Attributes

- `[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]`
- `[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.6.2", "화영왕")]`
- `[assembly: HarmonyDontPatchAll]` (`SafePatcher.PatchAll` applies `[HarmonyPatch]` classes one by one so only failing classes are skipped)

## 2. Startup Sequence (`Main.OnInitializeMelon`)

1. `LogRuntimeVersion` — logs game/Unity version and warns if Unity is not `2020.3.9f1` (version guard)
2. `ModLog.RegisterPreferences` → `SaveCustomKeyConfig.Initialize` (loads/normalizes `config.txt`, resets Sudden/Hidden and Fade to 0) → creates `hwa\` folder → `NoteSpriteHook.Initialize` (loads CustomNotes PNGs)
3. `SafePatcher.PatchAll`
4. Subscribes to `SceneManager.activeSceneChanged` → reloads config and resets overlay state on every play scene entry

## 3. Harmony Patch Targets

| Target Class | Method and Patch Type | Patch Class (File) | Role |
| --- | --- | --- | --- |
| `ManagerPlay` | `FetchBMSToModules` (Prefix / Postfix) | `ManagerPlayHook` (`GameplayHooks.cs`) | Prefix: injects custom chart and BGM/BGA / Postfix: refreshes judge range |
| `ManagerPlay` | `CheckBGMStart` (Prefix) | `ManagerPlayHook` | Holds start while custom BGM is loading |
| `ManagerPlay` | `CheckGameFinished(float)` (Prefix) | `AutoPlayHook` (`JudgeAndScoreHooks.cs`) | Tracks `CurrentTimeSeconds` |
| `TrackData` | `GetJacketSprite()`, `GetThumbSprite`, `GetAudioClip()`, `GetLoadingAnimation`, `GetSixtarPatternDirectory` (2 overloads) (Prefix) | `TrackDataMediaHook` (`GameplayHooks.cs`) | Delegates to donor track for custom jacket/resources |
| `NoteGenerator` | `Generate` (Postfix) | `NoteSpriteHook`, `LaneCoverHook` | Custom note skin / lane cover mask |
| `NoteGenerator` | `Start` (Postfix) | `NoteSpeedChaosHook` (`NoteVisualHooks.cs`) | Extends `notePreGenerateTime` (after type check) |
| `RG_NoteObject` | `CalculatePosition` (Postfix) | `NoteSwayHook`, `NoteSpeedChaosHook`, `LaneCoverHook` | Updates sway, speed chaos, and lane cover bounds |
| `RG_NoteObject` | `SetTiming` (Postfix) | `CustomNoteSkin` | Inventory preview note skin |
| `RG_PS_Judgement` | `Update` (Postfix) | `AutoPlayHook` | AutoPlay |
| `RG_PS_Judgement` | `Update`, `CalculateJudgeScore(float)` (Transpiler) | `JudgeScoreMaxHook` | Max score constant → `MaxScore` |
| `RG_PS_Judgement`, `JudgeCounter`, `JudgeTextViewer`, `RedStarCounter` | `JudgeAction`, `JudgeDivergence`, `TryJudgeShortNote`, `AddJudge`, `OnGetJudge` (first param `EJudges`, Prefix) | `AllPerfectJudgeHook` | Forces score, judgment text and counters to BLUESTAR (deduplicated targets). `FastSlowMeter` is excluded since v1.6.5 so the Fast/Slow (ms) widget gets the real grade |
| `RG_PS_Judgement` | `TryJudgeShortNote(float, Note)` (Prefix `__state` + Postfix) | `JudgmentBar_TryJudgeShortNote_Patch` (`JudgmentBarFeature.cs`) | Records judgment bar hits with the real offset and grade, regardless of widget or `AllPerfect`. The Prefix passes `judgeTime` before the original subtracts `adjustSync` (v1.6.6) |
| `ManagerMusicSelect` | `Awake` (Postfix) | `ManagerMusicSelectHook`, `CustomMarathonMusicSelectHook` | Injects custom tracks & resets `CustomPlayState` / aborts marathon |
| `ManagerMusicSelect` | `PlayPreview` (Prefix) | `ManagerMusicSelectHook` | Custom song preview playback |
| `ManagerMusicSelect` | `MoveToPlayLoadingScene` (Prefix) | `CustomMarathonMusicSelectHook` | Prepares marathon |
| `ManagerResult` | `Start` (Postfix), `BackToMusicSelect` (Prefix), `GetKeyMap` (Postfix) | `CustomMarathonResultHook` | Registers marathon result / next song / Esc abort |
| `ManagerResult` | `PostRequestPlayResult`, `ComparePlayResultHighScore` (Prefix) | `ResultSaveBlockHook` | Blocks leaderboard/record saving for custom songs and cheats |
| `Setter_NoteSkin`, `InventoryPopup.RefreshNoteGenerate(string)`, `InventoryItemInfo.GetThumbnailSprite`, `CSVParser.GetLocalizedString`, `ConfirmWindow.RefreshItemInfo`, `UserAccountModule.SaveUserData`, `Util.GetNoteSkinDir` | Prefix / Postfix / Finalizer | `CustomNoteSkin` | Inventory custom note skin UI, selection, and save safeguards |

## 4. Custom Song Injection Pipeline

1. Song Select `Awake` → `TrackDataAnalyzer.InjectCustomTracks`: scans `hwa\` and each album subfolder (per-folder exception isolation), reads the first `*.bms/*.bme/*.bml` and track info txt, and adds `CustomTrackData` (ID `CUSTOM_<FNV-1a 64>`) to the list
2. Song Start → `ManagerPlay.FetchBMSToModules` Prefix: `BmsParser.ParseBmsFileWithStatistics` (last-modified timestamp cache) → replaces `laneData` via `CustomChartInjector.InjectBmsNotesToLaneData` → replaces BGM (`UnityWebRequest` coroutine) and BGA (`VideoPlayer.url`)
3. `CheckBGMStart` Prefix holds start until BGM finishes loading; `BGABGMSyncHook` in `OnUpdate` syncs BGA to BGM time (checks `isPrepared`; looping videos use BGM time modulo length; a non-looping video shorter than the BGM is left alone after it ends — `Helpers\BgaSyncMath.cs`)
4. Result Screen: `ResultSaveBlockHook` blocks server submission and high-score saving; if in marathon mode, advances to the next song

## 5. Mod Source Files (`sxtg2-mod/`, 26 C# Files)

- **Entry point & patch management:** `Main\Main.cs`, `Main\SafePatcher.cs`
- **Hooks:** `Hooks\GameplayHooks.cs`, `Hooks\AudioHooks.cs`, `Hooks\JudgeAndScoreHooks.cs`, `Hooks\NoteVisualHooks.cs`, `Hooks\LaneCoverHook.cs`, `Hooks\LaneCoverHook.Debug.cs`
- **Feature modules:** `Features\MusicSelectFeature.cs`, `Features\JudgmentBarFeature.cs`, `Features\CustomMarathonFeature.cs`, `Features\CustomNoteSkinFeature.cs`, `Features\KeyViewerFeature.cs`
- **Helpers:** `Helpers\ModHelpers.cs`, `Helpers\BgaSyncMath.cs`, `Helpers\ConfigValueParser.cs`, `Helpers\LaneCoverBand.cs`, `Helpers\SaveCustomKeyConfig.cs`, `Helpers\SaveCustomKeyConfig.IO.cs`, `Helpers\SaveCustomKeyConfig.Parsing.cs`
- **Loaders:** `Loaders\BmsParser.cs`(`.Notes`·`.Timeline`), `Loaders\BmsControlFlow.cs`, `Loaders\TrackInfoParser.cs`, `Loaders\CustomNoteLoaders.cs`
- **Processors, models, meta:** `Processors\CustomChartInjector.cs`, `Models\CustomTrackData.cs`, `Properties\AssemblyInfo.cs`
- Logic tests (`sxtg2.LogicTests`) link `BmsParser.cs`, `LaneCoverBand.cs`, `ConfigValueParser.cs`, and `BgaSyncMath.cs` directly.
