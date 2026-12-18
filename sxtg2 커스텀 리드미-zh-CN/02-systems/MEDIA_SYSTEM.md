[한국어](../../sxtg2%20커스텀%20리드미/02-systems/MEDIA_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/MEDIA_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/MEDIA_SYSTEM.md) · [简体中文](MEDIA_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 媒体系统

基准日期：2026-05-15

## 当前职责

在自定义专辑文件夹中查找 BGA/BGM/试听文件，并替换游戏的播放目标。

## BGA

相关文件：

- `Hooks/Audio/BGAPlayerHook.cs`
- `Hooks/Audio/BgaFileResolver.cs`
- `Hooks/Audio/BgaVideoPlayerFinder.cs`

流程：

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)
  -> BgaFileResolver.FindForAlbum
  -> BgaVideoPlayerFinder.Find
  -> VideoPlayer.url = file://...
```

支持文件：

- `*.mp4`

## BGM

相关文件：

- `Hooks/Audio/BGMPlayerHook.cs`
- `Hooks/Audio/BGMPlayerHook.Playback.cs`
- `Hooks/Audio/BgmFileResolver.cs`
- `Hooks/Audio/BgmAudioSourceFinder.cs`

流程：

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)
  -> BgmFileResolver.FindForAlbum
  -> BgmAudioSourceFinder.Find
  -> UnityWebRequestMultimedia.GetAudioClip
  -> AudioSource.clip 替换
```

支持文件优先级：

1. `*.ogg`
2. `*.mp3`
3. `*.wav`

## Preview / Demo

相关文件：

- `Hooks/Manager/ManagerMusicSelectHook.Preview.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.FileResolver.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.Audio.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.AudioSources.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Demo.*`

拦截自制曲目的 preview 调用并阻断原版试听后，播放专辑文件夹中的 preview/music 文件。

## 同步

相关文件：

- `Hooks/Audio/BGABGMSyncHook.cs`

在 `Main.OnUpdate` 中定期检查 BGA/BGM 时间差，并执行 soft/hard 同步校正。

## 已移除的结构

`InitialMediaFileScanner` 已移除。目前不再在初始化时扫描所有媒体文件，而是在实际替换时从所需专辑文件夹中查找文件。
