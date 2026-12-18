[한국어](environment-and-architecture.md) · [English](environment-and-architecture.en.md) · [日本語](environment-and-architecture.ja.md) · [简体中文](environment-and-architecture.zh-CN.md)

> 本文档为韩语原版的翻译。

# sxtg2 环境、项目结构及构建与发布指南

> 更新日期 2026-12-17（`v1.6.2`）。
> **注意 — 仅限旧版 Mono 仓库：** 本仓库（`magjangin/sxtg2`）专用于 **Sixtar Gate: STARTRAIL 旧版 Mono 构建（Unity `2020.3.9f1`）**。
> 2026-11-06 游戏转为 IL2CPP 后对应现行版本的后续仓库为 **[https://github.com/magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**。

## 1. 项目概述

- **项目内容：** 适用于 Sixtar Gate: STARTRAIL 旧版 Mono 构建的自定义谱面模组（**v1.6.2**）。从本地 `hwa` 文件夹加载 BMS 谱面与媒体，注入音符，在选曲流程中加入自定义 `TrackData`，替换 BGA/BGM/试听/缩略图，并提供背包自定义音符皮肤、判定条、按键显示、上隐/下隐/渐入渐出及马拉松模式。
- **类型：** 游戏模组（旧版 Mono）
- **现行后续仓库（IL2CPP）：** `https://github.com/magjangin/sxtg2-update`
- **最近修改日期：** 2026-12-17（`v1.6.2`）
- **Git 远程：**
  - `origin`: `https://github.com/magjangin/sxtg2.git`
  - `local`: `H:\local-repos\sxtg2.git`
- **目录结构：**
  - `sxtg2-mod/`：模组源码（25 个 C# 文件）
  - `sxtg2/`：游戏 `Assembly-CSharp` 反编译源码（已通过 `.gitignore` 排除）
  - `sxtg2.LogicTests/`：逻辑测试项目
  - `tools/CsOutlineGenerator/`：C# 大纲生成工具
  - `sxtg2 커스텀 리드미/`：用户与架构文档
- **优先阅读的现有文档：**
  - [README.zh-CN.md](../README.zh-CN.md)
  - [CHANGELOG.md](../CHANGELOG.md)
  - [CURRENT_STATUS.zh-CN.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/CURRENT_STATUS.zh-CN.md)
  - [ARCHITECTURE.zh-CN.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/ARCHITECTURE.zh-CN.md)
  - [PROJECT_OVERVIEW.zh-CN.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/PROJECT_OVERVIEW.zh-CN.md)
  - [INSTALL_AND_LAYOUT.zh-CN.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md)
  - [PLAY_OVERLAY.zh-CN.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/02-systems/PLAY_OVERLAY.zh-CN.md)

## 2. 游戏版本与锁定状态

| 游戏 | 安装路径 | AppID | Steam Build ID（实测） | AutoUpdateBehavior | .acf 只读 |
| --- | --- | --- | --- | --- | --- |
| Sixtar Gate STARTRAIL custom mode | `H:\Sixtar Gate STARTRAIL custom mode` | - | Steam 库外（手动副本） | - | - |

- 由于是 Steam 库外的手动副本，不受 Steam 自动更新影响。该副本的原版版本号**未确认**。

## 3. 运行时后端与反编译路径

- **Sixtar Gate STARTRAIL custom mode：** Unity / **Mono** / Unity `2020.3.9f1` / x64（实测）
  - 已安装的 MelonLoader：`0.7.3.0 (net6)`（实测）
  - 引用程序集：`H:\Sixtar Gate STARTRAIL custom mode\Sixtar Gate STARTRAIL_Data\Managed\`
  - 当前 `Mods/` 内容：`sxtg2.dll`
- **各项目目标框架：**
  - 模组项目 `sxtg2-mod\sxtg2.csproj`：`v4.7.2`（旧式 csproj）
  - 测试项目 `sxtg2.LogicTests\sxtg2.LogicTests.csproj`：`net8.0`（SDK 风格）
  - 工具项目 `tools\CsOutlineGenerator\CsOutlineGenerator.csproj`：`net10.0`（SDK 风格）
  - 辅助项目（反编译源码与转储）：`sxtg2\Assembly-CSharp.csproj`
- **反编译说明：** 仓库不包含反编译文件。Mono 使用 `ilspycmd` 查看 `<Game>_Data/Managed/Assembly-CSharp.dll`，IL2CPP 使用 `SignatureDumper` 转储 `MelonLoader/Il2CppAssemblies/` 进行查看。

## 4. 构建命令与部署路径

- **解决方案：** `sxtg2.sln`
- **`sxtg2-mod\sxtg2.csproj`**（旧式 csproj → 需要 Visual Studio MSBuild，必须加 `/p:Platform=x64`，可通过 `/p:GamePath=...` 覆盖）：
  ```powershell
  & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:UseSharedCompilation=false /nr:false /t:Build /v:minimal /nologo
  ```
- **`sxtg2.LogicTests\sxtg2.LogicTests.csproj`：**
  ```powershell
  dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release
  ```
- **`tools\CsOutlineGenerator\CsOutlineGenerator.csproj`：**
  ```powershell
  dotnet build "tools\CsOutlineGenerator\CsOutlineGenerator.csproj" -c Release
  ```
- **构建/部署脚本：** `build-release.bat`、`build.bat`、`run-logic-tests.bat`
- **部署处理：** 由 `build-release.bat`、`build.bat` 处理（包含复制到 `Mods\` 路径）
  - 仓库路径基于批处理文件所在目录（`%~dp0`）定位，因此克隆到其他路径也能运行。只需修改顶部的 `GAME_PATH` 即可。
  - 批处理文件通过 `.gitattributes` 始终以 CRLF 检出（若为 LF，cmd 可能会错误解析标签与 `goto`）。
- **部署位置：** `H:\Sixtar Gate STARTRAIL custom mode\Mods\`
- **GitHub Releases：** `https://github.com/magjangin/sxtg2/releases`（二进制文件不提交到 git，而是作为 Release 附件发布）

## 5. GitHub Release 发布规则与交接检查表

- **GitHub Release 资源规则（2026-12-01 用户指示）：**
  - 发布到 GitHub Release 时，直接将构建好的 `.dll` 文件本身作为 Release 资源上传，不要打包成 `.zip`。
  - 若需要多个 DLL，则将每个 `.dll` 作为独立资源分别上传。
- **后续维护者检查事项：**
  - 动手修改前先对比第 2 节的 Build ID 与当前安装副本 `.acf` 中的 `buildid`。若不一致，需先重新核对 Hook 目标签名。
  - 在游戏内确认运行正常后，将未确认项（如副本原版版本号等）更新为实际观测值。
