[한국어](../../sxtg2%20커스텀%20리드미/02-systems/VIDEO_SYSTEM.md) · [English](VIDEO_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/VIDEO_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/VIDEO_SYSTEM.md)

> This is a translation of the Korean document.

# 🎬 Video System

**BGA replacement and video processing system**

---

## BGA Replacement Flow

```csharp
public class BGAPlayerHook
{
    private static bool _bgaReplaced = false;

    public static void ReplacePlaySceneBGA(string customAlbumFolder)
    {
        if (_bgaReplaced) return;

        // 1. Find VideoPlayer
        var videoPlayers = UnityEngine.Object.FindObjectsOfType<VideoPlayer>();
        
        foreach (var player in videoPlayers)
        {
            // 2. Find BGA file
            var bgaPath = BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
            
            if (bgaPath != null)
            {
                // 3. Set URL and play
                player.url = "file://" + bgaPath;
                player.Play();
                
                _bgaReplaced = true;
                MelonLogger.Msg($"BGA replacement complete: {Path.GetFileName(bgaPath)}");
                break;
            }
        }
    }
}
```

The current implementation divides responsibilities across the following files:

- `BGAPlayerHook.cs`: BGA replacement state and `VideoPlayer` setup
- `BgaFileResolver.cs`: Selects `*.mp4` from the custom album folder
- `BgaVideoPlayerFinder.cs`: Locates target `VideoPlayer` in the scene
- `InitialMediaFileScanner.cs`: Initial `hwa` folder first-BGA scan (historical)

---

## Finding the BGA File

```csharp
private static string ResolveBgaFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. Search in album folder
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bga = FindBgaInFolder(albumPath);
        if (bga != null) return bga;
    }
    
    // 2. Search in hwa root
    return FindBgaInFolder(hwaPath);
}

private static string FindBgaInFolder(string folder)
{
    // Find MP4 files
    var mp4Files = Directory.GetFiles(folder, "*.mp4", SearchOption.TopDirectoryOnly);
    
    if (mp4Files.Length > 0)
    {
        // Prefer video.mp4
        var videoFile = mp4Files.FirstOrDefault(f => 
            Path.GetFileNameWithoutExtension(f).Equals("video", StringComparison.OrdinalIgnoreCase)
        );
        
        return videoFile ?? mp4Files[0];
    }
    
    return null;
}
```

During play replacement, `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` is used. Therefore, only `.mp4` files inside the current custom track's album folder are used, avoiding overwriting vanilla tracks with root files.

---

## Configuring `VideoPlayer`

```csharp
public static void ConfigureVideoPlayer(VideoPlayer player, string videoPath)
{
    // Source settings
    player.source = VideoSource.Url;
    player.url = "file://" + videoPath;
    
    // Playback settings
    player.isLooping = false;
    player.playOnAwake = false;
    player.skipOnDrop = true;
    
    // Audio settings (BGA is muted)
    player.audioOutputMode = VideoAudioOutputMode.None;
    
    // Render mode
    player.renderMode = VideoRenderMode.MaterialOverride;
    
    // Prepare completed event
    player.prepareCompleted += OnVideoPrepared;
    
    // Start prepare
    player.Prepare();
}

private static void OnVideoPrepared(VideoPlayer player)
{
    MelonLogger.Msg("Video prepared");
    player.Play();
}
```

During actual replacement, existing playback is stopped, `source = VideoSource.Url`, `url = file://...`, `clip = null`, `audioOutputMode = None`, and `skipOnDrop = true` are set, and `Prepare()` is attempted. A `Prepare()` failure logs a warning and allows the flow to continue.

---

## Video Synchronization

```csharp
public class BGABGMSyncHook
{
    private static float _lastSyncTime = 0f;
    private const float SYNC_INTERVAL = SYNC_INTERVAL_SECONDS;
    private const float SYNC_THRESHOLD = HARD_SYNC_THRESHOLD_SECONDS;

    public static void CheckAndSync()
    {
        if (Time.time - _lastSyncTime < SYNC_INTERVAL)
            return;
        
        _lastSyncTime = Time.time;
        
        var videoPlayer = UnityEngine.Object.FindObjectOfType<VideoPlayer>();
        var audioSource = FindBgmAudioSource();
        
        if (videoPlayer == null || audioSource == null)
            return;
        
        if (!videoPlayer.isPlaying || !audioSource.isPlaying)
            return;
        
        // Compute time difference
        var videoTime = (float)videoPlayer.time;
        var audioTime = audioSource.time;
        var diff = Mathf.Abs(videoTime - audioTime);
        
        if (diff > SYNC_THRESHOLD)
        {
            // Match BGA time to BGM
            videoPlayer.time = audioTime;
            MelonLogger.Msg($"BGA/BGM sync: diff {diff:F3}s");
        }
    }
}
```

---

## Soft Sync

```csharp
public static void SoftSync(VideoPlayer video, AudioSource audio)
{
    var videoTime = (float)video.time;
    var audioTime = audio.time;
    var diff = audioTime - videoTime;
    
    if (Mathf.Abs(diff) < SOFT_SYNC_IGNORE_THRESHOLD)
    {
        // Ignore
        return;
    }
    else if (Mathf.Abs(diff) < HARD_SYNC_THRESHOLD_SECONDS)
    {
        // Soft Sync: adjust playback speed
        var speedAdjust = NORMAL_PLAYBACK_SPEED + (diff * SOFT_SYNC_ADJUSTMENT_FACTOR);
        video.playbackSpeed = Mathf.Clamp(speedAdjust, MIN_SOFT_SYNC_SPEED, MAX_SOFT_SYNC_SPEED);
        
        MelonLogger.Msg($"Soft Sync: speed {speedAdjust:F3}");
    }
    else
    {
        // Hard Sync: time jump
        video.time = audioTime;
        video.playbackSpeed = NORMAL_PLAYBACK_SPEED;
        
        MelonLogger.Msg($"Hard Sync: jumped {diff:F3}s");
    }
}
```

---

## Video Event Handling

```csharp
public static void SetupVideoEvents(VideoPlayer player)
{
    // Prepared
    player.prepareCompleted += (vp) =>
    {
        MelonLogger.Msg("Video prepared");
    };
    
    // Playback started
    player.started += (vp) =>
    {
        MelonLogger.Msg("Video playback started");
    };
    
    // Playback ended
    player.loopPointReached += (vp) =>
    {
        MelonLogger.Msg("Video playback ended");
    };
    
    // Error
    player.errorReceived += (vp, message) =>
    {
        MelonLogger.Error($"Video error: {message}");
    };
}
```

---

## Video Quality Settings

```csharp
public static void SetVideoQuality(VideoPlayer player, VideoQuality quality)
{
    switch (quality)
    {
        case VideoQuality.Low:
            player.targetTexture = CreateRenderTexture(640, 360);
            break;
        
        case VideoQuality.Medium:
            player.targetTexture = CreateRenderTexture(1280, 720);
            break;
        
        case VideoQuality.High:
            player.targetTexture = CreateRenderTexture(1920, 1080);
            break;
    }
}

private static RenderTexture CreateRenderTexture(int width, int height)
{
    return new RenderTexture(width, height, 0)
    {
        antiAliasing = 1,
        filterMode = FilterMode.Bilinear
    };
}
```

---

## Video Caching

```csharp
public class VideoCache
{
    private static Dictionary<string, VideoClip> _cache = new Dictionary<string, VideoClip>();
    
    public static VideoClip GetClip(string path)
    {
        if (_cache.ContainsKey(path))
            return _cache[path];
        
        // Videos are generally not cached (large size)
        return null;
    }
    
    public static void Clear()
    {
        foreach (var clip in _cache.Values)
        {
            if (clip != null)
                UnityEngine.Object.Destroy(clip);
        }
        _cache.Clear();
    }
}
```

---

## Video Frame Control

```csharp
public static void SeekToFrame(VideoPlayer player, long frameNumber)
{
    if (player.canSetTime)
    {
        player.frame = frameNumber;
        MelonLogger.Msg($"Seek to frame: {frameNumber}");
    }
}

public static void SeekToTime(VideoPlayer player, double seconds)
{
    if (player.canSetTime)
    {
        player.time = seconds;
        MelonLogger.Msg($"Seek to time: {seconds:F3}s");
    }
}
```

---

## Video Info Logging

```csharp
public static void LogVideoInfo(VideoPlayer player)
{
    MelonLogger.Msg("=== VideoPlayer Info ===");
    MelonLogger.Msg($"URL: {player.url}");
    MelonLogger.Msg($"Length: {player.length:F2}s");
    MelonLogger.Msg($"Frame count: {player.frameCount}");
    MelonLogger.Msg($"FPS: {player.frameRate}");
    MelonLogger.Msg($"Resolution: {player.width}x{player.height}");
    MelonLogger.Msg($"Playing: {player.isPlaying}");
    MelonLogger.Msg($"Prepared: {player.isPrepared}");
}
```

---

## Memory Optimization

```csharp
public static void OptimizeVideoMemory(VideoPlayer player)
{
    // Limit texture size
    if (player.targetTexture != null)
    {
        var maxSize = 1920;
        if (player.targetTexture.width > maxSize || player.targetTexture.height > maxSize)
        {
            var aspect = (float)player.targetTexture.width / player.targetTexture.height;
            var newWidth = maxSize;
            var newHeight = (int)(maxSize / aspect);
            
            player.targetTexture = CreateRenderTexture(newWidth, newHeight);
            MelonLogger.Msg($"Resized video texture: {newWidth}x{newHeight}");
        }
    }
}
```

---

## Video Playback Control

```csharp
public class VideoController
{
    private VideoPlayer _player;
    
    public void Play()
    {
        if (_player != null && _player.isPrepared)
        {
            _player.Play();
        }
    }
    
    public void Pause()
    {
        if (_player != null && _player.isPlaying)
        {
            _player.Pause();
        }
    }
    
    public void Stop()
    {
        if (_player != null)
        {
            _player.Stop();
        }
    }
    
    public void SetSpeed(float speed)
    {
        if (_player != null)
        {
            _player.playbackSpeed = Mathf.Clamp(speed, MIN_ALLOWED_SPEED, MAX_ALLOWED_SPEED);
        }
    }
}
```
