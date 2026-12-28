[한국어](../docs/hooks-and-pipeline.md) · [English](../docs-en/hooks-and-pipeline.md) · [日本語](../docs-ja/hooks-and-pipeline.md) · [简体中文](hooks-and-pipeline.md)

> 本文档为韩语原版的翻译。

# sxtg2 核心 Hook 签名与注入管线

> 基准版本：`v1.6.2`（2026-12-17，Sixtar Gate: STARTRAIL 旧版 Mono，Unity `2020.3.9f1`）。

## 1. MelonLoader 特性

- `[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]`
- `[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.6.2", "화영왕")]`
- `[assembly: HarmonyDontPatchAll]`（由 `SafePatcher.PatchAll` 逐个应用 `[HarmonyPatch]` 类，仅跳过失败的类）

## 2. 启动顺序（`Main.OnInitializeMelon`）

1. `LogRuntimeVersion` — 记录游戏/Unity 版本，若 Unity 不是 `2020.3.9f1` 则发出警告（版本保护）
2. `ModLog.RegisterPreferences` → `SaveCustomKeyConfig.Initialize`（加载并整理 `config.txt`，将上隐/下隐、渐入渐出归零）→ 创建 `hwa\` 文件夹 → `NoteSpriteHook.Initialize`（加载 CustomNotes PNG）
3. `SafePatcher.PatchAll`
4. 订阅 `SceneManager.activeSceneChanged` → 每次进入游玩场景时重新加载配置并重置叠加层状态

## 3. Harmony 补丁目标

| 目标类 | 方法与补丁类型 | 补丁类（文件） | 作用 |
| --- | --- | --- | --- |
| `ManagerPlay` | `FetchBMSToModules` (Prefix / Postfix) | `ManagerPlayHook` (`GameplayHooks.cs`) | Prefix：注入自定义谱面与 BGM/BGA / Postfix：刷新判定范围 |
| `ManagerPlay` | `CheckBGMStart` (Prefix) | `ManagerPlayHook` | 若自定义 BGM 仍在加载则暂缓开始 |
| `ManagerPlay` | `CheckGameFinished(float)` (Prefix) | `AutoPlayHook` (`JudgeAndScoreHooks.cs`) | 追踪 `CurrentTimeSeconds` |
| `TrackData` | `GetJacketSprite()`、`GetThumbSprite`、`GetAudioClip()`、`GetLoadingAnimation`、`GetSixtarPatternDirectory`（2 个重载）(Prefix) | `TrackDataMediaHook` (`GameplayHooks.cs`) | 委托供体曲目处理自定义曲绘与资源 |
| `NoteGenerator` | `Generate` (Postfix) | `NoteSpriteHook`、`LaneCoverHook` | 自定义音符皮肤 / 轨道遮罩 |
| `NoteGenerator` | `Start` (Postfix) | `NoteSpeedChaosHook` (`NoteVisualHooks.cs`) | 延长 `notePreGenerateTime`（经类型校验后） |
| `RG_NoteObject` | `CalculatePosition` (Postfix) | `NoteSwayHook`、`NoteSpeedChaosHook`、`LaneCoverHook` | 更新音符抖动、速度混乱与遮罩边界 |
| `RG_NoteObject` | `SetTiming` (Postfix) | `CustomNoteSkin` | 背包预览音符皮肤 |
| `RG_PS_Judgement` | `Update` (Postfix) | `AutoPlayHook` | 自动游玩 |
| `RG_PS_Judgement` | `Update`、`CalculateJudgeScore(float)` (Transpiler) | `JudgeScoreMaxHook` | 满分常量 → `MaxScore` |
| `RG_PS_Judgement`、`JudgeCounter`、`JudgeTextViewer`、`RedStarCounter` | `JudgeAction`、`JudgeDivergence`、`TryJudgeShortNote`、`AddJudge`、`OnGetJudge`（首个参数 `EJudges`，Prefix） | `AllPerfectJudgeHook` | 将分数、判定文字与计数器强制为 BLUESTAR（已去重目标）。自 v1.6.5 起排除 `FastSlowMeter`，Fast/Slow（ms）组件接收真实判定 |
| `RG_PS_Judgement` | `TryJudgeShortNote(float, Note)`（Prefix `__state` + Postfix） | `JudgmentBar_TryJudgeShortNote_Patch` (`JudgmentBarFeature.cs`) | 不论组件是否装备或 `AllPerfect`，都按真实偏差与判定记录判定条。Prefix 传递原方法减去 `adjustSync` 之前的 `judgeTime`（v1.6.6） |
| `ManagerMusicSelect` | `Awake` (Postfix) | `ManagerMusicSelectHook`、`CustomMarathonMusicSelectHook` | 注入自定义曲目与重置 `CustomPlayState` / 中止马拉松 |
| `ManagerMusicSelect` | `PlayPreview` (Prefix) | `ManagerMusicSelectHook` | 自定义曲目试听 |
| `ManagerMusicSelect` | `MoveToPlayLoadingScene` (Prefix) | `CustomMarathonMusicSelectHook` | 准备马拉松 |
| `ManagerResult` | `Start` (Postfix)、`BackToMusicSelect` (Prefix)、`GetKeyMap` (Postfix) | `CustomMarathonResultHook` | 马拉松结果登记 / 下一曲 / Esc 中止 |
| `ManagerResult` | `PostRequestPlayResult`、`ComparePlayResultHighScore` (Prefix) | `ResultSaveBlockHook` | 拦截自定义曲目及作弊时的排行榜与记录保存 |
| `Setter_NoteSkin`、`InventoryPopup.RefreshNoteGenerate(string)`、`InventoryItemInfo.GetThumbnailSprite`、`CSVParser.GetLocalizedString`、`ConfirmWindow.RefreshItemInfo`、`UserAccountModule.SaveUserData`、`Util.GetNoteSkinDir` | 各自的 Prefix/Postfix/Finalizer | `CustomNoteSkin` | 背包自定义音符皮肤 UI、选择与保存安全保护 |

## 4. 自定义曲目注入管线

1. 选曲 `Awake` → `TrackDataAnalyzer.InjectCustomTracks`：遍历 `hwa\` 及其子专辑文件夹（按文件夹隔离异常），读取首个 `*.bms/*.bme/*.bml` 与曲目信息 txt，将 `CustomTrackData`（ID `CUSTOM_<FNV-1a 64>`）加入列表
2. 曲目开始 → `ManagerPlay.FetchBMSToModules` Prefix：`BmsParser.ParseBmsFileWithStatistics`（最后修改时间缓存）→ 通过 `CustomChartInjector.InjectBmsNotesToLaneData` 替换 `laneData` → 替换 BGM（`UnityWebRequest` 协程）与 BGA（`VideoPlayer.url`）
3. `CheckBGMStart` Prefix 在 BGM 加载完成前暂缓开始，`OnUpdate` 中的 `BGABGMSyncHook` 将 BGA 同步至 BGM 时间（确认 `isPrepared`；循环视频取 BGM 时间对长度的余数；比 BGM 短的非循环视频结束后保持不动 — `Helpers\BgaSyncMath.cs`）
4. 结算界面：`ResultSaveBlockHook` 拦截服务器提交与最高分保存；若为马拉松模式则进入下一曲

## 5. 模组源码文件（`sxtg2-mod/`，共 26 个 C# 文件）

- **入口与补丁管理：** `Main\Main.cs`、`Main\SafePatcher.cs`
- **Hook：** `Hooks\GameplayHooks.cs`、`Hooks\AudioHooks.cs`、`Hooks\JudgeAndScoreHooks.cs`、`Hooks\NoteVisualHooks.cs`、`Hooks\LaneCoverHook.cs`、`Hooks\LaneCoverHook.Debug.cs`
- **功能模块：** `Features\MusicSelectFeature.cs`、`Features\JudgmentBarFeature.cs`、`Features\CustomMarathonFeature.cs`、`Features\CustomNoteSkinFeature.cs`、`Features\KeyViewerFeature.cs`
- **辅助工具：** `Helpers\ModHelpers.cs`、`Helpers\BgaSyncMath.cs`、`Helpers\ConfigValueParser.cs`、`Helpers\LaneCoverBand.cs`、`Helpers\SaveCustomKeyConfig.cs`、`Helpers\SaveCustomKeyConfig.IO.cs`、`Helpers\SaveCustomKeyConfig.Parsing.cs`
- **加载器：** `Loaders\BmsParser.cs`(`.Notes`·`.Timeline`)、`Loaders\BmsControlFlow.cs`、`Loaders\TrackInfoParser.cs`、`Loaders\CustomNoteLoaders.cs`
- **处理器、模型与元数据：** `Processors\CustomChartInjector.cs`、`Models\CustomTrackData.cs`、`Properties\AssemblyInfo.cs`
- 逻辑测试（`sxtg2.LogicTests`）直接链接 `BmsParser.cs`、`LaneCoverBand.cs`、`ConfigValueParser.cs` 与 `BgaSyncMath.cs` 进行校验。
