[한국어](../../sxtg2%20커스텀%20리드미/00-overview/PROJECT_OVERVIEW.md) · [English](PROJECT_OVERVIEW.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/PROJECT_OVERVIEW.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/PROJECT_OVERVIEW.md)

> This is a translation of the Korean document.

# Project Overview

`sxtg2` is a MelonLoader-based custom mod for Sixtar Gate: STARTRAIL.

Its primary purpose is to inject BMS charts and media files placed in the `hwa` folder into gameplay.

## Key Features

- BMS file parsing and custom note injection
- Custom `TrackData` injection
- Custom BGA/BGM replacement
- BGA/BGM time synchronization
- Custom thumbnail and preview music application
- Score cap adjustment for custom charts
- Custom jacket thumbnail application after the vanilla pause entry point

## Current Main Structure

```text
sxtg2-mod/
├── Main/          # MelonMod entry point, init/update, and BMS bootstrap
├── Features/      # Custom play flow, scene detection, TrackData injection
├── Hooks/         # Harmony hooks and game object replacement
├── Helpers/       # Reflection, Track, Screen, Pause, and other helpers
├── Loaders/       # BMS / track info parsers
└── Processors/    # Converts and injects BMS notes into game notes
```

## Recent Cleanup Summary

- Removed old experimental/diagnostic hooks.
- Consolidated BMS file selection rules into `BmsFileResolver`.
- Removed the `targetBestScore` modification path that caused type mismatches during score adjustment.
- Reorganized the root documentation folder into topic-based subfolders.

## Reference

For the most up-to-date actual code flow, check [DOCUMENTATION.md](DOCUMENTATION.md) and [../CURRENT_STATUS.md](../CURRENT_STATUS.md) first.
