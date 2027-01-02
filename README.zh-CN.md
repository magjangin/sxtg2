[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# sxtg2

> **说明（仅限旧版 Mono）：** 本仓库仅适用于 Sixtar Gate: STARTRAIL 的**旧版 Mono 构建（Unity `2020.3.9f1`）**。  
> **2026-11-06 游戏转为 IL2CPP** 之后的版本，现行模组在后续仓库 **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)** 中开发和发布。

`sxtg2` 是一个用于 Sixtar Gate: STARTRAIL（旧版 Mono 构建）的 MelonLoader 模组，可从本地 `hwa` 文件夹加载 BMS 谱面和媒体文件。

## 主要功能

- 解析 BMS 谱面并将自定义音符注入游玩（支持 `#mmm02` 变拍、`#mmm03`/`#mmm08` BPM 变速、`#STOPxx`/`#mmm09` 停顿，以及 3 位数的 `#BPMxxx`）
- 对于含有 `#RANDOM`/`#IF`、`#SWITCH` 分支的 BMS，只读取第 1 个分支（`#SETRANDOM n`、`#SETSWITCH n` 时为第 n 个），因此每次都是同一份谱面。
- 在选曲流程中加入自定义 TrackData，并拦截自制曲目的排行榜提交和记录保存
- 替换自定义曲目的 BGA、BGM、试听和缩略图，并同步 BGA/BGM 播放
- 自定义音符皮肤（`CustomNotes/` + 背包中的“自定义音符”项）
- 实时判定条（`JudgmentBar`）、按键显示（`KeyViewer`）、上隐/下隐/渐入渐出、音符抖动、速度混乱、自制曲目马拉松
- 通过 `SafePatcher` 按类隔离补丁，进入游玩场景时自动重新加载 `SaveCustomKey/config.txt`

## 仓库结构

```text
sxtg2-mod/              # MelonLoader 主模组项目（v1.11.2，46 个 C# 文件）
sxtg2.LogicTests/       # .NET 8 逻辑测试运行项目（101 个测试）
sxtg2 커스텀 리드미/    # 项目、系统和用户文档
CHANGELOG.md            # 各版本更新日志（v1.6.0 起）
sxtg2.sln               # Visual Studio 解决方案
build.bat               # Debug (x64) 构建并复制到本地 Mods
build-release.bat       # Release (x64) 构建并复制到本地 Mods
```

## 环境要求

- Windows
- Sixtar Gate: STARTRAIL（**旧版 Mono / Unity 2020.3.9f1** 副本）
- 已安装到游戏中的 MelonLoader（兼容 `net35`）
- 用于构建主模组项目的 Visual Studio / MSBuild
- 用于运行 `sxtg2.LogicTests` 的 .NET 8 SDK

主项目以 .NET Framework 4.7.2（`x64`）为目标，并引用 `$(GamePath)`（默认值：`H:\Sixtar Gate STARTRAIL custom mode`）下的 MelonLoader、Harmony 和 Unity 程序集。

## 构建

构建脚本使用各文件顶部的 `GAME_PATH` / `SOURCE_ROOT`，也可以在调用 MSBuild 时通过 `/p:GamePath="..."` 传入路径。

```bat
build.bat
```

Release（优化的 `x64`）构建请使用下面的脚本。

```bat
build-release.bat
```

也可以直接用 MSBuild 构建。

```powershell
msbuild "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:GamePath="H:\Sixtar Gate STARTRAIL custom mode"
```

发布用的二进制文件可以在 GitHub 仓库的 [Releases](https://github.com/magjangin/sxtg2/releases) 页面下载。

## 放置自定义内容

在游戏安装目录下创建 `hwa` 文件夹，其下的第一级文件夹可作为专辑文件夹使用。

```text
{游戏文件夹}\hwa\
  Album_A\
    trackinfo.txt
    chart.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
```

支持的谱面扩展名为 `.bms`、`.bme`、`.bml`。BGM 查找支持 `.ogg`、`.mp3`、`.wav`，BGA 查找使用 `.mp4`。

## 测试

在仓库根目录运行逻辑测试脚本。

```bat
run-logic-tests.bat
```

## 文档

详细内容请从以下文档开始阅读。

- [文档目录](sxtg2%20커스텀%20리드미-zh-CN/README.md)
- [项目概述](sxtg2%20커스텀%20리드미-zh-CN/00-overview/PROJECT_OVERVIEW.md)
- [安装与文件夹结构](sxtg2%20커스텀%20리드미-zh-CN/01-user-guide/INSTALL_AND_LAYOUT.md)
- [当前状态](sxtg2%20커스텀%20리드미-zh-CN/CURRENT_STATUS.md)
