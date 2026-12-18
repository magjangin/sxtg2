[한국어](environment-and-architecture.md) · [English](environment-and-architecture.en.md) · [日本語](environment-and-architecture.ja.md) · [简体中文](environment-and-architecture.zh-CN.md)

> This is a translation of the Korean document.

# sxtg2 Environment, Project Layout, and Build & Release Guide

> Updated 2026-12-17 (`v1.6.2`).
> **Notice — Legacy Mono Only Repository:** This repository (`magjangin/sxtg2`) is exclusively for the **Sixtar Gate: STARTRAIL legacy Mono build (Unity `2020.3.9f1`)**.
> The current successor repository supporting versions after the game's switch to IL2CPP on 2026-11-06 is **[https://github.com/magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**.

## 1. Project Overview

- **What it is:** A custom chart mod for the Sixtar Gate: STARTRAIL legacy Mono build (**v1.6.2**). Loads BMS charts and media from the local `hwa` folder, injects notes, adds custom `TrackData` to the song selection flow, replaces BGA/BGM/preview/thumbnail, and provides inventory custom note skins, judgment bar, key viewer, sudden/hidden/fade, and marathon mode.
- **Type:** Game mod (legacy Mono)
- **Current successor repository (IL2CPP):** `https://github.com/magjangin/sxtg2-update`
- **Last updated:** 2026-12-17 (`v1.6.2`)
- **Git remotes:**
  - `origin`: `https://github.com/magjangin/sxtg2.git`
  - `local`: `H:\local-repos\sxtg2.git`
- **Directory layout:**
  - `sxtg2-mod/`: Mod source code (25 C# files)
  - `sxtg2/`: Decompiled game `Assembly-CSharp` (excluded via `.gitignore`)
  - `sxtg2.LogicTests/`: Logic test project
  - `tools/CsOutlineGenerator/`: C# outline generator tool
  - `sxtg2 커스텀 리드미/`: User and architecture documentation
- **Existing docs to read first:**
  - [README.en.md](../README.en.md)
  - [CHANGELOG.md](../CHANGELOG.md)
  - [CURRENT_STATUS.en.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/CURRENT_STATUS.en.md)
  - [ARCHITECTURE.en.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/ARCHITECTURE.en.md)
  - [PROJECT_OVERVIEW.en.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/PROJECT_OVERVIEW.en.md)
  - [INSTALL_AND_LAYOUT.en.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/01-user-guide/INSTALL_AND_LAYOUT.en.md)
  - [PLAY_OVERLAY.en.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/02-systems/PLAY_OVERLAY.en.md)

## 2. Game Version and Pinning

| Game | Install Path | AppID | Steam Build ID (Observed) | AutoUpdateBehavior | .acf Read-Only |
| --- | --- | --- | --- | --- | --- |
| Sixtar Gate STARTRAIL custom mode | `H:\Sixtar Gate STARTRAIL custom mode` | - | Outside Steam library (manual copy) | - | - |

- Because it is a manual copy outside the Steam library, it is not affected by Steam auto-updates. The original version of this copy is **unverified**.

## 3. Runtime Backend and Decompilation Paths

- **Sixtar Gate STARTRAIL custom mode:** Unity / **Mono** / Unity `2020.3.9f1` / x64 (observed)
  - Installed MelonLoader: `0.7.3.0 (net6)` (observed)
  - Reference assemblies: `H:\Sixtar Gate STARTRAIL custom mode\Sixtar Gate STARTRAIL_Data\Managed\`
  - Current `Mods/` contents: `sxtg2.dll`
- **Target frameworks per project:**
  - Mod project `sxtg2-mod\sxtg2.csproj`: `v4.7.2` (legacy csproj)
  - Test project `sxtg2.LogicTests\sxtg2.LogicTests.csproj`: `net8.0` (SDK-style)
  - Tool project `tools\CsOutlineGenerator\CsOutlineGenerator.csproj`: `net10.0` (SDK-style)
  - Auxiliary project (decompiled source / dumper): `sxtg2\Assembly-CSharp.csproj`
- **Decompilation notes:** Decompiled files are not included in the repository. For Mono, inspect `<Game>_Data/Managed/Assembly-CSharp.dll` using `ilspycmd`; for IL2CPP, dump `MelonLoader/Il2CppAssemblies/` using `SignatureDumper`.

## 4. Build Commands and Deployment Paths

- **Solution:** `sxtg2.sln`
- **`sxtg2-mod\sxtg2.csproj`** (legacy csproj → requires Visual Studio MSBuild, `/p:Platform=x64` required, `/p:GamePath=...` overridable):
  ```powershell
  & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:UseSharedCompilation=false /nr:false /t:Build /v:minimal /nologo
  ```
- **`sxtg2.LogicTests\sxtg2.LogicTests.csproj`:**
  ```powershell
  dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release
  ```
- **`tools\CsOutlineGenerator\CsOutlineGenerator.csproj`:**
  ```powershell
  dotnet build "tools\CsOutlineGenerator\CsOutlineGenerator.csproj" -c Release
  ```
- **Build/deploy scripts:** `build-release.bat`, `build.bat`, `run-logic-tests.bat`
- **Deployment handling:** Handled by `build-release.bat` and `build.bat` (includes copying to `Mods\`)
  - Repository root is resolved from the batch file directory (`%~dp0`), so cloning to another path works. Only update `GAME_PATH` at the top if your game path differs.
  - Batch files are always checked out with CRLF via `.gitattributes` (LF can cause `cmd` to misparse labels and `goto`).
- **Deploy destination:** `H:\Sixtar Gate STARTRAIL custom mode\Mods\`
- **GitHub Releases:** `https://github.com/magjangin/sxtg2/releases` (binaries are attached to releases rather than committed to git)

## 5. GitHub Release Rules and Handover Checklist

- **GitHub release asset rules (2026-12-01 user instruction):**
  - When publishing a GitHub release, upload the built `.dll` file itself as the release asset. Do not wrap it in a `.zip`.
  - If multiple DLLs are needed, attach each `.dll` as an individual asset.
- **Checks for the next maintainer:**
  - Before making changes, compare the Build ID in Section 2 with `buildid` in the installed `.acf`. If they differ, verify hook target signatures first.
  - Once in-game behavior is verified, replace unverified items (such as the original version of the copy) with observed values.
