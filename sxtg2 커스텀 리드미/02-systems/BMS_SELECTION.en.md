[한국어](BMS_SELECTION.md) · [English](BMS_SELECTION.en.md) · [日本語](BMS_SELECTION.ja.md) · [简体中文](BMS_SELECTION.zh-CN.md)

> This is a translation of the Korean document.

# BMS Selection Rules

As of: 2026-05-15

## Current Responsible File

`Helpers/Track/BmsFileResolver.cs`

This file centrally manages BMS extensions and file selection rules.

## Supported Extensions

- `*.bms`
- `*.bme`
- `*.bml`

## Initial Scan

At initialization, `Main.BmsBootstrap` scans BMS files with the following flow:

```text
Main.ScanAndParseBmsFiles
  -> BmsFileResolver.FindRootAndAlbumBmsFiles
  -> BmsParser.ParseBmsFileWithStatistics
  -> Sets the first successful result in CustomChartInjector.SetParsedBmsNotes
```

The initial scan is for printing statistics and setting a default chart. Right before actual gameplay, it can be reloaded based on the selected track.

## Pre-Play Selection

```text
TextHook.LoadAndInjectBmsForTrack
  -> BmsFileResolver.FindForTrack(trackId, hwaFolder, albumFolder)
  -> BmsParser.ParseBmsFile
  -> CustomChartInjector.SetParsedBmsNotes
```

## Selection Priority

If `albumFolder` is present:

1. `{trackId}.bms/.bme/.bml` inside the album folder
2. First BMS/BME/BML inside the album folder

Subsequent fallbacks:

3. `{trackId}.bms/.bme/.bml` across all `hwa` subfolders
4. First BMS/BME/BML among `hwa` album folders
5. First BMS/BME/BML in the `hwa` root

## Usage in `TrackData` Injection

`TrackDataAnalyzer` obtains candidate album folders via `BmsFileResolver.GetAlbumFoldersOrRootWithBms`, and retrieves the BMS list for each folder via `BmsFileResolver.FindInFolder`.

## Caution

If multiple BMS files exist in the same folder, the first file is currently used. A multi-difficulty/pattern selection UI is not yet separately implemented.
