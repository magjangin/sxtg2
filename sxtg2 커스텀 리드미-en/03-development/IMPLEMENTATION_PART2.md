# Implementation Details (Part 2)

> [Back to main document](IMPLEMENTATION.md)

## BGA/BGM Replacement Implementation

### Play Startup Orchestration

**Location:** `CustomPlayStartupFlow.cs`

`OnPlaySceneStart(...)` in `ManagerPlayHook.PlayStart.cs` delegates the play startup sequence to `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)`:

1. Resolve currently selected custom track and album folder via `CustomPlayContext.TryResolveCurrentCustomTrack(...)`.
2. If vanilla track, clear selection state and pending `SXGTData` and exit.
3. If custom track, update current track state via `CustomTrackHelper.SetSelectedTrack(...)`.
4. Reload BMS right before play via `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)`.
5. Reset BGA/BGM replacement flags and pass `ManagerPlay.bgm` (if present) to `BGMPlayerHook`.
6. Call `BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)`.
7. Run `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`, during which `CustomChartInjector` updates `totalNotes` and `totalNoteWithTicks` from custom note counts.

### BGA Replacement

**Location:** `BGAPlayerHook.cs`

1. At startup (historically), `InitialMediaFileScanner.FindFirstBga(...)` scanned the first BGA in `hwa` root.
2. Play startup (`CustomPlayStartupFlow`) calls `ResetReplacementFlag()` to reset state.
3. `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` picks `*.mp4` from the current custom album folder.
4. `BgaVideoPlayerFinder.Find()` locates target `VideoPlayer` and sets:
   - `videoPlayer.url = "file://..."`
   - `videoPlayer.source = VideoSource.Url`
   - `videoPlayer.clip = null` (URL streaming)
5. On success, sets internal flag to prevent duplicate replacement.

**Synchronization (important):**
- After replacement, `BGABGMSyncHook.CheckAndSync()` in `Main.OnUpdate()` compares BGA/BGM playback times at a **short internal interval**.
- **Drift correction logic (Soft/Hard Sync)**:
  - **Small-to-medium drift**: **Soft Sync** adjusts `playbackSpeed` smoothly (avoids frame jumps).
  - **Large drift**: **Hard Sync** forces `time` to match (immediate sync).

### BGM Replacement

**Location:** `BGMPlayerHook.cs`

1. At startup (historically), `InitialMediaFileScanner.FindFirstBgm(...)` scanned the first BGM in `hwa` root.
2. Play startup (`CustomPlayStartupFlow`) calls `ResetReplacementFlag()` to reset state.
3. `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` picks an audio file from the current custom album folder (`*.ogg` → `*.mp3` → `*.wav`).
4. `BgmAudioSourceFinder.Find(_managerPlayBGM)` selects target `AudioSource` (prefers `ManagerPlay.bgm`, otherwise searches scene `AudioSource`s preferring playing/clip-holding sources).
5. `BGMPlayerHook.Playback.cs` coroutine loads and replaces asynchronously via `UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)`, then sets `audioSource.clip`, `loop`, and calls `Play()`.
6. Uses `_isLoading` flag during loading to prevent duplicate replacement.

## Text Hooking Implementation

### Detecting Text Assignment

**Location:** `TextHook.cs`

1. At startup, hooks the `text` property setter on `UnityEngine.UI.Text` and `TMPro.TextMeshProUGUI`.
2. Checks active scene when text is set.
3. Processes only in Play/Loading scenes (scene name contains `"Play"` or `"Loading"`).
4. Detects `"커스텀 차트"` text.
5. `FindCurrentTrackId()` retrieves the selected Track ID from `ManagerMusicSelect.currentSelectedTrack.ID`.
6. Calls `LoadAndInjectBmsForTrack()` (album folder by DisplayName → BMS lookup → `BmsParser.ParseBmsFile()` → `CustomChartInjector.SetParsedBmsNotes()`).

**Code example:**
```csharp
public static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    string currentScene = SceneManager.GetActiveScene().name;
    bool isPlayLoadingScene = currentScene.Contains("Play") || 
                             currentScene.Contains("Loading");
    
    if (isPlayLoadingScene && __0.Contains("커스텀 차트"))
    {
        string trackId = FindCurrentTrackId();
        LoadAndInjectBmsForTrack(trackId);
    }
    
    return true;
}
```

## Scene Detection Implementation

**Location:** `sxtg2-mod/Features/SceneDetector/`

1. Subscribes to `SceneManager.sceneLoaded` at startup.
2. Calls `OnSceneLoaded()` when a scene loads.
3. When `MusicSelect` is detected, calls `MusicSelectAnalyzer.AnalyzeMusicSelectScene()` after a short delay.
4. Periodically polls active scene as a fallback in case events fail to fire.

## Steam Update Blocking Implementation

### Steam Manifest Lock

**Location:** `SteamManifestLock.cs`

- **Purpose**: Prevent Steam from auto-updating the game and breaking mod compatibility.
- **Process**: Resolves `steamapps` above `Application.dataPath`, locates `appmanifest_1802720.acf`, and adds `FileAttributes.ReadOnly` if not already set.
- **Note**: To update manually later, clear the Read-Only attribute on the manifest file.

## `TrackData` Injection Implementation

**Location:** `TrackDataAnalyzer.cs` family

1. Clones the first `TrackData` in the `MusicSelect` scene via default constructor and copies all fields (including arrays and Dictionaries).
2. Parses `track_info.txt` via `TrackInfoParser.ParseTrackInfo()`.
3. Sets `DisplayName`, `Artist`, and difficulty fields.
4. Appends to `trackDatas`.

### `TrackData.DisplayName` (Field vs. Read)

- **Injection (write):** `ApplyTrackInfo()` in `sxtg2-mod/Features/TrackDataAnalyzer.Inject.cs` finds only the instance **field** `DisplayName` via `GetField` and calls `SetValue` (does not use a property setter). Verified at runtime on the target Sixtar Gate: STARTRAIL build.
- **Read:** `ReflectionHelper.GetFirstMemberValueSafe` tries **field first**, then **same-name property getter** for each candidate (`DisplayName`, `displayName`, `Title`).

**`txt` file format:**
```text
제목: <Song Title>
아티스트: <Artist Name>
난이도: 1,2,3
```
*(Korean labels `제목:`, `아티스트:`, `난이도:` or their English equivalents supported by `TrackInfoParser`.)*

## Thumbnail and Demo Injection Implementation

### Thumbnail Injection

**Location:** `ManagerMusicSelectHook.Thumbnail.cs`

1. Calls `ChangeTrackCursorPostfix()` on track selection change.
2. Confirms custom track (`CustomTrackHelper.IsCustomTrack()`).
3. `ThumbnailLoader.LoadThumbnail()` searches album folder (`thumb.png`, `thumbnail.png`, `jacket.png`, `{trackId}_thumb.png`, etc.), loads via `Texture2D.LoadImage()`, and creates a `Sprite`.
4. `FindFullsizeJacketImages()` selects `"Jacket Image"` components whose path contains `"Fullsize Jacket"`.
5. `ApplyThumbnailToImages()` assigns `targetImage.sprite = sprite`.

### Demo Music Injection

**Location:** `ManagerMusicSelectHook.Demo.cs` family

1. `ManagerMusicSelectHook.Demo.FileResolver.cs` finds `demo.*` in the custom album folder.
2. `ManagerMusicSelectHook.Demo.AudioSource.cs` locates the target `AudioSource`.
3. `ManagerMusicSelectHook.Demo.cs` loads via coroutine and plays it.
4. Preview side splits file selection, `AudioSource` lookup/mute, and async playback across `ManagerMusicSelectHook.Preview.FileResolver.cs`, `.Preview.AudioSources.cs`, and `.Preview.Audio.cs`.

---

## Key Code Locations

### Type Extraction
- `SXGTDataHook.ClearAllNotes()`: Extracts actual types from `laneData`
- `SXGTDataHook.GetShortNoteType()`: Returns `ShortNote` type
- `SXGTDataHook.GetHoldNoteType()`: Returns `HoldNote` type
- `SXGTDataHook.ExtractNoteDataTypeFromLaneData()`: Extracts `Note` type from `laneData`

### Note Creation
- `CustomChartInjector.CreateGameNote()`: High-level game note creation flow
- `CustomChartInjector.NoteConstructors.cs`: Short/Hold constructor selection and invocation
- `CustomChartInjector.NoteEnums.cs`: Caches game enum types/values
- `CustomChartInjector.FindFieldCaseInsensitive()`: Case-insensitive field lookup
- `CustomChartInjector.SetNoteField()`: Field assignment
- `CustomChartInjector.GenerateTickTimeArray()`: Generates `tickTime` array

### Hooking
- `SXGTDataHook.SXGTDataConstructorPostfix`: Hooks `SXGTData` constructor
- `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`: Executes original note removal and injection
- `ManagerPlayHook.SetBmsPostfix`: Hooks `set_bms`
- `ManagerPlayHook.FetchBMSToModulesPostfix`: Hooks `FetchBMSToModules`
- `ManagerPlayHook.GetPatternFromDirPostfix`: Hooks `GetPatternFromDir`

### Key File Groups
- **`SXGTDataHook.cs` family**: Core `SXGTData` constructor hook and chart injection trigger (`SXGTDataHook.NoteTypeExtraction.cs` extracts types; `CustomChartInjector` updates note counts).
- **`TrackDataAnalyzer.cs` family**: `TrackData` analysis, multi-album support, difficulty fields.
- **`BGMPlayerHook.cs` family**: Album-based BGM lookup and async `UnityWebRequest` loading.
- **`PauseMethodHelper.cs` family**: Sets custom thumbnail on `RG_PS_Pause.jacketImage` in `ManagerPlay.PauseGame()` Postfix; `SetEyecatchImage()` updates `"Eyecatch Image"` from album folder / `hwa` root.
- **`ManagerMusicSelectHook.Preview.cs` family**: Custom track preview playback (`demo`/`music` files).
- **`SteamManifestLock.cs`**: Sets Steam manifest file read-only to prevent auto-updates.

---

## Assembly Attributes

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**Location**: `sxtg2-mod/Main/` (entry: `Main.cs`)

## DLL References

### MelonLoader Related
- **MelonLoader.dll**: `{Game Install Folder}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: `{Game Install Folder}\MelonLoader\net35\0Harmony.dll`

### Unity Engine Related
All Unity DLLs are located under `{Game Install Folder}\Sixtar Gate STARTRAIL_Data\Managed\`:

- **UnityEngine.dll**
- **UnityEngine.CoreModule.dll**
- **UnityEngine.AudioModule.dll** (BGM replacement)
- **UnityEngine.VideoModule.dll** (BGA replacement)
- **UnityEngine.UnityWebRequestModule.dll**
- **UnityEngine.UnityWebRequestAudioModule.dll** (BGM streaming)
- **UnityEngine.UnityWebRequestTextureModule.dll** (thumbnail loading)
- **UnityEngine.InputLegacyModule.dll** (ESC key detection)
- **UnityEngine.ImageConversionModule.dll** (thumbnail loading)
- **UnityEngine.UI.dll** (text hooking)

**Project file**: `sxtg2-mod/sxtg2.csproj`

---

## Related Documents

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md): Game logic analysis and note creation process
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md): BMS file parsing details
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): Comprehensive reference document
