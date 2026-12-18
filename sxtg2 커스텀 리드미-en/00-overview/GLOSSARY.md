[한국어](../../sxtg2%20커스텀%20리드미/00-overview/GLOSSARY.md) · [English](GLOSSARY.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/GLOSSARY.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/GLOSSARY.md)

> This is a translation of the Korean document.

# Glossary - Common Across sxtg2 Documentation

As the documentation grows, terminology can easily become confusing, so common terms are collected in one place.

## Game / Data Structures

- **TrackData**: Game-side type holding song metadata (ID, display title string, etc.)
- **DisplayName**: When the mod writes a title, it uses Reflection `SetValue` on the instance **field** `DisplayName` (`TrackDataAnalyzer.Inject`). Other code paths reading the value try field and property candidates in order.
- **SXGTData**: Core object holding the game's "chart data" (per-lane note lists, etc.)
- **laneData**: Per-lane note storage inferred to have the form `Dictionary<int, List<Note>>`
- **Note / ShortNote / HoldNote**: Internal game note types (normal / hold)
- **nType**: Note type enum (e.g., `SHORT`, `HOLD`)
- **nColor**: Note color enum (e.g., `BLUE`, `RED`, `OPEN`)
- **duration**: Hold duration (in seconds)
- **tickTime**: Array of intermediate hold judgment / tick timings

## BMS Related

- **Measure**: Corresponds to `MMM` in BMS `#MMMCC:...`
- **Channel**: Corresponds to `CC` in BMS
- **Tick**: Floating-point position value calculated as `measure + (slotIndex / totalSlots)`
- **OPEN/CLOSE (04/05)**: Open note pair (special hold mapped to lane 9)

## Mod / Hooking Related

- **Hook**: Patch code that intercepts game methods using Harmony
- **Prefix/Postfix**: Harmony patch positions (before / after calling the original method)
- **OnPlaySceneStart**: Common play-startup processing (injection, media replacement, etc.) run after hooking key `ManagerPlay` methods

## Folders / Resources

- **`hwa` folder**: Subdirectory under the game folder where custom resources (BMS/BGM/BGA/thumbnail/text) are placed
- **Album folder**: First-level subfolder under `hwa` (used for track matching and resource lookup)
