[한국어](../../sxtg2%20커스텀%20리드미/02-systems/AUDIO_SYSTEM.md) · [English](AUDIO_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/AUDIO_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/AUDIO_SYSTEM.md)

> This is a translation of the Korean document.

# 🔊 Audio System

**BGM replacement and audio processing system**

---

## BGM Replacement Flow

```csharp
public class BGMPlayerHook
{
    private static bool _bgmReplaced = false;

    public static void ReplacePlaySceneBGM(string customAlbumFolder)
    {
        if (_bgmReplaced) return;

        // 1. Find AudioSource
        var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
        
        foreach (var source in audioSources)
        {
            if (IsBgmSource(source))
            {
                // 2. Find BGM file
                var bgmPath = BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
                
                if (bgmPath != null)
                {
                    // 3. Async load and replace
                    MelonCoroutines.Start(LoadAndReplaceBGM(source, bgmPath));
                    _bgmReplaced = true;
                    break;
                }
            }
        }
    }
}
```

The current implementation is split across multiple files rather than a single file:

- `BGMPlayerHook.cs`: Replacement state, `ManagerPlay.bgm` capture, replacement start
- `BGMPlayerHook.Playback.cs`: `UnityWebRequest`-based async load/playback
- `BgmFileResolver.cs`: Selects files in `ogg → mp3 → wav` order from the custom album folder
- `BgmAudioSourceFinder.cs`: Prefers `ManagerPlay.bgm`; falls back to searching scene `AudioSource` components
- `InitialMediaFileScanner.cs`: Initial `hwa` folder media scan (historical reference)

---

## Finding `AudioSource`

```csharp
private static bool IsBgmSource(AudioSource source)
{
    // 1. Check Clip name
    if (source.clip != null && source.clip.name.Contains("BGM"))
        return true;
    
    // 2. Check GameObject name
    if (source.gameObject.name.Contains("BGM"))
        return true;
    
    // 3. Check volume (BGM usually has high volume)
    if (source.volume > BGM_VOLUME_THRESHOLD)
        return true;
    
    return false;
}
```

---

## Finding the BGM File

```csharp
private static string ResolveBgmFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. Search in album folder
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bgm = FindBgmInFolder(albumPath);
        if (bgm != null) return bgm;
    }
    
    // 2. Search in hwa root
    return FindBgmInFolder(hwaPath);
}

private static string FindBgmInFolder(string folder)
{
    // Priority: OGG -> MP3 -> WAV
    var extensions = new[] { "*.ogg", "*.mp3", "*.wav" };
    
    foreach (var ext in extensions)
    {
        var files = Directory.GetFiles(folder, ext, SearchOption.TopDirectoryOnly);
        if (files.Length > 0)
        {
            // Prefer music.*
            var musicFile = files.FirstOrDefault(f => 
                Path.GetFileNameWithoutExtension(f).Equals("music", StringComparison.OrdinalIgnoreCase)
            );
            
            return musicFile ?? files[0];
        }
    }
    
    return null;
}
```

In the play scene replacement path, `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` is used. That is, only BGM inside the confirmed custom track's album folder is targeted so vanilla tracks do not get their audio replaced by mistake.

---

## Async Loading

```csharp
private static IEnumerator LoadAndReplaceBGM(AudioSource source, string path)
{
    var uri = "file://" + path;
    var audioType = GetAudioType(path);
    
    using (var www = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
    {
        // Streaming configuration
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        
        var fileInfo = new FileInfo(path);
        if (fileInfo.Length > 5 * 1024 * 1024) // 5MB or larger
        {
            handler.streamAudio = true;
            MelonLogger.Msg("Streaming mode enabled");
        }
        
        yield return www.SendWebRequest();
        
        if (www.result == UnityWebRequest.Result.Success)
        {
            var clip = handler.audioClip;
            
            // Configure AudioSource
            source.clip = clip;
            source.loop = false;
            source.Play();
            
            MelonLogger.Msg($"BGM replacement complete: {Path.GetFileName(path)}");
        }
        else
        {
            MelonLogger.Error($"BGM load failed: {www.error}");
        }
    }
}
```

---

## Determining `AudioType`

```csharp
private static AudioType GetAudioType(string path)
{
    var ext = Path.GetExtension(path).ToLower();
    
    switch (ext)
    {
        case ".ogg":
            return AudioType.OGGVORBIS;
        case ".mp3":
            return AudioType.MPEG;
        case ".wav":
            return AudioType.WAV;
        default:
            return AudioType.UNKNOWN;
    }
}
```

---

## Preview Music Playback

```csharp
public static void PlayCustomMusic(object managerInstance)
{
    // 1. Find and mute BGM source
    var bgmSource = FindBgmSourceForPreview();
    if (bgmSource != null)
    {
        bgmSource.mute = true;
        bgmSource.Stop();
    }
    
    // 2. Find music file
    var musicPath = FindMusicFile();
    if (musicPath == null)
    {
        MelonLogger.Warning("Preview music not found");
        return;
    }
    
    // 3. Play
    MelonCoroutines.Start(LoadAndPlayMusicCoroutine(musicPath));
}

private static string FindMusicFile()
{
    var albumPath = FindAlbumFolder();
    if (albumPath == null) return null;
    
    // Priority 1: demo.*
    var demoFiles = new[] { "demo.ogg", "demo.mp3", "demo.wav" };
    foreach (var file in demoFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    // Priority 2: music.*
    var musicFiles = new[] { "music.ogg", "music.mp3", "music.wav" };
    foreach (var file in musicFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    return null;
}
```

Preview responsibilities are also separated:

- `ManagerMusicSelectHook.Preview.cs`: `PlayPreview` hooking and custom track detection
- `ManagerMusicSelectHook.Preview.FileResolver.cs`: Prefers `demo.*`, falls back to `music.*`
- `ManagerMusicSelectHook.Preview.AudioSources.cs`: Locates target preview `AudioSource` and mutes existing sources
- `ManagerMusicSelectHook.Preview.Audio.cs`: Async loading and playback

---

## Muting `AudioSource`

```csharp
private static void StopAndMuteAllAudioSources()
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    
    foreach (var source in audioSources)
    {
        if (source.isPlaying)
        {
            source.mute = true;
            source.Stop();
            MelonLogger.Msg($"AudioSource muted: {source.gameObject.name}");
        }
    }
}
```

---

## Clear Sound

Clear sounds are no longer hooked or replaced with another clip by the mod.
The game's original `Clear_FullCombo`/`Clear_Normal` playback logic is used as-is, and custom chart end timing is corrected by recalculating `SXGTData.totalNoteWithTicks`.

Note counts and song-end judgment for custom charts are handled by `CustomChartInjector` updating `SXGTData.totalNotes`/`totalNoteWithTicks`.
The older `HighscoreMeterHook` and `SoundObject.Play`/`PlayAndDestroy` hooks have been removed.

---

## AudioClip Caching

```csharp
public class AudioClipCache
{
    private static Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
    
    public static AudioClip GetClip(string name)
    {
        if (_cache.ContainsKey(name))
            return _cache[name];
        
        var clip = Resources.FindObjectsOfTypeAll<AudioClip>()
            .FirstOrDefault(c => c.name == name);
        
        if (clip != null)
            _cache[name] = clip;
        
        return clip;
    }
    
    public static void Clear()
    {
        _cache.Clear();
    }
}
```

---

## Volume Control

```csharp
public static void SetBgmVolume(float volume)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    
    foreach (var source in audioSources)
    {
        if (IsBgmSource(source))
        {
            source.volume = Mathf.Clamp01(volume);
            MelonLogger.Msg($"BGM volume set: {volume}");
        }
    }
}
```

---

## Fade In / Fade Out

```csharp
private static IEnumerator FadeOut(AudioSource source, float duration)
{
    var startVolume = source.volume;
    var elapsed = 0f;
    
    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        source.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
        yield return null;
    }
    
    source.volume = 0f;
    source.Stop();
}

private static IEnumerator FadeIn(AudioSource source, float targetVolume, float duration)
{
    source.volume = 0f;
    source.Play();
    
    var elapsed = 0f;
    
    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        source.volume = Mathf.Lerp(0f, targetVolume, elapsed / duration);
        yield return null;
    }
    
    source.volume = targetVolume;
}
```

---

## Memory Management

```csharp
public static void UnloadUnusedAudioClips()
{
    var allClips = Resources.FindObjectsOfTypeAll<AudioClip>();
    
    foreach (var clip in allClips)
    {
        if (!IsClipInUse(clip))
        {
            Resources.UnloadAsset(clip);
            MelonLogger.Msg($"AudioClip unloaded: {clip.name}");
        }
    }
}

private static bool IsClipInUse(AudioClip clip)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    return audioSources.Any(s => s.clip == clip);
}
```
