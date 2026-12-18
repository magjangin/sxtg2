[한국어](../../sxtg2%20커스텀%20리드미/02-systems/AUDIO_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/AUDIO_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/AUDIO_SYSTEM.md) · [简体中文](AUDIO_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🔊 音频系统

**BGM 替换与音频处理系统**

---

## BGM 替换流程

```csharp
public class BGMPlayerHook
{
    private static bool _bgmReplaced = false;

    public static void ReplacePlaySceneBGM(string customAlbumFolder)
    {
        if (_bgmReplaced) return;

        // 1. 查找 AudioSource
        var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
        
        foreach (var source in audioSources)
        {
            if (IsBgmSource(source))
            {
                // 2. 查找 BGM 文件
                var bgmPath = BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
                
                if (bgmPath != null)
                {
                    // 3. 异步加载并替换
                    MelonCoroutines.Start(LoadAndReplaceBGM(source, bgmPath));
                    _bgmReplaced = true;
                    break;
                }
            }
        }
    }
}
```

当前实现并未堆在一个文件里，而是按职责拆分为：

- `BGMPlayerHook.cs`：替换状态、捕获 `ManagerPlay.bgm`、发起替换
- `BGMPlayerHook.Playback.cs`：基于 `UnityWebRequest` 的异步加载与播放
- `BgmFileResolver.cs`：在自定义专辑文件夹中按 `ogg → mp3 → wav` 顺序选文件
- `BgmAudioSourceFinder.cs`：优先使用 `ManagerPlay.bgm`，缺失时在场景中查找 `AudioSource`
- `InitialMediaFileScanner.cs`：初期 `hwa` 文件夹媒体扫描（历史记录）

---

## 查找 `AudioSource`

```csharp
private static bool IsBgmSource(AudioSource source)
{
    // 1. 检查 Clip 名称
    if (source.clip != null && source.clip.name.Contains("BGM"))
        return true;
    
    // 2. 检查 GameObject 名称
    if (source.gameObject.name.Contains("BGM"))
        return true;
    
    // 3. 检查音量（BGM 通常音量较高）
    if (source.volume > BGM_VOLUME_THRESHOLD)
        return true;
    
    return false;
}
```

---

## 查找 BGM 文件

```csharp
private static string ResolveBgmFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. 在专辑文件夹中查找
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bgm = FindBgmInFolder(albumPath);
        if (bgm != null) return bgm;
    }
    
    // 2. 在 hwa 根目录中查找
    return FindBgmInFolder(hwaPath);
}

private static string FindBgmInFolder(string folder)
{
    // 优先级：OGG -> MP3 -> WAV
    var extensions = new[] { "*.ogg", "*.mp3", "*.wav" };
    
    foreach (var ext in extensions)
    {
        var files = Directory.GetFiles(folder, ext, SearchOption.TopDirectoryOnly);
        if (files.Length > 0)
        {
            // 优先 music.*
            var musicFile = files.FirstOrDefault(f => 
                Path.GetFileNameWithoutExtension(f).Equals("music", StringComparison.OrdinalIgnoreCase)
            );
            
            return musicFile ?? files[0];
        }
    }
    
    return null;
}
```

在游玩场景替换路径中，会使用 `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)`。即只以确认为自制曲目的专辑文件夹内的 BGM 作为替换目标，避免误改普通曲目的音频。

---

## 异步加载

```csharp
private static IEnumerator LoadAndReplaceBGM(AudioSource source, string path)
{
    var uri = "file://" + path;
    var audioType = GetAudioType(path);
    
    using (var www = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
    {
        // 流式配置
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        
        var fileInfo = new FileInfo(path);
        if (fileInfo.Length > 5 * 1024 * 1024) // 5MB 以上
        {
            handler.streamAudio = true;
            MelonLogger.Msg("已启用流式模式");
        }
        
        yield return www.SendWebRequest();
        
        if (www.result == UnityWebRequest.Result.Success)
        {
            var clip = handler.audioClip;
            
            // 设置 AudioSource
            source.clip = clip;
            source.loop = false;
            source.Play();
            
            MelonLogger.Msg($"BGM 替换完成: {Path.GetFileName(path)}");
        }
        else
        {
            MelonLogger.Error($"BGM 加载失败: {www.error}");
        }
    }
}
```

---

## 确定 `AudioType`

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

## 试听音乐播放

```csharp
public static void PlayCustomMusic(object managerInstance)
{
    // 1. 查找 BGM 源并静音
    var bgmSource = FindBgmSourceForPreview();
    if (bgmSource != null)
    {
        bgmSource.mute = true;
        bgmSource.Stop();
    }
    
    // 2. 查找音乐文件
    var musicPath = FindMusicFile();
    if (musicPath == null)
    {
        MelonLogger.Warning("未找到试听音乐");
        return;
    }
    
    // 3. 播放
    MelonCoroutines.Start(LoadAndPlayMusicCoroutine(musicPath));
}

private static string FindMusicFile()
{
    var albumPath = FindAlbumFolder();
    if (albumPath == null) return null;
    
    // 第 1 优先级：demo.*
    var demoFiles = new[] { "demo.ogg", "demo.mp3", "demo.wav" };
    foreach (var file in demoFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    // 第 2 优先级：music.*
    var musicFiles = new[] { "music.ogg", "music.mp3", "music.wav" };
    foreach (var file in musicFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    return null;
}
```

试听相关职责也已拆分为：

- `ManagerMusicSelectHook.Preview.cs`：`PlayPreview` Hook 与自制曲目判断
- `ManagerMusicSelectHook.Preview.FileResolver.cs`：优先 `demo.*`，若无则选择 `music.*`
- `ManagerMusicSelectHook.Preview.AudioSources.cs`：查找试听目标 `AudioSource` 并将原有音频源静音
- `ManagerMusicSelectHook.Preview.Audio.cs`：异步加载与播放

---

## `AudioSource` 静音处理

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
            MelonLogger.Msg($"AudioSource 已静音: {source.gameObject.name}");
        }
    }
}
```

---

## 通关音效

模组不再 Hook 或替换通关音效。
直接使用游戏原版的 `Clear_FullCombo`/`Clear_Normal` 播放逻辑，自制谱面的曲目结束时机通过重新计算 `SXGTData.totalNoteWithTicks` 来修正。

自制谱面的音符数与曲目结束判定由 `CustomChartInjector` 通过更新 `SXGTData.totalNotes`/`totalNoteWithTicks` 来处理。
旧有的 `HighscoreMeterHook` 及 `SoundObject.Play`/`PlayAndDestroy` Hook 已移除。

---

## 音频剪辑缓存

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

## 音量调节

```csharp
public static void SetBgmVolume(float volume)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    
    foreach (var source in audioSources)
    {
        if (IsBgmSource(source))
        {
            source.volume = Mathf.Clamp01(volume);
            MelonLogger.Msg($"已设置 BGM 音量: {volume}");
        }
    }
}
```

---

## 渐入 / 渐出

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

## 内存管理

```csharp
public static void UnloadUnusedAudioClips()
{
    var allClips = Resources.FindObjectsOfTypeAll<AudioClip>();
    
    foreach (var clip in allClips)
    {
        if (!IsClipInUse(clip))
        {
            Resources.UnloadAsset(clip);
            MelonLogger.Msg($"已卸载 AudioClip: {clip.name}");
        }
    }
}

private static bool IsClipInUse(AudioClip clip)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    return audioSources.Any(s => s.clip == clip);
}
```
