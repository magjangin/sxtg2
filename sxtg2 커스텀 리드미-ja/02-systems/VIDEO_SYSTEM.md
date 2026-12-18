[한국어](../../sxtg2%20커스텀%20리드미/02-systems/VIDEO_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/VIDEO_SYSTEM.md) · [日本語](VIDEO_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/VIDEO_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# 🎬 ビデオシステム

**BGA 差し替えおよびビデオ処理システム**

---

## BGA 差し替えフロー

```csharp
public class BGAPlayerHook
{
    private static bool _bgaReplaced = false;

    public static void ReplacePlaySceneBGA(string customAlbumFolder)
    {
        if (_bgaReplaced) return;

        // 1. VideoPlayer 探索
        var videoPlayers = UnityEngine.Object.FindObjectsOfType<VideoPlayer>();
        
        foreach (var player in videoPlayers)
        {
            // 2. BGA ファイル探索
            var bgaPath = BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
            
            if (bgaPath != null)
            {
                // 3. URL 設定および再生
                player.url = "file://" + bgaPath;
                player.Play();
                
                _bgaReplaced = true;
                MelonLogger.Msg($"BGA 差し替え完了: {Path.GetFileName(bgaPath)}");
                break;
            }
        }
    }
}
```

現在の実装は以下のファイルへ責務が分かれています。

- `BGAPlayerHook.cs`: BGA 差し替え状態と `VideoPlayer` 設定
- `BgaFileResolver.cs`: カスタムアルバムフォルダから `*.mp4` 選択
- `BgaVideoPlayerFinder.cs`: シーンから差し替え対象 `VideoPlayer` 探索
- `InitialMediaFileScanner.cs`: 初期 `hwa` フォルダの最初の BGA スキャン（過去）

---

## BGA ファイル探索

```csharp
private static string ResolveBgaFile()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    // 1. アルバムフォルダから探索
    var albumPath = FindAlbumFolder();
    if (albumPath != null)
    {
        var bga = FindBgaInFolder(albumPath);
        if (bga != null) return bga;
    }
    
    // 2. hwa ルートから探索
    return FindBgaInFolder(hwaPath);
}

private static string FindBgaInFolder(string folder)
{
    // MP4 ファイル探索
    var mp4Files = Directory.GetFiles(folder, "*.mp4", SearchOption.TopDirectoryOnly);
    
    if (mp4Files.Length > 0)
    {
        // video.mp4 優先
        var videoFile = mp4Files.FirstOrDefault(f => 
            Path.GetFileNameWithoutExtension(f).Equals("video", StringComparison.OrdinalIgnoreCase)
        );
        
        return videoFile ?? mp4Files[0];
    }
    
    return null;
}
```

プレイ中の差し替えは `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` を使用します。そのため現在のカスタムトラックのアルバムフォルダにある mp4 のみを使い、通常トラックまでルートファイルで上書きしてしまう状況を避けます。

---

## `VideoPlayer` 設定

```csharp
public static void ConfigureVideoPlayer(VideoPlayer player, string videoPath)
{
    // ソース設定
    player.source = VideoSource.Url;
    player.url = "file://" + videoPath;
    
    // 再生設定
    player.isLooping = false;
    player.playOnAwake = false;
    player.skipOnDrop = true;
    
    // オーディオ設定（BGA は無音）
    player.audioOutputMode = VideoAudioOutputMode.None;
    
    // レンダーモード
    player.renderMode = VideoRenderMode.MaterialOverride;
    
    // 準備完了イベント
    player.prepareCompleted += OnVideoPrepared;
    
    // 準備開始
    player.Prepare();
}

private static void OnVideoPrepared(VideoPlayer player)
{
    MelonLogger.Msg("ビデオ準備完了");
    player.Play();
}
```

実際の差し替え時には既存再生を止めた後、`source = VideoSource.Url`、`url = file://...`、`clip = null`、`audioOutputMode = None`、`skipOnDrop = true` を設定して `Prepare()` を試みます。`Prepare()` 失敗は警告のみ残してフローを継続します。

---

## ビデオ同期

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
        
        // 時間差計算
        var videoTime = (float)videoPlayer.time;
        var audioTime = audioSource.time;
        var diff = Mathf.Abs(videoTime - audioTime);
        
        if (diff > SYNC_THRESHOLD)
        {
            // BGA 時間を BGM に合わせる
            videoPlayer.time = audioTime;
            MelonLogger.Msg($"BGA/BGM 同期: 差 {diff:F3}秒");
        }
    }
}
```

---

## Soft Sync（滑らかな同期）

```csharp
public static void SoftSync(VideoPlayer video, AudioSource audio)
{
    var videoTime = (float)video.time;
    var audioTime = audio.time;
    var diff = audioTime - videoTime;
    
    if (Mathf.Abs(diff) < SOFT_SYNC_IGNORE_THRESHOLD)
    {
        // 無視
        return;
    }
    else if (Mathf.Abs(diff) < HARD_SYNC_THRESHOLD_SECONDS)
    {
        // Soft Sync: 再生速度調整
        var speedAdjust = NORMAL_PLAYBACK_SPEED + (diff * SOFT_SYNC_ADJUSTMENT_FACTOR);
        video.playbackSpeed = Mathf.Clamp(speedAdjust, MIN_SOFT_SYNC_SPEED, MAX_SOFT_SYNC_SPEED);
        
        MelonLogger.Msg($"Soft Sync: 速度 {speedAdjust:F3}");
    }
    else
    {
        // Hard Sync: 時間ジャンプ
        video.time = audioTime;
        video.playbackSpeed = NORMAL_PLAYBACK_SPEED;
        
        MelonLogger.Msg($"Hard Sync: {diff:F3}秒ジャンプ");
    }
}
```

---

## ビデオイベント処理

```csharp
public static void SetupVideoEvents(VideoPlayer player)
{
    // 準備完了
    player.prepareCompleted += (vp) =>
    {
        MelonLogger.Msg("ビデオ準備完了");
    };
    
    // 再生開始
    player.started += (vp) =>
    {
        MelonLogger.Msg("ビデオ再生開始");
    };
    
    // 再生終了
    player.loopPointReached += (vp) =>
    {
        MelonLogger.Msg("ビデオ再生終了");
    };
    
    // エラー
    player.errorReceived += (vp, message) =>
    {
        MelonLogger.Error($"ビデオエラー: {message}");
    };
}
```

---

## ビデオ品質設定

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

## ビデオキャッシュ

```csharp
public class VideoCache
{
    private static Dictionary<string, VideoClip> _cache = new Dictionary<string, VideoClip>();
    
    public static VideoClip GetClip(string path)
    {
        if (_cache.ContainsKey(path))
            return _cache[path];
        
        // ビデオは通常キャッシュしない（容量大）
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

## ビデオフレーム制御

```csharp
public static void SeekToFrame(VideoPlayer player, long frameNumber)
{
    if (player.canSetTime)
    {
        player.frame = frameNumber;
        MelonLogger.Msg($"フレーム移動: {frameNumber}");
    }
}

public static void SeekToTime(VideoPlayer player, double seconds)
{
    if (player.canSetTime)
    {
        player.time = seconds;
        MelonLogger.Msg($"時間移動: {seconds:F3}秒");
    }
}
```

---

## ビデオ情報ロギング

```csharp
public static void LogVideoInfo(VideoPlayer player)
{
    MelonLogger.Msg("=== VideoPlayer 情報 ===");
    MelonLogger.Msg($"URL: {player.url}");
    MelonLogger.Msg($"長さ: {player.length:F2}秒");
    MelonLogger.Msg($"フレーム数: {player.frameCount}");
    MelonLogger.Msg($"FPS: {player.frameRate}");
    MelonLogger.Msg($"解像度: {player.width}x{player.height}");
    MelonLogger.Msg($"再生中: {player.isPlaying}");
    MelonLogger.Msg($"準備済み: {player.isPrepared}");
}
```

---

## メモリ最適化

```csharp
public static void OptimizeVideoMemory(VideoPlayer player)
{
    // テクスチャサイズ制限
    if (player.targetTexture != null)
    {
        var maxSize = 1920;
        if (player.targetTexture.width > maxSize || player.targetTexture.height > maxSize)
        {
            var aspect = (float)player.targetTexture.width / player.targetTexture.height;
            var newWidth = maxSize;
            var newHeight = (int)(maxSize / aspect);
            
            player.targetTexture = CreateRenderTexture(newWidth, newHeight);
            MelonLogger.Msg($"ビデオテクスチャサイズ調整: {newWidth}x{newHeight}");
        }
    }
}
```

---

## ビデオ再生制御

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
