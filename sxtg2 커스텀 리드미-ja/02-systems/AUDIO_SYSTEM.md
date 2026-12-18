[한국어](../../sxtg2%20커스텀%20리드미/02-systems/AUDIO_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/AUDIO_SYSTEM.md) · [日本語](AUDIO_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/AUDIO_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# 🔊 オーディオシステム

**BGM 差し替えおよびオーディオ処理システム**

---

## BGM 差し替えフロー

```csharp
public class BGMPlayerHook
{
    private static bool _bgmReplaced = false;

    public static void ReplacePlaySceneBGM(string customAlbumFolder)
    {
        if (_bgmReplaced) return;

        // 1. AudioSource 探索
        var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
        
        foreach (var source in audioSources)
        {
            if (IsBgmSource(source))
            {
                // 2. BGM ファイル探索
                var bgmPath = BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
                
                if (bgmPath != null)
                {
                    // 3. 非同期ロードおよび差し替え
                    MelonCoroutines.Start(LoadAndReplaceBGM(source, bgmPath));
                    _bgmReplaced = true;
                    break;
                }
            }
        }
    }
}
```

現在の実装は 1 ファイルに集約せず以下のように分かれています。

- `BGMPlayerHook.cs`: 差し替え状態、`ManagerPlay.bgm` キャプチャ、差し替え開始
- `BGMPlayerHook.Playback.cs`: `UnityWebRequest` ベースの非同期ロード／再生
- `BgmFileResolver.cs`: カスタムアルバムフォルダから `ogg → mp3 → wav` 順でファイル選択
- `BgmAudioSourceFinder.cs`: `ManagerPlay.bgm` 優先、無ければシーン `AudioSource` 探索
- `InitialMediaFileScanner.cs`: 初期 `hwa` フォルダメディアスキャン（過去の参照）

---

## AudioSource の探索

```csharp
private static bool IsBgmSource(AudioSource source)
{
    // 1. Clip 名確認
    if (source.clip != null && source.clip.name.Contains("BGM"))
        return true;
    
    // 2. GameObject 名確認
    if (source.gameObject.name.Contains("BGM"))
        return true;
    
    // 3. ボリューム確認（BGM は通常高ボリューム）
    if (source.volume > BGM_VOLUME_THRESHOLD)
        return true;
    
    return false;
}
```

---

## BGM ファイル探索

```csharp
private static string ResolveBgmFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. アルバムフォルダから探索
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bgm = FindBgmInFolder(albumPath);
        if (bgm != null) return bgm;
    }
    
    // 2. hwa ルートから探索
    return FindBgmInFolder(hwaPath);
}

private static string FindBgmInFolder(string folder)
{
    // 優先順位: OGG -> MP3 -> WAV
    var extensions = new[] { "*.ogg", "*.mp3", "*.wav" };
    
    foreach (var ext in extensions)
    {
        var files = Directory.GetFiles(folder, ext, SearchOption.TopDirectoryOnly);
        if (files.Length > 0)
        {
            // music.* 優先
            var musicFile = files.FirstOrDefault(f => 
                Path.GetFileNameWithoutExtension(f).Equals("music", StringComparison.OrdinalIgnoreCase)
            );
            
            return musicFile ?? files[0];
        }
    }
    
    return null;
}
```

プレイシーン差し替え経路では `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` を使用します。すなわちカスタムトラックとして確定したアルバムフォルダ内の BGM のみを差し替え対象とし、通常トラックのオーディオを誤って差し替えないようにします。

---

## 非同期ロード

```csharp
private static IEnumerator LoadAndReplaceBGM(AudioSource source, string path)
{
    var uri = "file://" + path;
    var audioType = GetAudioType(path);
    
    using (var www = UnityWebRequestMultimedia.GetAudioClip(uri, audioType))
    {
        // ストリーミング設定
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        
        var fileInfo = new FileInfo(path);
        if (fileInfo.Length > 5 * 1024 * 1024) // 5MB 以上
        {
            handler.streamAudio = true;
            MelonLogger.Msg("ストリーミングモード有効化");
        }
        
        yield return www.SendWebRequest();
        
        if (www.result == UnityWebRequest.Result.Success)
        {
            var clip = handler.audioClip;
            
            // AudioSource 設定
            source.clip = clip;
            source.loop = false;
            source.Play();
            
            MelonLogger.Msg($"BGM 差し替え完了: {Path.GetFileName(path)}");
        }
        else
        {
            MelonLogger.Error($"BGM ロード失敗: {www.error}");
        }
    }
}
```

---

## AudioType の決定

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

## プレビュー音楽再生

```csharp
public static void PlayCustomMusic(object managerInstance)
{
    // 1. BGM ソース探索およびミュート
    var bgmSource = FindBgmSourceForPreview();
    if (bgmSource != null)
    {
        bgmSource.mute = true;
        bgmSource.Stop();
    }
    
    // 2. 音楽ファイル探索
    var musicPath = FindMusicFile();
    if (musicPath == null)
    {
        MelonLogger.Warning("プレビュー音楽が見つかりません");
        return;
    }
    
    // 3. 再生
    MelonCoroutines.Start(LoadAndPlayMusicCoroutine(musicPath));
}

private static string FindMusicFile()
{
    var albumPath = FindAlbumFolder();
    if (albumPath == null) return null;
    
    // 第 1 優先: demo.*
    var demoFiles = new[] { "demo.ogg", "demo.mp3", "demo.wav" };
    foreach (var file in demoFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    // 第 2 優先: music.*
    var musicFiles = new[] { "music.ogg", "music.mp3", "music.wav" };
    foreach (var file in musicFiles)
    {
        var path = Path.Combine(albumPath, file);
        if (File.Exists(path)) return path;
    }
    
    return null;
}
```

Preview 関連の責務も分割されています。

- `ManagerMusicSelectHook.Preview.cs`: `PlayPreview` フックとカスタムトラック判別
- `ManagerMusicSelectHook.Preview.FileResolver.cs`: `demo.*` 優先、無ければ `music.*` 選択
- `ManagerMusicSelectHook.Preview.AudioSources.cs`: プレビュー対象 `AudioSource` 探索および既存ソースミュート
- `ManagerMusicSelectHook.Preview.Audio.cs`: 非同期ロードおよび再生

---

## AudioSource ミュート処理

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
            MelonLogger.Msg($"AudioSource ミュート: {source.gameObject.name}");
        }
    }
}
```

---

## クリアサウンド

クリアサウンドはもはや MOD がフックしたり別クリップに差し替えたりしません。
ゲーム元の `Clear_FullCombo`/`Clear_Normal` 再生ロジックをそのまま使用し、カスタム譜面の曲終了時点は `SXGTData.totalNoteWithTicks` 再計算で補正します。

カスタム譜面のノーツ数と曲終了判定は `CustomChartInjector` が `SXGTData.totalNotes`/`totalNoteWithTicks` を更新する方式で処理します。
以前の `HighscoreMeterHook` および `SoundObject.Play`/`PlayAndDestroy` フックは削除されました。

---

## オーディオクリップキャッシュ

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

## ボリューム調整

```csharp
public static void SetBgmVolume(float volume)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    
    foreach (var source in audioSources)
    {
        if (IsBgmSource(source))
        {
            source.volume = Mathf.Clamp01(volume);
            MelonLogger.Msg($"BGM ボリューム設定: {volume}");
        }
    }
}
```

---

## フェードイン／アウト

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

## メモリ管理

```csharp
public static void UnloadUnusedAudioClips()
{
    var allClips = Resources.FindObjectsOfTypeAll<AudioClip>();
    
    foreach (var clip in allClips)
    {
        if (!IsClipInUse(clip))
        {
            Resources.UnloadAsset(clip);
            MelonLogger.Msg($"AudioClip アンロード: {clip.name}");
        }
    }
}

private static bool IsClipInUse(AudioClip clip)
{
    var audioSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
    return audioSources.Any(s => s.clip == clip);
}
```
