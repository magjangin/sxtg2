[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean document.

# sxtg2 Documentation

This folder is the documentation collection for the `sxtg2` mod for Sixtar Gate: STARTRAIL.

The current documents were reorganized around the post-2026-05-15 code cleanup structure. Older analysis and review documents are archived in `90-archive/`.

## Documents to Read First

- [CURRENT_STATUS.en.md](CURRENT_STATUS.en.md): Current code status and recent cleanup details
- [00-overview/PROJECT_OVERVIEW.en.md](00-overview/PROJECT_OVERVIEW.en.md): Project overview
- [00-overview/DOCUMENTATION.en.md](00-overview/DOCUMENTATION.en.md): Latest comprehensive flow
- [03-development/CODE_STRUCTURE.en.md](03-development/CODE_STRUCTURE.en.md): Current code structure
- [01-user-guide/INSTALL_AND_LAYOUT.en.md](01-user-guide/INSTALL_AND_LAYOUT.en.md): Installation, `hwa` folder layout, and mod configuration file
- [01-user-guide/TROUBLESHOOTING.en.md](01-user-guide/TROUBLESHOOTING.en.md): Troubleshooting
- [02-systems/PLAY_OVERLAY.en.md](02-systems/PLAY_OVERLAY.en.md): Play scene JudgmentBar / KeyViewer overlays

## Folder Structure

```text
sxtg2 커스텀 리드미/
├── README.md
├── CURRENT_STATUS.md
├── 00-overview/       # Overview, overall flow, glossary
├── 01-user-guide/     # Installation, folder layout, troubleshooting
├── 02-systems/        # Detailed systems: BMS, media, score, hooks, etc.
├── 03-development/    # Code structure, implementation details, debugging
└── 90-archive/        # Legacy reviews and archived analysis docs
```

## Summary Based on Latest Code

- There are 87 C# source files under `sxtg2-mod/` (excluding `bin`, `obj`, `.vs`).
- `BmsFileResolver` centrally manages BMS extensions and file selection rules.
- `SXGTReaderHook`, `InitialMediaFileScanner`, `NumberInterpolatorHook`, and unused models/manipulators/diagnostic files have been removed.
- For score and song-end judgment, `CustomChartInjector` updates `SXGTData.totalNotes` and `totalNoteWithTicks`.
- `TextHook` still remains as a secondary path for detecting play-loading text.

## Document Reliability

`CURRENT_STATUS.en.md`, `00-overview/DOCUMENTATION.en.md`, and `03-development/CODE_STRUCTURE.en.md` were rewritten after the recent code cleanup.

Some older detailed documents in `02-systems/` may still contain historical descriptions. When making decisions based on the latest state, prioritize the three documents above.
