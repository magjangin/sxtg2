[한국어](../../sxtg2%20커스텀%20리드미/00-overview/PROJECT_OVERVIEW.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/PROJECT_OVERVIEW.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/PROJECT_OVERVIEW.md) · [简体中文](PROJECT_OVERVIEW.md)

> 本文档为韩语原版的翻译。

# 项目概述

`sxtg2` 是一个基于 MelonLoader 的 Sixtar Gate: STARTRAIL 自定义模组。

其主要目的是将放置在 `hwa` 文件夹中的 BMS 谱面和媒体文件注入到游戏游玩中。

## 主要功能

- BMS 文件解析与自定义音符注入
- 自定义 TrackData 注入
- 自定义 BGA/BGM 替换
- BGA/BGM 时间同步
- 应用自定义缩略图与试听音频
- 自定义谱面分数上限修正
- 在原版暂停入口之后应用自定义曲绘缩略图

## 当前主要结构

```text
sxtg2-mod/
├── Main/          # MelonMod 入口点、初始化/更新与 BMS 引导
├── Features/      # 自定义游玩流程、场景检测、TrackData 注入
├── Hooks/         # Harmony Hook 与游戏对象替换
├── Helpers/       # Reflection、Track、Screen、Pause 等辅助功能
├── Loaders/       # BMS / track info 解析器
└── Processors/    # 将 BMS 音符转换并注入为游戏音符
```

## 当前已整理内容

- 移除了陈旧的实验与诊断 Hook。
- 将 BMS 文件选择规则集中到 `BmsFileResolver`。
- 移除了分数修正中曾引发类型不匹配的 `targetBestScore` 修改路径。
- 将根文档目录按主题重新整理为子文件夹。

## 参考

最新的实际代码流程请优先查阅 [DOCUMENTATION.md](DOCUMENTATION.md) 和 [../CURRENT_STATUS.md](../CURRENT_STATUS.md)。
