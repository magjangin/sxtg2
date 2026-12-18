[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文档为韩语原版的翻译。

# sxtg2 文档

本文件夹为 Sixtar Gate: STARTRAIL 专用 `sxtg2` 模组的文档集合。

当前文档以 2026-05-15 代码整理后的结构为基准重新梳理。旧版分析与评审文档保存在 `90-archive/` 中。

## 优先阅读文档

- [CURRENT_STATUS.zh-CN.md](CURRENT_STATUS.zh-CN.md)：当前代码状态与近期整理记录
- [00-overview/PROJECT_OVERVIEW.zh-CN.md](00-overview/PROJECT_OVERVIEW.zh-CN.md)：项目概述
- [00-overview/DOCUMENTATION.zh-CN.md](00-overview/DOCUMENTATION.zh-CN.md)：最新综合流程
- [03-development/CODE_STRUCTURE.zh-CN.md](03-development/CODE_STRUCTURE.zh-CN.md)：当前代码结构
- [01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md](01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md)：安装、`hwa` 文件夹部署与模组配置文件
- [01-user-guide/TROUBLESHOOTING.zh-CN.md](01-user-guide/TROUBLESHOOTING.zh-CN.md)：故障排查
- [02-systems/PLAY_OVERLAY.zh-CN.md](02-systems/PLAY_OVERLAY.zh-CN.md)：游玩场景判定条 / 按键显示叠加层

## 文件夹结构

```text
sxtg2 커스텀 리드미/
├── README.md
├── CURRENT_STATUS.md
├── 00-overview/       # 概述、整体流程、术语
├── 01-user-guide/     # 安装、文件夹部署、故障排查
├── 02-systems/        # BMS、媒体、分数、Hook 等详细系统
├── 03-development/    # 代码结构、实现细节、调试
└── 90-archive/        # 历史评审与旧版分析文档
```

## 基于最新代码的摘要

- 按 `sxtg2-mod/` 统计共有 87 个 C# 源文件（不含 `bin`、`obj`、`.vs`）。
- `BmsFileResolver` 统一管理 BMS 扩展名与文件选择规则。
- `SXGTReaderHook`、`InitialMediaFileScanner`、`NumberInterpolatorHook` 以及未使用的模型/操纵器/诊断文件均已移除。
- 分数与曲目结束判定由 `CustomChartInjector` 更新 `SXGTData.totalNotes` 和 `totalNoteWithTicks`。
- `TextHook` 目前仍作为游玩加载文本检测的辅助路径保留。

## 文档可靠度

`CURRENT_STATUS.zh-CN.md`、`00-overview/DOCUMENTATION.zh-CN.md` 与 `03-development/CODE_STRUCTURE.zh-CN.md` 是在最新代码整理后重新编写的文档。

`02-systems/` 中的部分早期详细文档可能仍混有历史说明。需要按最新状态判断时，请优先参考上述三篇文档。
