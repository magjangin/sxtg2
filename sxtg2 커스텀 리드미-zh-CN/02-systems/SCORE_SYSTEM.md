[한국어](../../sxtg2%20커스텀%20리드미/02-systems/SCORE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/SCORE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/SCORE_SYSTEM.md) · [简体中文](SCORE_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 分数系统

基准日期：2026-07-27

## 当前职责

在游玩自制谱面期间修正基于音符数的分数与曲目结束判定，并允许通过配置文件修改分数上限（满分基准值）。

## 当前代码路径

- `Hooks/SXGT/SXGTDataHook.Pending.cs`
- `Processors/CustomChartInjector.cs`（`AccumulateNoteCounts` / `ApplyNoteCountsToSxgtData`）
- `Hooks/GameplayHooks.cs` 中的 `JudgeScoreMaxHook`（分数上限 Transpiler）
- `Helpers/ModHelpers.cs` 中的 `SaveCustomKeyConfig.MaxScore`

## 应用时机

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> CustomChartInjector.InjectBmsNotesToLaneData
       -> （按轨道注入音符期间通过 AccumulateNoteCounts 累加）
       -> ApplyNoteCountsToSxgtData（最后执行 1 次，覆盖 totalNotes / totalNoteWithTicks）
```

## 当前修正目标

- `SXGTData.totalNotes` / `SXGTData.totalNoteWithTicks`（2026-07-18 新增）
- 播放原版 `Clear_FullCombo`/`Clear_Normal` 音效（模组不替换）

## 已知根本原因与修复（2026-07-18）

自制曲目通过直接克隆供体（复制原版）`TrackData` 创建，而 `SXGTReader.ReadBMSFile()` 解析供体谱面所填充的 `totalNotes`/`totalNoteWithTicks`（基于音符数的分数与曲目结束判定值），在 `CustomChartInjector` 仅将 `laneData`（音符列表）替换为自制谱面时并不会同步更新。

- `RG_PS_Judgement.JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)`
- `RG_PS_Judgement` 的曲目结束判定：`elapsedNote >= bms.totalNoteWithTicks`

由于这两个值按供体曲目的音符数而非当前播放的自制谱面计算，当自制谱面的音符数多于或少于供体时，就会出现分数与实际准度无关地乱跳，或被判定为曲目提前结束从而在不当时机播放 `Clear_FullCombo`/`Clear_Normal` 的症状。

此前对 `SXGTData.maxScore` **字段**的修正无效，因为反编译原版的实际判定公式并不引用该字段。相关修正文件及其调用方现已移除。若要真正修改分数上限，必须使用下方“分数上限设置”一节的 Transpiler 方案。

**修复**：`CustomChartInjector` 在实际向轨道注入音符的同时直接统计成功注入的音符数（与原版一致排除轨道 9/10，长条音符计入 `tickLength`），并在注入完成后立即以此值覆盖 `SXGTData.totalNotes`/`totalNoteWithTicks`。

**后续确认（2026-07-18）**：上述修复后，实机已确认 `Clear_FullCombo`/`Clear_Normal` 会在实际曲目结束时正常播放。因此删除了用 `KeyBlue_Tam` 替换的权宜之计以及 `SoundObject.Play`/`PlayAndDestroy` Hook 代码。原版通关音效现按原样播放，不做替换。

## 分数上限设置（2026-07-27 新增）

可通过 `SaveCustomKey/config.txt` 的 `MaxScore` 值更改满分基准值。

- 实现：`Hooks/GameplayHooks.cs` 中的 `JudgeScoreMaxHook`（Harmony **Transpiler**）
- 目标：`RhythmGame.Play.RG_PS_Judgement.Update()`、`RG_PS_Judgement.CalculateJudgeScore(float)`

满分常量 `1000000f` 并非存放在 `SXGTData.maxScore` 字段中，而是直接作为字面量硬编码在上述两个方法内部。因此通过反射修改字段的方案（旧版 `maxScore` 修正）无效，只有修改 IL 的 Transpiler 才能生效。

```text
Update()               : JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)
CalculateJudgeScore()  : JudgeScore = Mathf.Min(JudgeScore, 1000000f)
```

Transpiler 会查找 `Ldc_R4 1000000f` 指令，不把常量烘焙成新值，而是替换为对 `JudgeScoreMaxHook.GetMaxScore()` 的**调用**（`Call`）。这与原堆栈效果完全一致、十分安全，且无论配置加载和 Harmony 补丁应用顺序如何，始终读取最新配置值。由于只替换 `CodeInstruction` 的 `opcode`/`operand`，标签与异常块也会完整保留。

运行条件与安全保护：

- 若 `MaxScore` 为默认值 `1000000`，`Prepare()` 返回 `false`，**根本不挂载补丁**。未改动配置的用户将保持游戏原版 IL 不变。
- 在 `Prepare()` 中调用 `SaveCustomKeyConfig.EnsureInitialized()`，因此即使 MelonLoader 早于 `OnInitializeMelon()` 应用补丁，也能正常读取配置值。
- 若在目标方法中未找到满分常量（如游戏更新后），仅输出警告日志并按原样返回原始 IL。

注意：该值仅修改**游玩过程中的判定分数计算**。结算界面与选曲界面中的满分判定显示（`Util.cs`、`ManagerResult.cs`、`ManagerMusicSelect.cs` 中的 `score >= 1000000` 比较）属于另一处硬编码常量，保持不变。若将上限设得高于 `1000000`，这些界面上的满分显示可能会不一致，因此建议在保持 `BlockSave=1` 的前提下使用。

## 已移除的修正

`ManagerPlay.targetBestScore` 修正已移除。

该字段在当前游戏构建中已确认为 `Int32`，旧代码向其写入 `-1f` 时曾产生以下警告：

```text
Object of type 'System.Single' cannot be converted to type 'System.Int32'.
```

当前代码不再修改该字段。

## 已移除的相关代码

- `NumberInterpolatorHook`
- `SXGTReaderHook` 的诊断性 Hook
- `Hooks/Audio/AudioSourceHook.cs`（2026-07-18，用于全量扫描 `KeyBlue_Tam`，根因修复后已无必要）

## 注意

解除分数上限仅用于离线自制游玩，请注意避免与在线排行榜或官方记录混淆。
