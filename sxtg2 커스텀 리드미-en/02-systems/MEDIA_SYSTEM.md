[한국어](../../sxtg2%20커스텀%20리드미/02-systems/MEDIA_SYSTEM.md) · [English](MEDIA_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/MEDIA_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/MEDIA_SYSTEM.md)

> This is a translation of the Korean document.

# Media System

As of: 2026-05-15

## Current Role

Finds BGA/BGM/preview files in the custom album folder and replaces the game's playback targets.

## BGA

Related files:

- `Hooks/Audio/BGAPlayerHook.cs`
- `Hooks/Audio/BgaFileResolver.cs`
- `Hooks/Audio/BgaVideoPlayerFinder.cs`

Flow:

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)
  -> BgaFileResolver.FindForAlbum
  -> BgaVideoPlayerFinder.Find
  -> VideoPlayer.url = file://...
```

Supported files:

- `*.mp4`

## BGM

Related files:

- `Hooks/Audio/BGMPlayerHook.cs`
- `Hooks/Audio/BGMPlayerHook.Playback.cs`
- `Hooks/Audio/BgmFileResolver.cs`
- `Hooks/Audio/BgmAudioSourceFinder.cs`

Flow:

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)
  -> BgmFileResolver.FindForAlbum
  -> BgmAudioSourceFinder.Find
  -> UnityWebRequestMultimedia.GetAudioClip
  -> AudioSource.clip replacement
```

Supported file priority:

1. `*.ogg`
2. `*.mp3`
3. `*.wav`

## Preview / Demo

Related files:

- `Hooks/Manager/ManagerMusicSelectHook.Preview.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.FileResolver.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.Audio.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.AudioSources.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Demo.*`

Intercepts preview calls for custom tracks, blocks the original preview, and plays the preview/music file from the album folder.

## Synchronization

Related files:

- `Hooks/Audio/BGABGMSyncHook.cs`

Periodically checks the time difference between BGA and BGM in `Main.OnUpdate` and performs soft/hard synchronization.

## Removed Structure

`InitialMediaFileScanner` has been removed. The mod no longer scans all media files at initialization, instead locating needed files from the album folder at actual replacement time.
