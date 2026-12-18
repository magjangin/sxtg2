[한국어](../../sxtg2%20커스텀%20리드미/02-systems/MEDIA_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/MEDIA_SYSTEM.md) · [日本語](MEDIA_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/MEDIA_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# メディアシステム

基準日: 2026-05-15

## 現在の役割

カスタムアルバムフォルダ内の BGA/BGM/プレビューファイルを探し、ゲームの再生対象を差し替えます。

## BGA

関連ファイル:

- `Hooks/Audio/BGAPlayerHook.cs`
- `Hooks/Audio/BgaFileResolver.cs`
- `Hooks/Audio/BgaVideoPlayerFinder.cs`

フロー:

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)
  -> BgaFileResolver.FindForAlbum
  -> BgaVideoPlayerFinder.Find
  -> VideoPlayer.url = file://...
```

対応ファイル:

- `*.mp4`

## BGM

関連ファイル:

- `Hooks/Audio/BGMPlayerHook.cs`
- `Hooks/Audio/BGMPlayerHook.Playback.cs`
- `Hooks/Audio/BgmFileResolver.cs`
- `Hooks/Audio/BgmAudioSourceFinder.cs`

フロー:

```text
CustomPlayStartupFlow.ReplaceMedia
  -> BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)
  -> BgmFileResolver.FindForAlbum
  -> BgmAudioSourceFinder.Find
  -> UnityWebRequestMultimedia.GetAudioClip
  -> AudioSource.clip 差し替え
```

対応ファイル優先順位:

1. `*.ogg`
2. `*.mp3`
3. `*.wav`

## Preview / Demo

関連ファイル:

- `Hooks/Manager/ManagerMusicSelectHook.Preview.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.FileResolver.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.Audio.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Preview.AudioSources.cs`
- `Hooks/Manager/ManagerMusicSelectHook.Demo.*`

カスタムトラックの preview 呼び出しを横取りして元の preview をブロックした後、アルバムフォルダの preview/music ファイルを再生します。

## 同期

関連ファイル:

- `Hooks/Audio/BGABGMSyncHook.cs`

`Main.OnUpdate` で定期的に BGA/BGM 時間差を確認し、soft/hard 補正を行います。

## 削除された構造

`InitialMediaFileScanner` は削除されました。現在は初期化時に全メディアファイルをスキャンせず、実際の差し替え時点で必要なアルバムフォルダからファイルを探します。
