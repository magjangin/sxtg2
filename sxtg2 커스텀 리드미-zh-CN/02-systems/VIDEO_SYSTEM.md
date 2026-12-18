[한국어](../../sxtg2%20커스텀%20리드미/02-systems/VIDEO_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/VIDEO_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/VIDEO_SYSTEM.md) · [简体中文](VIDEO_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🎬 视频系统

**BGA 替换与视频处理系统**

---

## BGA 替换流程

```csharp
public class BGAPlayerHook
{
    private static bool _bgaReplaced = false;

    public static void ReplacePlaySceneBGA(string customAlbumFolder)
    {
        if (_bgaReplaced) return;

        // 1. 查找 VideoPlayer
        var videoPlayers = UnityEngine.Object.FindObjectsOfType<VideoPlayer>();
        
        foreach (var player in videoPlayers)
        {
            // 2. 查找 BGA 文件
            var bgaPath = BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
            
            if (bgaPath != null)
            {
                // 3. 设置 URL 并播放
                player.url = "file://" + bgaPath;
                player.Play();
                
                _bgaReplaced = true;
                MelonLogger.Msg($"BGA 替换完成: {Path.GetFileName(bgaPath)}");
                break;
            }
        }
    }
}
```

当前实现按职责拆分为以下文件：

- `BGAPlayerHook.cs`：BGA 替换状态与 `VideoPlayer` 设置
- `BgaFileResolver.cs`：在自定义专辑文件夹中选择 `*.mp4`
- `BgaVideoPlayerFinder.cs`：在场景中查找替换目标 `VideoPlayer`
- `InitialMediaFileScanner.cs`：初期 `hwa` 文件夹的首个 BGA 扫描（历史记录）

---

## 查找 BGA 文件

```csharp
private static string ResolveBgaFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. 在专辑文件夹中查找
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bga = FindBgaInFolder(albumPath);
        if (bga != null) return bga;
    }
    
    // 2. 在 hwa 根目录中查找
    return FindBgaInFolder(hwaPath);
}

private static string FindBgaInFolder(string folder)
{
    // 查找 MP4 文件
    var mp4Files = Directory.GetFiles(folder, "*.mp4", SearchOption.TopDirectoryOnly);
    
    if (mp4Files.Length > 0)
    {
        // 优先 video.mp4
        var videoFile = mp4Files.FirstOrDefault(f => 
            Path.GetFileNameWithoutExtension(f).Equals("video", StringComparison.OrdinalIgnoreCase)
        );
        
        return videoFile ?? mp4Files[0];
    }
    
    return null;
}
```

游玩期间的替换使用 `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)`。因此仅使用当前自制曲目所在专辑文件夹中的 mp4，避免将普通曲目误覆盖为根目录文件。

---

## `VideoPlayer` 配置

```csharp
public static void ConfigureVideoPlayer(VideoPlayer player, string videoPath)
{
    // 视频源配置
    player.source = VideoSource.Url;
    player.url = "file://" + videoPath;
    
    // 播放配置
    player.isLooping = false;
    player.playOnAwake = false;
    player.skipOnDrop = true;
    
    // 音频配置（BGA 静音）
    player.audioOutputMode = VideoAudioOutputMode.None;
    
    // 渲染模式
    player.renderMode = VideoRenderMode.MaterialOverride;
    
    // 准备完成事件
    player.prepareCompleted += OnVideoPrepared;
    
    // 开始准备
    player.Prepare();
}

private static void OnVideoPrepared(VideoPlayer player)
{
    MelonLogger.Msg("视频准备完成");
    player.Play();
}
```

实际替换时会先停止原有播放，再设置 `source = VideoSource.Url`、`url = file://...`、`clip = null`、`audioOutputMode = None`、`skipOnDrop = true` 并尝试 `Prepare()`。`Prepare()` 失败仅输出警告并继续流程。

---

## 视频同步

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
        
        // 计算时间差
        var videoTime = (float)videoPlayer.time;
        var audioTime = audioSource.time;
        var diff = Mathf.Abs(videoTime - audioTime);
        
        if (diff > SYNC_THRESHOLD)
        {
            // 将 BGA 时间对齐到 BGM
            videoPlayer.time = audioTime;
            MelonLogger.Msg($"BGA/BGM 同步: 差值 {diff:F3}秒");
        }
    }
}
```

---

## Soft Sync（平滑同步）

```csharp
public static void SoftSync(VideoPlayer video, AudioSource audio)
{
    var videoTime = (float)video.time;
    var audioTime = audio.time;
    var diff = audioTime - videoTime;
    
    if (Mathf.Abs(diff) < SOFT_SYNC_IGNORE_THRESHOLD)
    {
        // 忽略
        return;
    }
    else if (Mathf.Abs(diff) < HARD_SYNC_THRESHOLD_SECONDS)
    {
        // Soft Sync：调节播放速度
        var speedAdjust = NORMAL_PLAYBACK_SPEED + (diff * SOFT_SYNC_ADJUSTMENT_FACTOR);
        video.playbackSpeed = Mathf.Clamp(speedAdjust, MIN_SOFT_SYNC_SPEED, MAX_SOFT_SYNC_SPEED);
        
        MelonLogger.Msg($"Soft Sync: 速度 {speedAdjust:F3}");
    }
    else
    {
        // Hard Sync：时间跳转
        video.time = audioTime;
        video.playbackSpeed = NORMAL_PLAYBACK_SPEED;
        
        MelonLogger.Msg($"Hard Sync: 跳转 {diff:F3}秒");
    }
}
```

---

## 视频事件处理

```csharp
public static void SetupVideoEvents(VideoPlayer player)
{
    // 准备完成
    player.prepareCompleted += (vp) =>
    {
        MelonLogger.Msg("视频准备完成");
    };
    
    // 开始播放
    player.started += (vp) =>
    {
        MelonLogger.Msg("视频开始播放");
    };
    
    // 播放结束
    player.loopPointReached += (vp) =>
    {
        MelonLogger.Msg("视频播放结束");
    };
    
    // 错误
    player.errorReceived += (vp, message) =>
    {
        MelonLogger.Error($"视频错误: {message}");
    };
}
```

---

## 视频质量设置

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

## 视频缓存

```csharp
public class VideoCache
{
    private static Dictionary<string, VideoClip> _cache = new Dictionary<string, VideoClip>();
    
    public static VideoClip GetClip(string path)
    {
        if (_cache.ContainsKey(path))
            return _cache[path];
        
        // 视频通常不进行缓存（体积大）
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

## 视频帧控制

```csharp
public static void SeekToFrame(VideoPlayer player, long frameNumber)
{
    if (player.canSetTime)
    {
        player.frame = frameNumber;
        MelonLogger.Msg($"跳转帧: {frameNumber}");
    }
}

public static void SeekToTime(VideoPlayer player, double seconds)
{
    if (player.canSetTime)
    {
        player.time = seconds;
        MelonLogger.Msg($"跳转时间: {seconds:F3}秒");
    }
}
```

---

## 视频信息日志输出

```csharp
public static void LogVideoInfo(VideoPlayer player)
{
    MelonLogger.Msg("=== VideoPlayer 信息 ===");
    MelonLogger.Msg($"URL: {player.url}");
    MelonLogger.Msg($"时长: {player.length:F2}秒");
    MelonLogger.Msg($"帧数: {player.frameCount}");
    MelonLogger.Msg($"FPS: {player.frameRate}");
    MelonLogger.Msg($"分辨率: {player.width}x{player.height}");
    MelonLogger.Msg($"播放中: {player.isPlaying}");
    MelonLogger.Msg($"已准备: {player.isPrepared}");
}
```

---

## 内存优化

```csharp
public static void OptimizeVideoMemory(VideoPlayer player)
{
    // 限制纹理尺寸
    if (player.targetTexture != null)
    {
        var maxSize = 1920;
        if (player.targetTexture.width > maxSize || player.targetTexture.height > maxSize)
        {
            var aspect = (float)player.targetTexture.width / player.targetTexture.height;
            var newWidth = maxSize;
            var newHeight = (int)(maxSize / aspect);
            
            player.targetTexture = CreateRenderTexture(newWidth, newHeight);
            MelonLogger.Msg($"调整视频纹理尺寸: {newWidth}x{newHeight}");
        }
    }
}
```

---

## 视频播放控制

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
