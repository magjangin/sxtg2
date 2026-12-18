[한국어](PROJECT_OVERVIEW.md) · [English](PROJECT_OVERVIEW.en.md) · [日本語](PROJECT_OVERVIEW.ja.md) · [简体中文](PROJECT_OVERVIEW.zh-CN.md)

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

For the most up-to-date actual code flow, check [DOCUMENTATION.en.md](DOCUMENTATION.en.md) and [../CURRENT_STATUS.en.md](../CURRENT_STATUS.en.md) first.
