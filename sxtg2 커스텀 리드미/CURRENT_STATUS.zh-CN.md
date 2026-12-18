[한국어](CURRENT_STATUS.md) · [English](CURRENT_STATUS.en.md) · [日本語](CURRENT_STATUS.ja.md) · [简体中文](CURRENT_STATUS.zh-CN.md)

> 本文档为韩语原版的翻译。

# 当前状态

基准日期：2026-12-17（v1.6.2）

> **仓库区分说明：** 本仓库（`magjangin/sxtg2`）专用于**旧版 Mono 构建（Unity `2020.3.9f1`）**。  
> 2026-11-06 游戏转为 IL2CPP 之后对应的现行仓库为 **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**。

## 2026-12-17：v1.6.2 全程 5 轮审计与稳定化

- 第 1 轮：防止 BGM 加载协程 `_isLoading` 卡死、试听失败时恢复菜单 BGM、按专辑文件夹隔离异常、判定条与全完美补丁目标去重、启动时增加 Unity 版本保护。
- 第 2 轮：添加 `.gitattributes`（批处理文件 CRLF 检出）、`build.bat`/`build-release.bat` 基于脚本位置的路径、按判定等级名称解析（`BLUESTAR` 等）、马拉松自动前进异常保护、BMS 缓存键加入文件大小。
- 第 3 轮：隔离 BMS 文件 I/O 异常并设置缓存上限（64 项）、`AtomicFile` 失败时清理 `.tmp`、重初始化销毁精灵并禁用曲绘 mipmap、`CustomChartInjector` 空值保护、新增 3 项逻辑测试（共 26 项）。
- 第 4 轮：防止自定义 BGM `AudioClip` 原生泄漏、隔离 `UpdatePlaySceneState` 异常并在退出场景时清理媒体标志、为 `GameplayHooks`/`LaneCoverHook`/`NoteVisualHooks` 添加空值/除零/`OnGUI` 保护。
- 第 5 轮：防止选曲试听 `AudioClip` 原生泄漏并启用流式加载、BMS 查找确定性排序、马拉松/自定义皮肤/判定条防御保护、同步 `v1.6.2` 版本与文档。
- 以上均验证至 Release x64 构建 0 警告且 26 项逻辑测试全部通过。**尚未进行游戏实机运行验证。**

## 2026-12-17：v1.6.1 配置、音频与马拉松安全性

- 拦截 `NaN`/`Infinity` 配置值、将逗号分隔 RGBA 颜色解析改为 `TryParse`、增加试听空值保护、清理马拉松结果引用、为 BMS/曲目信息显式指定 UTF-8。23 项逻辑测试通过。

## 2026-12-17：v1.6.0 支持 STOP 与 3 位数 BPM 并修复 2 项解析缺陷

- 修复 3 字符 STOP/BPM 键的数据拆分错误以及头部行被误读为音符的问题（`BmsParser`）。
- 23 项逻辑测试通过，已确认 Release x64 构建。尚未进行游戏实机运行验证。

## 当前结论

已面向旧版 Mono 发布至 v1.6.2（全程 5 轮审计、稳定化、防资源泄漏、26 项逻辑测试）。以下 v1.5.0 记录为当时结论：已完成旧版 Mono 版 v1.5.0 的审计、稳定化与发布整理。合并 PR #8（补丁隔离、自制曲目记录保护、BMS 变速支持、瓶颈清理）后，已确认代码与性能优化、旧版诊断 Hook 移除、21 项回归测试通过及 Release x64 构建成功。

## 已验证状态（v1.5.0）

- `dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release` 21 项全部通过（0 失败）
- `MSBuild` `Release|x64` 构建成功（`sxtg2-mod\bin\Release\sxtg2.dll`，0 错误）
- 已清理不必要的跟踪产物（`list_managed_games.txt`、`clean.bat`、`release/`、`tools/merge_partial_classes.py`）

## 2026-11-30 新增：v1.5.0 补丁隔离、BMS 变速/变拍、稳定化与发布整理

- **合并并完善 PR #8**：
  - 通过 `SafePatcher` 按补丁类隔离应用（`[assembly: HarmonyDontPatchAll]`）。
  - 通过 `CustomPlayState` + `ManagerResult.trackData` 检查双重拦截自制曲目排行榜与记录保存。
  - `BmsParser.BmsTimeline`：支持 `#mmm02` 变拍、`#mmm03`/`#mmm08` BPM 变速、两遍扫描以支持写在 `#mmm08` 之后的 `#BPMxx` 定义、`data.Trim()`、同拍稳定决胜规则、最低 BPM `>= 1f` 钳位、累计时间表 + 二分查找 `O(log B)`。移除未使用的 `ParseBmsFile(string)`。
- **游玩/叠加层/资源修复**：
  - `CustomChartInjector`：将未完成的长条音符（`Length <= 0f`）降级为 `ShortNote`（跳过未完成的 `Open` 音符），防止 `CheckHoldTick` 出现 `NullReferenceException`。
  - `Main`：从 `IsPlayScene` 中排除 `PlayLoading`，`ManagerPlay.Instance.isOnPause` 期间隐藏判定条/按键显示，场景切换时调用 `JudgmentBar.Reset()`。
  - `JudgmentBarFeature`：为 `TargetMethods` 添加 `BindingFlags.DeclaredOnly`（消除重复注册），清理纹理缓存时调用 `Destroy`，将 `RefreshJudgeRange()` 移至曲目开始（`FetchBMSToModules`）和场景加载时。
  - `GameplayHooks`：`NoteSwayHook` 衰减结束时恢复 `BaseX`，将 `LaneCoverHook` 的 `ClipResult`/`LaneDistances` 改为 `readonly struct` 并缓存 `LaneCover`，统一 `AutoPlayHook` 的 `judgeInputEnabled`/`initialized` 并缓存字段，`SafeReflect` 延迟绑定以防止 `.cctor` 触发 `TypeInitializationException`。
  - `CustomMarathonFeature`：不再向 `lastSelectedSongIndex` 写入 `CUSTOM_<hash>`，移除 `UpcomingAfter` 中的 LINQ 分配，为场景切换 lambda 添加异常与空值保护。
  - `AudioHooks` / `MusicSelectFeature` / `CustomNoteLoaders`：使用 `new Uri(Path.GetFullPath(...)).AbsoluteUri`，`LoadImage` 失败时对 `Texture2D` 调用 `Destroy`，移除 2026-08-03 添加的 4 个希伊（Shii）诊断 Hook（`OpenConfirmWindowPostfix`、`InstantiateOperatorCharacterPostfix`、`OperatorCharacterHook`、`ManagerResultHook`）。
  - `ModHelpers`：将 `_logLevelEntry` 改为 `MelonPreferences_Entry<int>`，分离验证 `JudgmentBarShape` 范围（`0..2`），为 `SetCustomNotesFromInventory` 添加原子保存（`AtomicFile`），为 `RewriteConfigValues` 添加存在性保护，移除未使用的 `ModLog` 死代码。
  - 构建：`sxtg2.csproj` 支持 `$(GamePath)`，修复 `build.bat` / `build-release.bat` 中的 `/p:Platform=x64`。

## 2026-10-12 新增：背包自定义音符皮肤、渐入渐出、配置文件分区化（v1.4.0）

- **背包“自定义音符”条目**（`Features/CustomNoteSkinFeature.cs`）：只要 `CustomNotes` 中存在音符 PNG，游戏背包 → 音符设置 → 音符皮肤列表末尾就会出现该条目；选中时会向 `config.txt` 写入 `CustomNotes=1`，切到其他皮肤则写入 `CustomNotes=0`。由于游戏按皮肤 ID 查找音符预制体与击打特效，`userData.noteSkin` 中不会残留自定义 ID，而是写入底板皮肤 `Default`（卸载模组也不会损坏存档）。支持多语言名称（KR/JP/EN）、缩略图（`Thumbnail.png`）、预览音符及选曲确认弹窗显示。详情见 `02-systems/NOTE_SYSTEM.zh-CN.md`“背包音符皮肤条目”。
- **渐入 / 渐出**（应用户要求与上隐/下隐分离为独立项）：`FadeIn`（开启）、`FadeInStart`（开始出现位置 %，默认 100）、`FadeInLength`（透明 → 不透明跨度 %，默认 20）、`FadeOut`、`FadeOutStart`（开始消失位置，默认 20）、`FadeOutLength`（默认 20）。位置以判定线 0% ~ 屏幕边缘 100% 为准。与上隐/下隐合并的规则位于 `Helpers/LaneCoverBand.cs`（同侧取遮挡更多的边界）。使用同一 `RectMask2D` 的 `softness`，设为渐入渐出长度的 2 倍（着色器在边界内侧 `softness/2` 处达到透明度 1）。由于上下共用一个 `softness`，每颗音符采用距其音符头部更近一侧边界的宽度——同时跨越两侧边界的超长长条躯干在远端边界的模糊宽度可能有所不同。`FadeIn`/`FadeOut` 与 `Sudden`/`Hidden` 一样每次启动游戏时归零，位置和长度保留。可见区间不足 10% 时自动关闭渐入渐出。（同日早先实现的仅含长度的 `SuddenFade`/`HiddenFade` 方案已在发布前被此方案取代。）
- **配置文件分区化**（应用户“细分配置文件”要求）：将 `config.txt` 划分为 `# ===== [游玩] =====` 等 10 个分区（游玩、判定条、按键显示、音符抖动、音符速度混乱、自定义音符皮肤、上隐/下隐、渐入/渐出、自制曲目马拉松、诊断）。旧版单行格式文件会在启动时保留原值并重写为分区格式，原文件保留为 `config.txt.bak`。缺少配置项时也会按同样方式补全默认值（仅在启动时执行——每曲重载期间跳过，以免覆盖编辑器正在保存的文件）。未知配置名会输出警告。
- 重构：将原先按配置项分散维护的四处位置（读取 if-else 链、默认文件模板、补全缺失项、重载对比快照）合并为一张 `SaveCustomKeyConfig.Sections` 表（键名、别名、注释、读取器、写入器）。新增配置只需在表中加一行。单行值改写使用 `RewriteConfigValues`（启动时关闭上隐/下隐/渐入渐出与背包保存 `CustomNotes` 共用）。拆分 `NoteSpriteHook.ApplyCustomSkin` 供游玩音符与预览音符共用。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 12 项通过（为 `LaneCoverBand` 新增 5 项）。通过 `ilspycmd` 从已安装游戏的 `Assembly-CSharp.dll` 核实了补丁目标签名（字段名与参数名）。使用构建出的 DLL 的 `BuildConfigText` 跑通用户当前配置并核对了输出内容（数值保留，`JudgmentBarCapsule` → `JudgmentBarShape`）。
- **实机确认（08:53 运行日志）**：`config.txt` 已转换为分区格式并生成 `config.txt.bak`，数值完整保留（与 `.bak` 相比差异仅在于 `JudgmentBarCapsule` → `JudgmentBarShape`/`JudgmentBarRangeShape` 以及新增渐入渐出项），0 警告 0 错误。已确认背包新增“自定义音符”条目且移动光标时输出 `CustomNotes=0/1` 保存日志。**未确认**：预览音符外观、确认窗显示、渐入/渐出视觉效果。
- 应用户要求将用户 `config.txt` 的 `CustomMarathon` 恢复为 0（上隐/下隐/渐入渐出/马拉松全部关闭；代码默认值亦全部关闭）。
- 备注（既有行为）：启动日志会打印两次“配置加载完成”。原因是 `JudgeScoreMaxHook` 在打补丁期间通过 `EnsureInitialized()` 率先读取了一次，之后 `Main.OnInitializeMelon` 又通过 `Initialize()` 读取了一次。结果完全一致，故维持原样。

## 2026-10-11 修复：自制曲目马拉松顺序改为随机（v1.3.1）

- 用户意图：马拉松应是“非固定顺序、随机且不重复”地轮转。v1.3.0 为按曲目列表顺序（从所选曲目开始循环）→ 改为将所选曲目固定为第 1 首，其余曲目每次开始马拉松时使用 Fisher–Yates（`System.Random`）洗牌。不重复仍通过按 ID 去重 + 逐首游玩保证。启动日志输出随机顺序。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 7 项通过。实机中顺序是否正确打乱**未确认**。

## 2026-10-11 新增：上隐/下隐、自制曲目马拉松（v1.3.0）

- **上隐 / 下隐**（`Sudden`/`Hidden`，%，默认 0）：为每个音符根节点挂载 `RectMask2D`，裁掉轨道上方（上隐）或判定线侧（下隐）。采用裁剪而非透明度，因此长条躯干在边界处也能被遮住一半。边界通过 `LaneCoverSoftness`（默认 24px）柔化。轨道长度以判定线到屏幕边缘为基准。详情见 `02-systems/NOTE_SYSTEM.zh-CN.md`“上隐 / 下隐”一节。
- **自制曲目马拉松**（`CustomMarathon`，默认 0）：开始任意自制曲目后，在结算界面按 Enter 不会回到曲目列表，而是直接开始下一首自制曲目（`ManagerResult.BackToMusicSelect` Prefix → 按原版 `MoveToPlayLoadingScene` 相同顺序直接打开 `PlayLoading` 场景）。所有自制曲目各打一遍后返回列表。结算界面按 Esc（原版未使用按键）中止，在暂停菜单退出到列表也会中止。可通过 `CustomMarathonAutoNext` 设置自动前进秒数。原版流程发送的服务器游玩次数请求（`IncreaseTrackPlayCount`）在马拉松中不发送。新文件：`Features/CustomMarathonFeature.cs`。
- 已在用户游戏文件夹 `config.txt` 中添加两项配置（`CustomMarathon=1`、`Sudden=0`、`Hidden=0`）。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 7 项通过，已部署至游戏 `Mods/`（Debug 构建）。实机验证**未完成** — 待确认：(1) `Sudden=30` 时音符是否在轨道上方 30% 处出现、长条躯干是否在边界处被裁剪、首颗音符时是否输出 `[LaneCover]` 日志；(2) 自制曲目结算界面 Enter → 加载下一首自制曲目、最后一首完赛后返回列表、Esc 中止。
- **第 1 次实机反馈处理**：反馈“未按下一首曲名跳转，像随机” → 日志显示顺序正常（`il vento d'oro` → `Lovely`，下一首 `MARENOIA`，各曲均正常加载 `music.ogg`/`video.mp4`）。判断为画面未显示顺序导致误解，于是新增：(1) 结算界面显示下一首及之后最多 2 首曲目；(2) 加载界面上方显示马拉松进度与曲名横幅；(3) 开始时将完整顺序写入日志。“上隐/下隐无效”是因为配置为 `Sudden=0`/`Hidden=0`（关闭）— 改为 30/20 供测试。
- **第 2 次反馈**：开启 30/20 后音符彻底不可见（“致盲”）。日志显示着色器（UI/Default）支持裁剪，但计算遮罩带时测得的判定线远低于实际位置（轨道展开动画期间生成）→ 改为每帧重算 padding 而非仅生成时算一次，判定线改以 `shortNote` 父空间为基准，计算失败时不遮挡，并增加判定线移动日志。实机复测**未完成**。
- **第 3 次反馈**：依然致盲。日志显示判定线并未移动（排除动画假说）。反编译 `UnityEngine.UI` 找到真正原因：`RectMask2D.PerformClipping` 若裁剪带与遮罩自身矩形不相交会直接剔除全部子对象 → 音符根矩形（轨道底部的一个点）与裁剪带不相交导致全部消失。修复：纵向拉长根矩形并校正轴心（子对象位置不变），判定线按图像中心 − 剩余下落距离测量，使用遮罩实际所属画布（反射获取）与 `mask.canvasRect`，新增 `LaneCoverDebug` 叠加层与层级诊断日志。→ **实机确认通过**（用户反馈“终于正常了”，调试线与实际判定线重合）。
- **第 4 次校正**：诊断日志显示轨道 Gear 位于透视相机画布 `z = 1256` 深度处，画布坐标测得的“100%”落在屏幕 y 约 206px 而非屏幕边缘（`Sudden=30%` 实际遮住了屏幕轨道约 57%）。改为以相机投影后的实际屏幕像素为准计算比例。层级诊断日志仅在 `LaneCoverDebug=1` 时输出。→ 实机日志确认：判定线 y 484，上隐边界 y 145，下隐边界 y 387（与预测吻合），0 条失败警告。
- **启动时重置上隐/下隐**（应用户要求）：模组加载时将 `Sudden`/`Hidden` 归零并把 `config.txt` 中对应两行改写为 0（因每次进曲都会重载配置，必须改写文件才能生效）。启动游戏后再调高则在当次会话内生效。已将用户配置整理为 `LaneCoverDebug=0`、`Sudden=0`、`Hidden=0`。
- **马拉松实机确认现状**：已确认 1 → 2 → 3 连续切换（23:26 会话，含列表末尾回绕至开头，各曲谱面/BGM/BGA 正常加载）。Esc 中止、完赛画面、自动前进、暂停中止**未确认**。
- **遗留问题**：用户反馈“谱面有点怪”（具体症状未确认）。15 张谱面均未使用变拍（02）、变速（03/08）、STOP（09），故并非解析器不支持变速所致。

## 2026-10-11 新增：自定义音符皮肤开关（`CustomNotes`）（v1.2.0）

- **新增内容**：通过 `config.txt` 中的 `CustomNotes`（别名 `EnableCustomNotes`，默认 1）选择是否应用音符皮肤。设为 0 时 `NoteSpriteHook.GeneratePostfix` 直接返回，既不替换精灵也不执行渲染器恢复（`SetNativeSize`），与原版完全一致。同其他配置一样在进入游玩场景时重新读取，无需重启游戏即可从下一首起生效。
- 若现有 `config.txt` 中缺少该项，`AppendSectionsMissingFrom` 会自动追加到文件末尾。已在用户游戏文件夹 `config.txt` 中直接添加 `CustomNotes=1`。
- 同步修正文档：`INSTALL_AND_LAYOUT.md` 第 6 节“配置仅在启动游戏时加载 1 次”自 v1.1.0（进入游玩场景时重载）起已过时，已一并修正。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 7 项通过，已部署至游戏 `Mods/`。实机确认**未完成** — 将 `CustomNotes=0` 后进曲应恢复默认音符。

## 2026-10-11 修复：音符皮肤（`CustomNotes`）未对任何音符生效的问题（v1.2.0）

- **症状**：2026-07-18 从 InventoryPopup 移植的音符皮肤功能在游戏中不可见。启动日志显示 `CustomNotes` 的 PNG 已正常加载（`blue`、`red`），但实际音符全部仍为默认精灵。
- **原因**：移植初期（`14fe077`）规则与 InventoryPopup 一致，但 v0.1.3 提交（`12348f5`）将文件合并至 `Loaders/CustomNoteLoaders.cs` 时匹配规则发生变动导致回归：
  - `ExtractNoteType` 从检查音符名称是否包含 `_blue` 改为截取“第一个下划线后到第二个下划线前”。实际音符名称形如 `_Blue(Clone)`，提取出 `Blue(Clone)`，与任何 PNG 文件名都不匹配，导致 `shortNote` 始终为 null。
  - 尾音符/长条躯干也从文档规则（`BlueTail`/`TailBlue`/`Tail`/`TailNote`、`BlueHold`/…）变为查找 `blue_tail`/`tailNote`，找不到时还回退到主音符精灵（原本无回退）。
  - Gate → Blue 回退也丢失了。
- **修复**：将 `CustomNoteSpriteLoader` 的匹配规则恢复为与 InventoryPopup 原版及文档（`INSTALL_AND_LAYOUT.md` 第 5 节）一致。音符类型按是否包含 `_blue`/`_red`/`_gate`（忽略大小写）判断；尾音符/长条按 `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 共用名顺序查找，全部缺失则保留原版。`NoteSpriteHook` 改为直接传入已提取的音符类型。文档中的实现文件路径也已按合并后结构更新。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 7 项通过，已部署至游戏 `Mods/`。实机确认**已完成**（用户已确认）— 当前 `CustomNotes` 只有 `blue.png`/`red.png`，因此 LL/RR（蓝）、Gate（回退为蓝）、LT/RT（红）音符会替换，而 L/R（白）音符及长条尾/躯干保持默认即属正常。

## 2026-08-03 新增：MusicSelect 确认窗 Enter 流程及希伊（Shii）角色调研

- **调研内容**：通过诊断用 Harmony Hook 在实机中追踪选曲界面按下 Enter（`SixtarInput.A`，键盘 `KeyCode.Return`）时实际调用的方法链。
- **已确认的调用链**：
  ```text
  InputListenerForPC.Update()
   -> ManagerMusicSelect.<GetKeyMap>b__77_6() (键位映射委托)
   -> ManagerMusicSelect.OpenConfirmWindow(bool willFetchKey = true)
   -> ConfirmWindow.ActiveCharacterLayer(willFetchKey)
   -> characterLayer.SetActive(willFetchKey)
  ```
  `OpenConfirmWindow` 的单个参数 `willFetchKey` 同时影响是否调用 `FetchKeyMap()`、`Startable` 与 `ActiveCharacterLayer` 三处（在教学流程中若以 `false` 调用，则希伊关闭、仅弹出确认窗 — `ManagerMusicSelect.cs:209`）。
- **希伊（Shii）角色确认**：`confirmWindow.characterLayer`（“Operator Layer”对象）下始终存在名为 `SHII_MODEL_211103` 的 Live2D Cubism 模型子对象（在编辑器中预先放置，并非运行时 `Instantiate`）。`ActiveCharacterLayer` 只是用 `SetActive` 开关该对象，启用后的眨眼/物理晃动等由 Live2D SDK 的 `CubismUpdateController` 在 `LateUpdate()` 中收集 `ICubismUpdatable` 组件（`CubismEyeBlinkController`、`CubismPhysicsController`、`CubismExpressionController` 等）自行驱动 — 与游戏逻辑无关。
- **资源实际位置**：不在 AssetBundle 中，而在 Unity `Resources` 系统中。`Assets/Resources/L2DCharacter/SHII_MODEL_211103/` 文件夹内包含 `.moc3`/`.model3n`/纹理以及 `IDLE`/`CLEAR_1`/`CLEAR_1_JP_0~2`/`CLEAR_2_FC`/`CLEAR_2_PB`/`CLEAR_IDLE`/`FAILED`/`FAILED_IDLE` 动作文件。按构建文件结构已编译进 `resources.assets`，在 `level8`（MusicSelect 场景）与 `level12`（Result 场景）均有实例 — 不仅用于确认窗，也在结算界面由同一模型展示通关/失败反应。
  （注：`ManagerMusicSelect.instantiateOperatorCharacter(opCharID, opCharLayer)` 使用 `Resources.Load<GameObject>("Rhythm Game Part/Operators/" + opCharID)` 路径，这似乎是与希伊实际路径 `L2DCharacter/...` 不同的另一套加载器，本次调研中从未输出过调用日志 — 希伊不走该路径。）
- **曾添加的诊断用 Hook（已在 v1.5.0 移除）**：`Features/MusicSelectFeature.cs` 中的 `ManagerMusicSelectHook.OpenConfirmWindowPostfix`（含 `LogCharacterLayer`/`LogHierarchy`）、`InstantiateOperatorCharacterPostfix`、`OperatorCharacterHook`（`SetUp`/`ShowDialogue`）及 `ManagerResultHook` 已在 v1.5.0 中移除。
- **验证**：`dotnet build` 成功（0 警告），已部署至游戏 `Mods/`，上述内容全部经实机日志确认。

## 计划中：替换自定义希伊（Shii）Live2D 模型

- 计划将确认窗/结算界面出现的希伊（`SHII_MODEL_211103`、`Assets/Resources/L2DCharacter/SHII_MODEL_211103/`）替换为其他 Live2D 模型。
- 由于该模型并非在代码中通过 `Resources.Load` 动态加载，而是在场景阶段预先摆放在 `ConfirmWindow.characterLayer` 字段中，因此替换需要采用以下方式之一：(a) 保持相同文件夹结构与文件名直接替换资源文件本体，或 (b) 通过 Hook 将 `ConfirmWindow.characterLayer` 指向的对象替换为其他预制体。保持 `.moc3`/纹理/动作文件套装结构仅替换内容的 (a) 方案似乎无需改代码，是最简单的路径。
- 尚未正式动工 — 目前仅完成调研。

## 2026-08-03 新增：判定条三角形（Triangle）样式选项及各等级范围框自定义扩展

- **新增内容**：
  - `JudgmentBarShape`（0 = 矩形条，1 = 胶囊条，2 = 三角/菱形条，默认 0）— 与旧版 `JudgmentBarCapsule=1` 保持 100% 向下兼容。
  - 三角（Triangle）样式生成中心（0ms 基准线）最宽、向两端（±MaxMs）误差极限逐渐变尖的菱形/等腰三角形遮罩纹理（`GetTriangleTexture`），支持像素级抗锯齿渲染。
  - `JudgmentBarRangeShape`（-1 = 跟随背景轨样式，0 = 矩形，1 = 胶囊，2 = 三角，默认 -1）— 不仅背景轨，内部判定范围框（BLUESTAR/WHITESTAR/YELLOWSTAR）也可统一或分别应用指定样式。
  - `JudgmentBarSide`（`Left`/`Right`/`Center`，默认 `Center`）— 将判定条贴靠屏幕左/右边缘（留白 60px）或保持原默认位置（竖向=左固定，横向=正中）。
  - **按键显示颜色自定义（`KeyViewerPressedColor`、`KeyViewerNormalColor`、`KeyViewerGatePressedColor`）**：支持配置按键按下背景、未按下背景及中央 GATE 键专用按下颜色。完美支持 `#RRGGBB`、`#RRGGBBAA`、`R,G,B,A` 数值以及**韩文颜色名**（如 `시안`、`마젠타`、`노랑` 等）（`ParseColorSetting`）。
  - **结算场景领航员层日志（`ManagerResultHook`）**：进入结算界面（`RhythmGame.Result.ManagerResult`）时详细诊断记录领航员相关字段、场景内 `Operator Layer` / `characterLayer`、Live2D 模型（`SHII_MODEL_211103`）及 `OperatorCharacter` 层级结构（`LogHierarchy`）。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 6 项通过，`Mods/sxtg2.dll` 部署完成。不会超出屏幕裁剪（`labelOnLeftOfBar` 分支）。
- 胶囊样式通过 `JudgmentBarFeature.cs` 中的 `GetCapsuleTexture(w, h)` 按尺寸生成并缓存透明度遮罩纹理实现（体育场跑道形，半径 = `min(宽,高)/2`，按像素中心到线段距离做 1px 抗锯齿）。中心线与命中刻度线始终保持细直线。
- **Bug 修复**：旧安装环境的 `config.txt` 中缺少 `JudgmentBarCapsule`/`JudgmentBarSide` 键时，模组此前不会自动追加到文件末尾（两者未注册到 `AppendSectionsMissingFrom` — 当时只有 `MaxScore`/`NoteSway`/`NoteSpeedChaos` 在列）。已将两键加入列表，下次启动起会自动追加到现有 `config.txt` 末尾。
- **验证**：`dotnet build` 成功（0 警告），`sxtg2.LogicTests` 6 项通过，已部署至 `Mods/sxtg2.dll`。实机确认**未完成** — 需游玩验证胶囊样式/左右摆放是否符合预期，以及是否真正自动追加到现有 `config.txt`。
- 详情见 `02-systems/PLAY_OVERLAY.zh-CN.md`、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`

## 计划中：分等级累计判定计数器（BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR）

- 计划新增类似判定条（`JudgmentBar`）的小组件，在游玩期间实时显示 4 个判定等级的累计数量（计划做成可通过类似 `EnableJudgmentBar` 的开关控制启闭）。
- 原版游戏的 `RG_PS_Judgement.JudgeCount`（`JudgeCounter`，`int[4]` 数组）中已经累计了全部数据，而原版仅有实时显示 REDSTAR（Miss）的 `RedStarCounter` 组件 — 新组件将把这一概念扩展到全部 4 个等级。
- 详情（代码位置、实现方向）：参见 `02-systems/PLAY_OVERLAY.zh-CN.md`“未来计划：分等级累计判定计数器”一节。

## 2026-07-27 新增：音符速度混乱（`NoteSpeedChaos`）

- **新增内容**：为每颗音符赋予不同下落速度倍率的挑战功能（`NoteSpeedChaosHook`）。可通过 `NoteSpeedChaosPerLane` 选择“按音符”（完全混乱）或“按轨道”（同轨道内保持顺序）。默认关闭。
- 音符彼此超车属于**预期行为**。这与正常的 SV（基于累计距离函数）不同；由于自制曲目不使用 BPM 变化，目前未实现 SV。
- 长条会对头部与长度施加相同倍率，并将尾部重新设为 `头部 + 长度`，使躯干按倍率拉伸。由于移动了遮罩，也重新施加了 `holdTexture` 补偿。
- 因 `NoteGenerator` 无论速度如何均固定提前 3 秒生成音符，倍率小于 1 的音符若不处理会凭空在屏幕内部冒出。在 `NoteGenerator.Start` Postfix 中将 `notePreGenerateTime` 延长为 `3 / 最低倍率` 以解决（虽为 `private readonly`，但属于实例字段故可通过反射写入）。
- **验证**：`dotnet build` 成功（0 警告），6 项逻辑测试通过，已部署至游戏 `Mods/`。实机确认**未完成** — 需试玩确认默认倍率范围（0.6~1.8）是否合适。
- 详情见 `02-systems/NOTE_SYSTEM.zh-CN.md`（“音符速度混乱”一节）、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 6 节）

## 2026-07-27 新增：音符抖动效果（`NoteSway`）

- **新增内容**：音符如雪花般左右摇曳下落的纯视觉效果。由 `Hooks/GameplayHooks.cs` 中的 `NoteSwayHook` 在 `RG_NoteObject.CalculatePosition` Postfix 中推动**根 RectTransform** 的 `x`。通过 config 中的 `NoteSway` 开启，默认关闭。
- 为何推动根节点而非子节点（`shortNote`/`holdMask`/`tailNote`）：长条躯干是单个 RectTransform，无法弯成 S 形；若只移动 `holdMask`，其内的 `holdTexture` 会相对偏移导致花纹反向滑动。推动根节点可让头、躯干、尾作为整体移动（用户已确认新版游戏本身的特效也是僵直长条整体移动）。
- 抖动基于曲目行进时间的正弦波，相位以 `Timing` 为种子分散，使每颗音符各自晃动（具有确定性 — 重试轨迹完全相同）。开启衰减后，靠近判定线时振幅收敛为 0。
- 判定只对比 `Note.timing` 与时间，因此该特效对准确度毫无影响。
- **验证**：`dotnet build` 成功（0 警告），6 项逻辑测试通过，已部署至游戏 `Mods/`。实机确认**未完成** — 若 `Lane` 预制体带有 `RectMask2D`，振幅过大时音符可能被裁剪，这无法从代码确认，需看着实际画面调整振幅。
- 详情见 `02-systems/NOTE_SYSTEM.zh-CN.md`（“音符抖动效果”一节）、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 6 节）

## 2026-07-27 新增：通过配置文件指定分数上限

- **新增内容**：可通过 `SaveCustomKey/config.txt` 的 `MaxScore` 项指定满分基准值。新 Hook `JudgeScoreMaxHook`（`Hooks/GameplayHooks.cs`，Harmony Transpiler）替换硬编码在 `RG_PS_Judgement.Update()` / `CalculateJudgeScore(float)` 中的字面量 `1000000f`。
- 不直接烘焙新常量而改为调用 `GetMaxScore()`，从而无论配置加载与补丁应用顺序如何，始终读取最新配置值。若 `MaxScore` 为默认值，`Prepare()` 返回 `false`，根本不打补丁。
- 旧版 `config.txt` 中没有 `MaxScore` 项，缺失时会自动在文件末尾追加默认值行。
- **验证**：`dotnet build` 成功（0 警告），6 项逻辑测试通过，已部署至游戏 `Mods/`。实机中分数上限是否实际变化**未确认** — 需改值后游玩验证。
- 详情见 `02-systems/SCORE_SYSTEM.zh-CN.md`（“分数上限设置”一节）、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 6 节）

## 2026-07-26 新增：游玩场景按键显示（v0.1.4）

- **新增内容**：在游玩场景底部中央实时显示 7 条轨道（`LT LL L GATE R RR RT`）输入状态的叠加层。新文件 `Features/KeyViewerFeature.cs`，在 `Main.OnUpdate()/OnGUI()` 中调用。
- 按键标签从 `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()` 读取，因此在游戏中改键后会自动同步。输入检测直接轮询 `Input.GetKey()` — 游戏的 `ManagerPlay.LaneTouchStates` 在暂停或 Gate 未开启时不更新，用作按键显示并不准确。
- `config.txt` 中的 `EnableKeyViewer` 项此前只是被解析而无消费代码的死标志，本次起正式生效。
- **验证**：`dotnet build` 成功（0 警告），实机显示已确认正常。
- 详情见 `02-systems/PLAY_OVERLAY.zh-CN.md`、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 6 节）

## 2026-07-26 修复：判定条与实际游戏判定不一致的问题（v0.1.4）

- **症状**：显示的 ms 数值本身正确，但颜色与标签和实际判定等级不符。
- **原因**：判定条此前**硬编码**为 `±30ms = Perfect`、`±70ms = Great`。实际判定范围由 `ManagerPlay.Set()` 注入各难度的 `JudgeBalancer.BalanceList[(int)lv]`，Comet 72ms / Nova 54ms / SuperNova·Quasar 36ms（以 BLUESTAR 为准）各不相同。也就是说任何难度都对不上硬编码值，在 Comet 中以 50ms 击出的 BLUESTAR 在判定条上会被显示为 FAST/SLOW。
- **修复**：
  - 不再按误差大小猜测刻度颜色，而是直接使用 `OnGetJudge` 传入的 `EJudges` 值（BLUESTAR 蓝 / WHITESTAR 白 / YELLOWSTAR 黄 / REDSTAR 红）。
  - `JudgmentBar.RefreshJudgeRange()` 在运行时读取 `RG_PS_Judgement.JudgeRange`，自动使背景框与整个判定条比例尺匹配当前难度。
  - 将误差文本改为保留 1 位小数 + 判定等级名（`+32.4 ms · BLUESTAR (FAST)`），一并解决了原有 `F0` 四舍五入显示与游戏界面数字（`Mathf.Floor`）差 1ms 的问题。
- **遗留问题**：`OnGetJudge` 会通过 `WidgeInvoke` 广播给所有 `PlayWidget`，且 `JudgeTextViewer` 未重写双参数版本，因此单次击打可能被重复登记。对判定条显示无影响（同值叠绘），但若计划汇总为结算界面统计，需迁移至 Hook `RG_PS_Judgement.TryJudgeShortNote`（每音符仅一次）。
- **验证**：`dotnet build` 成功（0 警告），实机已确认各判定等级颜色显示正常。
- 详情见 `02-systems/PLAY_OVERLAY.zh-CN.md`

## 2026-07-18 新增：移植 InventoryPopup 模组的音符皮肤功能

- **背景**：应要求将独立仓库 `H:\source\repos\InventoryPopup` 中的自定义音符精灵（皮肤）替换功能整合进 `sxtg2-mod`。
- **已移植**：Hook `RhythmGame.NoteGenerator.Generate` → 将 `CustomNotes` 文件夹的 PNG 精灵应用到生成的 `RG_NoteObject` 的 `shortNote`/`tailNote`/`holdTexture` 字段 → 强制刷新 UI 渲染器。新文件：`Loaders/CustomNoteSpriteLoader.cs`、`Hooks/Note/NoteSpriteHook.cs`、`Helpers/UI/NoteRendererRecovery.cs`。
- **未移植**：`InventoryPopup` 中的诊断代码（无差别 Hook 所有 public 方法打印日志、`NoteAnalyzer`/`SceneAnalyzer`/`UIRendererAnalyzer`、`Setter_NoteSpeed` Hook 等）属于分析工具而非实际功能，故未移植。硬编码的游戏路径（`H:\Sixtar Gate STARTRAIL custom mode`）也按 `sxtg2` 惯例替换为基于 `Application.dataPath` 的动态路径。
- **验证**：`dotnet build` 成功（0 警告）。实机运行尚未确认 — 需在 `CustomNotes` 文件夹放入 PNG 后游玩测试。
- 详情见 `02-systems/NOTE_SYSTEM.zh-CN.md`（“音符皮肤”一节）、`02-systems/HOOK_SYSTEM.zh-CN.md`（`NoteSpriteHook`）、`01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 5 节，`CustomNotes` 文件夹规则）

## 2026-07-18 新增：SaveCustomKey 文件夹创建逻辑

- 仅添加了在模组初始化时自动创建 `{游戏安装文件夹}\SaveCustomKey\` 文件夹的逻辑（`Helpers/SaveCustomKeyFolderHelper.cs`）。目前尚未有读写该文件夹的功能 — 作为今后自定义键位预设保存/读取功能的准备步骤。
- 详情见 `01-user-guide/INSTALL_AND_LAYOUT.zh-CN.md`（第 6 节）

## 2026-07-18 修复：游戏退出时报错“清理场景检测模组时发生错误”

- **症状**：每次退出游戏时，`MelonLoader\Latest.log` 都会打印红色 ERROR 行：`Operation is not valid due to the current state of the object.`。
- **根本原因**：添加堆栈跟踪后确认，这是 `System.MulticastDelegate.RemoveImpl` → `SceneManager.remove_sceneLoaded` 抛出的 `InvalidOperationException`。属于 Unity 所用旧版 Mono 运行时在 `OnApplicationQuit` 时机尝试取消静态事件订阅时的运行时特性，并非模组逻辑 Bug。
- **判断**：`SceneDetector.Cleanup()` 仅在 `Main.OnApplicationQuit()` 这一处被调用，而进程退出时取消事件订阅本身毫无作用（此后不会再触发 `sceneLoaded`）。也就是说该调用毫无收益地触碰了 Mono 脆弱的内部路径。
- **修复**：没有选择降低日志级别或静默吞掉异常，而是彻底移除了本就毫无意义的 `Main.OnApplicationQuit()` 与 `SceneDetector.Cleanup()`。

## 2026-07-18 修复：自制谱面分数 / 通关音效时机错误

- **症状**：游玩自制谱面时，曲目尚未结束（或在奇怪的时机）就播放了 `Clear_FullCombo`/`Clear_Normal` 音效。
- **根本原因**：`SXGTData.totalNotes`/`totalNoteWithTicks` 保留了供体（复制原版）曲目的音符数，`CustomChartInjector` 只替换了 `laneData`（音符列表）却未更新这两个计数字段。由于游戏的分数计算（`JudgeScore`）与曲目结束判定（`elapsedNote >= totalNoteWithTicks`）全部基于这两个值，当自制谱面与供体曲目音符数不同时就会出现判定错乱。
- **此前（无效）的尝试**：曾有将 `maxScore`/`MaxScore` 字段改为 -1 的修正，但原版分数计算式根本不读取该字段，毫无意义；将通关音效临时 Hook 替换为 `KeyBlue_Tam` 也只是掩盖症状。
- **修复**：让 `CustomChartInjector` 在实际向轨道注入音符时直接统计成功注入的音符数（与原版一致排除轨道 9/10，长条音符计入 `tickLength`），注入完成后立即覆盖 `SXGTData.totalNotes`/`totalNoteWithTicks`。已通过实机测试确认。
- **后续**：根因修复后，实机已确认不再需要用 `KeyBlue_Tam` 掩盖 `Clear_FullCombo`/`Clear_Normal` 的权宜之计。已删除 Hook `SoundObject.Play`/`PlayAndDestroy` 的通关音效替换代码，并移除了启动初期对 `Resources` 的全量扫描。
- 详情见 `02-systems/SCORE_SYSTEM.zh-CN.md`、`01-user-guide/TROUBLESHOOTING.zh-CN.md`（第 5 项）

## 近期整理记录

- 移除未使用/未启用的 C# 文件
  - `NumberInterpolatorHook`
  - `CustomAlbumManager`
  - `DictionaryHelper`、`InitReport`、`ResourceManagerHelper`
  - `NoteGroupProcessor`、`NoteMatcher`、`NoteDataExtractor`
  - `Models/*`、`Manipulators/*`
- 移除诊断性 Hook
  - `SXGTReaderHook.*`
  - `MusicSelectAnalyzer.Diagnostics`
  - `SXGTDataHook.Diagnostics`
- 移除初期诊断扫描
  - `InitialMediaFileScanner`
- 整理重复职责
  - 新增 `BmsFileResolver`
  - 统一 BMS 文件扩展名与文件选择规则
- 移除不必要的警告
  - 移除 `ManagerPlay.targetBestScore` 修正
- 2026-07-18 无用代码清理
  - 删除 `HighscoreMeterHook` 与 `SoundObjectClipAccessor`
  - 删除 `SXGTDataHook.Score` 中无效的 `maxScore` 修正
  - 删除强制触发/搜索 ESC 暂停的代码
  - 仅保留原版 `PauseGame` 之后的自定义曲绘应用

## 当前核心流程

```text
MusicSelect
  -> TrackDataAnalyzer 注入自定义 TrackData
  -> ManagerMusicSelectHook 处理所选曲目/缩略图/试听

PlayLoading / PlayStart
  -> TextHook 或 CustomPlayStartupFlow 加载 BMS
  -> BmsFileResolver 选择 BMS 文件
  -> BmsParser 解析
  -> CustomChartInjector 准备生成音符

SXGTData / ManagerPlay
  -> SXGTDataHook 移除原版音符
  -> CustomChartInjector 向 laneData 注入自定义音符
  -> BGAPlayerHook/BGMPlayerHook 替换媒体
  -> BGABGMSyncHook 同步 BGA/BGM
```

## 遗留注意事项

- 基于 `TextHook` 的 `"커스텀 차트"` 文本检测仍属于范围较广的 Hook。
- `MusicSelectAnalyzer` 仍会执行部分全场景搜索。
- 基于 `FindObjectsOfType` 的查找因模组特性而保留，需持续关注其是否处于高频调用路径。
- `02-systems/` 中的部分详细文档可能仍留有旧版代码的说明。
