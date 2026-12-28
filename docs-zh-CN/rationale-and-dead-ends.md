[한국어](../docs/rationale-and-dead-ends.md) · [English](../docs-en/rationale-and-dead-ends.md) · [日本語](../docs-ja/rationale-and-dead-ends.md) · [简体中文](rationale-and-dead-ends.md)

> 本文档为韩语原版的翻译。

# sxtg2 设计意图（Rationale）与失败记录（Dead Ends）

> 更新日期 2026-12-17。整理了代码注释中留下的设计意图、注意事项、失败尝试及崩溃记录，并附带当前位置（`文件:行号`）。
> 行号以本次更新时为准。大幅修改代码后请使用 `grep` 重新定位。
> （旧版中引用 `.cursor\skills\...` 以及拆分前 `GameplayHooks.cs`、`ModHelpers.cs` 的行号已不存在，故已清理。）

## 1. 设计意图与绕过原因（Rationale）

### 补丁注册与配置重载
- `sxtg2-mod\Main\Main.cs:15` — `[assembly: HarmonyDontPatchAll]` + `SafePatcher`：按类逐一打补丁，避免单个类失败阻断其余补丁。删除该行会导致所有 Hook 被挂接两次。
- `sxtg2-mod\Main\SafePatcher.cs:49` — Harmony 会将真正原因包装在 `InnerException` 内层抛出，因此需解包后写入日志。
- `sxtg2-mod\Main\Main.cs:65` — 启动时若 `Application.unityVersion` 不是 `2020.3.9f1` 则仅输出警告（版本保护，不阻断）。IL2CPP 正式版由后续仓库支持。
- `sxtg2-mod\Main\Main.cs:127` — 每次进入游玩场景都会重新读取配置。重试（Retry）会重新加载同名 Play 场景，若用上升沿比较场景名则会漏检。
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:267` — 满分常量 `1000000f` 是 IL 字面量而非字段，因此只能通过 Transpiler 修改。为使配置重载生效，即使是默认值也始终打补丁（`:282`）。

### 自定义音符皮肤（`CustomNoteSkinFeature.cs`）
- `:20` — 游戏内并没有名为“自定义”的真实皮肤资源，因此 `userData.noteSkin` 绝不保留自定义 ID，而是写入底板皮肤（`Default`）ID。是否启用自定义皮肤由 `config.txt` 的 `CustomNotes` 记录。
- `:133` — 在 Finalizer 中处理，确保即使原方法抛异常也不会残留自定义 ID。
- `:264` — 最后一道安全防线：在 `SaveUserData` 前夕将自定义 ID 还原为底板皮肤。

### 谱面与音频
- `sxtg2-mod\Processors\CustomChartInjector.cs:107` — 未配对的长条音符（`Length <= 0f`）降级为普通音符。未完成的 `HoldNote` 会在 `RG_PS_Judgement.CheckHoldTick` 中反复引发 `NullReferenceException`。
- `sxtg2-mod\Loaders\BmsParser.cs` (`FindBaseBpm`) — 最小 BPM 钳位为 `1`。接近 0 的 BPM 会导致 `FinishHoldNote` 中的 tick 数量暴增从而引发 OOM。
- `sxtg2-mod\Hooks\AudioHooks.cs:340` — 创建 BGM 请求失败时立即清除 `_isLoading`。若残留该标志，`CheckBGMStart` 会永久阻塞 BGM 开始。

## 2. 尝试但失败的方案（Dead Ends）

再次尝试相同方案前，务必先阅读对应位置代码。

### 轨道遮罩（上隐 / 下隐 / 渐入渐出）
- `sxtg2-mod\Hooks\LaneCoverHook.cs:31~33` — 若按预制体锚点基准计算判定线，测得位置会比实际位置偏低（画布 y `-435` vs 实际约 `-180`），导致音符完全不可见（2026-10-11 实机测试）。改为按“音符图像位置 − 剩余下落距离”测量，每帧重新计算边界，计算失败时不遮挡。
- `sxtg2-mod\Hooks\LaneCoverHook.cs:392~393` — 音符根矩形是一个很小的点，直接挂载 `RectMask2D` 会导致 Unity 将子对象全部裁剪（“致盲”问题）。拉高根矩形并同步移动轴心以解决。
- 通过透明度整颗隐藏音符的方案无法在长条躯干跨过遮罩边界时仅遮住一半，因而废弃（`LaneCoverHook.cs:27~28`）。

### 配置文件
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:139` — 在场景切换回调中被调用，若异常漏出会导致后续订阅者中断。
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:220~229` — 若在读取失败时先重置为默认值，在编辑器保存锁定文件期间会直接清空整份配置。仅在读取成功后再重置。
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:267` — 每曲重载期间重写整个文件可能覆盖写入到一半的文件，因此仅在启动时整理文件。

### BMS 解析
- `sxtg2-mod\Loaders\BmsParser.Notes.cs` (`ParseNoteData`) — 若不限制数据行格式为 `#mmmcc:`，类似 `#TITLE Vol.11: 0101` 的头部行末尾两字符会被误读为通道并生成幽灵音符（v1.6.0 修复）。
- 将 3 字符 STOP/BPM 键截断为 2 字符导致停顿与变速丢失 — 改为由 `BmsTimeline.DefinitionTokenWidth` 根据定义选择匹配宽度的 token（v1.6.0 修复）。

### 补丁目标收集
- `sxtg2-mod\Features\JudgmentBarFeature.cs:434` — `AccessTools.TypeByName("FastSlowMeter")` 也会把短名称解析为 `RhythmGame.Play.FastSlowMeter`，导致同一方法被匹配两次。若不去重，单次击打会在判定条上重复记录两次。
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:170` — 继承自 `PlayWidget.OnGetJudge` 的方法会在每个子类上重复匹配，因此去重使同一方法只返回一次。

### 构建、安装与路径限制
- 由于采用旧式 csproj，需使用 VS MSBuild + `/p:Platform=x64` 而非 `dotnet build`。在 Git Bash 中调用 MSBuild 会将 `/p:` 参数转写为路径并报 `MSB1008`，因此需在 PowerShell 中调用。
- 若缺少 `{游戏安装文件夹}\hwa\`，BMS/媒体查找会失败（`Main.OnInitializeMelon` 会在启动时自动创建）。
