[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/TROUBLESHOOTING.md) · [English](../../sxtg2%20커스텀%20리드미-en/01-user-guide/TROUBLESHOOTING.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/01-user-guide/TROUBLESHOOTING.md) · [简体中文](TROUBLESHOOTING.md)

> 本文档为韩语原版的翻译。

# 故障排查（汇总） - 基于 sxtg2

虽然 `DOCUMENTATION.md` 中也有故障排查内容，但实际案例增长很快，因此单独拆分为本篇文档。

## 1) 自定义谱面未注入

### 检查 1：`hwa` 文件夹是否存在？

- 旧版实现中 `sxtg2` 不会自动创建 `hwa` 文件夹。
- 若缺少 `{游戏安装文件夹}\hwa\`，BMS/媒体查找会失败。

### 检查 2：游玩加载时是否检测到 `"커스텀 차트"` 文本？

- `TextHook` 在 Play/Loading 场景检测到 `"커스텀 차트"` 字符串时会尝试基于曲目的 BMS 解析。
- 请检查日志中是否出现 `[TextHook] '커스텀 차트' 텍스트 감지!`。

### 检查 3：游玩开始 Hook 中是否调用了最终注入？

- 在 `ManagerPlayHook` 日志中确认 `set_bms` / `FetchBMSToModules` / `GetPatternFromDir` 是否被调用。
- 之后必须出现 `[SXGTDataHook] ProcessPendingNoteRemovalAndInjection 호출됨`，实际注入才会继续执行。

## 2) 长条音符异常（长度为 0，缺少 `tickTime`）

- 可能原因
  - BMS 中缺少 02-03（或 04-05）的尾音符
  - HoldNote 构造函数选择失败，导致 `duration`/`tickTime` 未正确写入
- 检查点
  - 查看初始化时输出的“尾音符缺失统计”（`Main.ScanAndParseBmsFiles`）
  - 查看 `CustomChartInjector` 日志中 HoldNote `duration`/`tickTime` 构造函数是否调用成功

## 3) BGA/BGM 未被替换

- 游玩开始 Hook 中 `BGAPlayerHook/BGMPlayerHook` 会尝试执行 1 次替换。
- 若替换延迟或失败：
  - BGA：可能尚未找到 `VideoPlayer`（之后不会再次调用，若游玩开始时查找失败则可能无法替换）
  - BGM：目标 `AudioSource` 选择失败或加载失败（`UnityWebRequest` 错误）

## 4) BGA 与 BGM 持续不同步

- `BGABGMSyncHook` 会以**较短的基准间隔**进行检查，并根据误差范围采用两种方式校正：
  - **小到中等误差区间**：通过调节播放速度进行 **Soft Sync**（平滑过渡不跳帧）
  - **大误差区间**：强制对齐时间的 **Hard Sync**
- 若 BGA 或 BGM 任一方未在播放，同步机制不会生效。

## 5) 分数 / 通关音效异常

- 自制谱面的分数与曲目结束判定通过将注入的音符数写入 `SXGTData.totalNotes`/`totalNoteWithTicks` 来实现，不使用 `MaxScore` 修正 Hook。
- 通关音效不由模组替换，而是直接播放游戏原版音效。
- **（2026-07-18 已修复）曲目中途突然播放通关音效**：原因是 `totalNotes`/`totalNoteWithTicks` 仍保留供体曲目的音符数而非自制谱面的。已修改 `CustomChartInjector` 在注入音符后立即按实际注入数量重新计算这两个值。详情请参阅 `02-systems/SCORE_SYSTEM.md`。
  - 检查点：确认日志中是否输出 `[CustomChartInjector] 노트 개수 재계산 완료: totalNotes=..., totalNoteWithTicks=...`，且其数值接近实际自定义 BMS 文件的音符数而非供体曲目。
  - 若出现找不到 `totalNotes`/`totalNoteWithTicks` 字段的警告，可能是游戏版本变更导致字段名发生变化（`ReflectionMemberNames.SXGTDataMembers`）。
- **（2026-07-18）移除通关音效替换代码**：修复上述根本原因后，实机确认 `Clear_FullCombo`/`Clear_Normal` 能在正常时机播放，因此删除了 `KeyBlue_Tam` 替换以及 `SoundObject.Play`/`PlayAndDestroy` Hook。
