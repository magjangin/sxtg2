[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/INSTALL_AND_LAYOUT.md) · [English](../../sxtg2%20커스텀%20리드미-en/01-user-guide/INSTALL_AND_LAYOUT.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/01-user-guide/INSTALL_AND_LAYOUT.md) · [简体中文](INSTALL_AND_LAYOUT.md)

> 本文档为韩语原版的翻译。

# 安装与文件夹结构指南（基于 sxtg2）

本文档以**最小规则 + 实际代码搜索范围**为基准，说明“应该把什么放到哪里”。

## 1) 安装（Mods）

- 构建产物：`sxtg2-mod\bin\Debug\sxtg2.dll`
- 安装位置：`{游戏安装文件夹}\Mods\sxtg2.dll`
- `build.bat` 默认会一并执行复制到上述路径（若游戏路径不同，仅需修改顶部的 `GAME_PATH`；仓库路径根据批处理文件位置自动获取）。

## 2) `hwa` 文件夹（必需）

目前 `sxtg2` 不会自动创建 `hwa` 文件夹（新版构建中 `Main.OnInitializeMelon` 会在启动时创建，若无请手动创建）。  
请在以下路径手动创建文件夹：

- `{游戏安装文件夹}\hwa\`

## 3) 推荐文件夹结构（专辑文件夹）

`sxtg2` 将 `hwa` 下的**第一级子文件夹视为“专辑文件夹”**，用于基于曲目 `DisplayName`/`trackId` 的匹配。

示例：

```text
{游戏安装文件夹}\hwa\
  \Album_A\
    trackinfo.txt
    <trackId>.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
  \Album_B\
    ...
  \(root files - optional)\
    any.bms
    any.mp4
    any.ogg
```

## 4) 资源文件规则（摘要）

### BMS

- 扩展名：`.bms`、`.bme`、`.bml`
- 初始扫描（统计/默认值设置）仅检查 `hwa` 根目录 + 专辑文件夹（1 级）。
- 游玩时会通过基于曲目的查找优先尝试专辑文件夹匹配。

### BGA

- 扩展名：`.mp4`
- 优先专辑文件夹，若无则查找 `hwa` 根目录

### BGM

- 扩展名：`.ogg`、`.mp3`、`.wav`
- 优先级：OGG → MP3 → WAV（文件夹内第一个文件）

### Preview（试听）

- 优先 `demo.ogg`，若无则 `music.ogg`（按扩展名也存在回退）
- 相关实现以 `ManagerMusicSelectHook.Preview.cs` 为准。

### TrackInfo（txt）

- 可按专辑文件夹提供曲目标题、曲师、难度等元数据。
- 相关实现请参考 `sxtg2-mod/Loaders/TrackInfoParser.cs`、`sxtg2-mod/Features/TrackDataAnalyzer.cs`。

## 5) `CustomNotes` 文件夹（可选，自定义音符皮肤）

- 路径：`{游戏安装文件夹}\CustomNotes\`
- 若文件夹不存在，模组初始化时会自动创建（`Loaders/CustomNoteLoaders.cs` 中的 `CustomNoteSpriteLoader`）。
- 可通过 `config.txt` 的 `CustomNotes=0` 关闭（无需删除 PNG 即可恢复游戏默认音符）。详见第 6 节。
- **在游戏背包中选择**（v1.4.0）：只要存在任意一张音符 PNG，背包 → 音符设置 → 音符皮肤列表末尾就会出现自定义音符条目。光标移到该项即装备（`CustomNotes=1`），移到其他皮肤则解除（`CustomNotes=0`）。模组会自动改写 `config.txt` 中的 `CustomNotes` 行。
  - 自定义音符**叠加在 `Default` 皮肤之上**。缺少 PNG 的音符（如白色音符）与击打特效沿用 `Default`。
  - 游戏存档（`noteSkin`）始终只保存 `Default`，因此卸除模组也不会破坏存档。
  - 放入 `Thumbnail.png` 会用作列表槽位图标（建议正方形，不作为音符图案使用）。缺少时显示问号图标。
  - 仍保留旧版方式：在 `config.txt` 中只开启 `CustomNotes=1` 时会叠加在当前装备的皮肤之上。
- 文件名规则（忽略大小写，仅限 PNG）：
  - `Blue.png`、`Red.png` — 主音符。缺少时保留游戏默认精灵（无回退）
  - `Gate.png` — Gate 音符。缺少时回退为 `Blue.png`
  - 尾音符（长条末端）：优先查找 `RedTail`/`TailRed`、`BlueTail`/`TailBlue`、`GateTail`/`TailGate`，若无则依次查找共用 `Tail`/`TailNote`。全无则不应用（无回退）
  - 长条躯干：优先查找 `RedHold`/`HoldRed`、`BlueHold`/`HoldBlue`、`GateHold`/`HoldGate`，若无则依次查找共用 `Hold`/`HoldTexture`。全无则不应用（无回退）
- 相关实现：`Loaders/CustomNoteLoaders.cs`（`CustomNoteSpriteLoader`、`NoteRendererRecovery`）、`Hooks/GameplayHooks.cs`（`NoteSpriteHook`）、`Features/CustomNoteSkinFeature.cs`（背包条目）。
- 详细流程请参阅 `02-systems/NOTE_SYSTEM.md` 的“音符皮肤（自定义精灵）”一节。

## 6) `SaveCustomKey` 文件夹（模组配置文件）

- 路径：`{游戏安装文件夹}\SaveCustomKey\config.txt`
- 模组初始化时，`SaveCustomKeyConfig.Initialize()`（`Helpers/ModHelpers.cs`）会自动创建并读取文件夹和配置文件。配置会在启动游戏时以及**每次进入游玩场景时**重新读取，因此保持游戏运行修改并保存后，从下一首（含重试）起即可生效。单曲游玩途中不会变化。
- 值格式灵活：`1`/`0`、`true`/`false`、`on`/`off`、`켜짐`/`꺼짐` 均可识别。以 `#` 或 `//` 开头的行为注释。数值项末尾可带 `%`。
- **文件按分类分区（`# ===== [名称] =====`）组织**（v1.4.0）。旧版单行列表格式会在启动游戏时保留原值并重写为分区格式，原文件保留为 `config.txt.bak`。即便已是分区格式但缺少条目，也会用相同方式以默认值补全（仅在启动游戏时执行，每曲重载时不会改写文件）。自定义注释仅保留在 `.bak` 中。
- 未知配置名会被忽略并输出警告日志。超出允许范围或无法解析为数字的值也会输出警告并保持默认值。

### [游玩]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `AutoPlay` | `0` | 自动游玩 |
| `AllPerfect` | `0` | 将所有判定强制设为 BLUESTAR |
| `BlockSave` | `1` | 拦截最佳成绩/排行榜保存 |
| `MaxScore` | `1000000` | 分数上限（满分基准值）。别名 `ScoreLimit`。仅在非 1000000 时挂载 IL 补丁（`02-systems/SCORE_SYSTEM.md`“分数上限设置”） |

### [判定条]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `EnableJudgmentBar` | `1` | 显示实时判定条。别名 `JudgmentBar` |
| `JudgmentBarVertical` | `1` | 判定条方向（1 = 竖向，0 = 横向） |
| `JudgmentBarShape` | `0` | 判定条样式（0 = 矩形，1 = 胶囊，2 = 三角）。旧版 `JudgmentBarCapsule=1` 同样解析为胶囊 |
| `JudgmentBarRangeShape` | `-1` | 内部范围框样式（-1 = 跟随判定条样式） |
| `JudgmentBarSide` | `Center` | 左右位置（`Left`/`Right`/`Center`）。别名 `JudgmentBarPosition` |

### [按键显示]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `EnableKeyViewer` | `1` | 显示实时按键显示。别名 `KeyViewer` |
| `KeyViewerPressedColor` | `#26BFD9D9` | 按下时颜色。支持 `#RRGGBB`、`#RRGGBBAA`、`R,G,B,A` 及韩文颜色名（如 `시안`、`마젠타` 等） |
| `KeyViewerNormalColor` | `#141414A6` | 未按下时颜色 |
| `KeyViewerGatePressedColor` | `#FF4080E6` | 按下 GATE 键（中央第 4 轨）时的颜色 |

### [音符抖动] / [音符速度混乱]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `NoteSway` | `0` | 音符如雪花般左右摇曳下落的特效。别名 `EnableNoteSway` |
| `NoteSwayAmplitude` | `12` | 抖动幅度（像素） |
| `NoteSwaySpeed` | `0.8` | 抖动速度（每秒往返次数） |
| `NoteSwayDamping` | `1` | 靠近判定线时使抖动逐渐平息 |
| `NoteSwayDampingTime` | `0.4` | 距离判定线多少秒前开始衰减（秒） |
| `NoteSpeedChaos` | `0` | [挑战] 使每颗音符下落速度各不相同。别名 `EnableNoteSpeedChaos` |
| `NoteSpeedChaosMin` | `0.6` | 速度倍率最小值（1 = 原速） |
| `NoteSpeedChaosMax` | `1.8` | 速度倍率最大值（若小于 Min 则互换） |
| `NoteSpeedChaosPerLane` | `0` | 1 = 按轨道，0 = 按音符区分速度 |

`NoteSway` 与 `NoteSpeedChaos` 对判定没有任何影响（判定只看时间）。详情参见 `02-systems/NOTE_SYSTEM.md` 中的“音符抖动效果”/“音符速度混乱”一节。

### [自定义音符皮肤]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `CustomNotes` | `1` | 用 `CustomNotes` 文件夹 PNG 替换音符皮肤（0 = 游戏默认音符）。别名 `EnableCustomNotes`。在背包选择自定义音符时自动切换（第 5 节） |

### [上隐 / 下隐]

所有位置均以 **判定线 = 0%、音符出现的屏幕边缘 = 100%** 为准。

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `Sudden` | `0` | [挑战] 干脆遮住上方的比例（%，0~90）。音符晚出现。别名 `SuddenPlus` |
| `Hidden` | `0` | [挑战] 干脆遮住判定线侧的比例（%，0~90）。音符在击打前消失。别名 `HiddenPlus` |
| `LaneCoverSoftness` | `24` | 轻微柔化遮罩边界的宽度（像素，0 = 锐利切割） |

- 若 `Sudden + Hidden` 超过 90，则会缩减 `Hidden`。

### [渐入 / 渐出]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `FadeIn` | `0` | [挑战] 渐入：下落音符逐渐显现（1 = 开启） |
| `FadeInStart` | `100` | 开始显现的位置（%）。100 = 从屏幕边缘开始 |
| `FadeInLength` | `20` | 在该长度（%）内从透明 → 不透明 |
| `FadeOut` | `0` | [挑战] 渐出：接近判定线的音符逐渐消失（1 = 开启） |
| `FadeOutStart` | `20` | 开始消失的位置（%） |
| `FadeOutLength` | `20` | 在该长度（%）内从不透明 → 透明。默认值（20, 20）在判定线处完全消失 |

- 示例：`FadeIn=1`、`FadeInStart=70`、`FadeInLength=30` → 上方 30%（70~100%）不可见，从 70% 起透明出现并在 40% 高度起完全可见。`FadeOut=1`、`FadeOutStart=40`、`FadeOutLength=30` → 从 40% 高度起变淡，在 10% 高度处完全消失。
- 同侧同时开启上隐（或下隐）时，**采用遮挡更多一侧的边界**。例如：`Sudden=30`（遮住 70% 以上）+ `FadeInStart=90`、`FadeInLength=30` → 音符在 70% 处透明出现，60% 起完全可见。
- 若长度大于起始位置，则在判定线（0%）处结束。
- 上隐、下隐与渐入渐出合并后可见区间窄于 10% 时，会输出警告并关闭渐入渐出。若渐入尚未结束就开始渐出（音符全程无法达到完全不透明），仅输出警告。

### [自制曲目马拉松] / [诊断]

| 键名 | 默认值 | 说明 |
| --- | --- | --- |
| `CustomMarathon` | `0` | 自制曲目马拉松：结算界面按 Enter 立即开始下一首自制曲目，全部各打一遍后返回列表（第 7 节）。别名 `EnableCustomMarathon` |
| `CustomMarathonAutoNext` | `0` | 马拉松期间在结算界面经过此秒数后自动下一首（0 = 仅在按 Enter 时） |
| `LaneCoverDebug` | `0` | 在屏幕上绘制上隐/下隐/渐入渐出计算线（红 = 判定线，青 = 遮罩边界，黄绿 = 渐入渐出结束处） |
| `SmokeTest` | `0` | 无人值守检查。设为 1 后启动游戏，会静音自动游玩一首自定义曲直到结算界面，并在日志中写入 `[SmokeTest] PASS`/`FAIL`。不保存记录。检查完请改回 0（仅在游戏启动时读取） |

- **`Sudden`/`Hidden`/`FadeIn`/`FadeOut` 每次启动游戏都会恢复为 0（关闭）。** 模组加载时会将内存值与 `config.txt` 中对应行改写为 0（保留其余行、注释、编码与换行符）。渐入渐出的位置和长度（如 `FadeInStart` 等）会保留，因此启动游戏后只需改 `FadeIn=1` 即可从下一首起在本次会话内生效。
- 判定条/按键显示的显示规则与行为请参考 `02-systems/PLAY_OVERLAY.md`。
- 游戏自身的自定义按键设置由 `UserAccountModule.Instance.userData.customKeySetting`（存档数据内部，`GameSetting/KeyPresetSetting.cs`）管理，与本文件夹无关。目前尚未提供按键预设文件导出/导入功能。

## 7) 自制曲目马拉松（`CustomMarathon=1`）

无需经过“结算界面 → 曲目列表 → 选择下一首”，将自制曲目**各打正好一遍**的连续游玩模式。

1. 在 `config.txt` 中设置 `CustomMarathon=1`，然后从曲目列表中开始任意一首自制曲目。
2. 结算界面顶部会显示马拉松进度与下一首曲名。**Enter = 立即开始下一首**，**Esc = 中止并返回列表**。
3. **顺序为随机。** 最初选中的曲目排第 1，其余自制曲目在每次开始马拉松时重新洗牌且不重复（结算界面可预览下一首及再往后两首）。所有自制曲目各游玩一遍后，最后一次结算界面会提示完赛，按 Enter 返回列表。
4. 难度（Comet~Quasar）与游玩风格全程保持最初所选的设置。

- 重试（Retry）只是重打同一首曲目，不会推进顺序。
- 游玩途中从暂停菜单退出到列表会当场结束马拉松。
- 若填入如 `CustomMarathonAutoNext=5` 的秒数，会在结算界面 5 秒后自动进入下一首（最后一首除外）。
- 若开始官方曲目，则不会启动马拉松。实现：`Features/CustomMarathonFeature.cs`。

---

## 技术栈与 DLL 引用

### 项目设置

- **目标框架**：.NET Framework 4.7.2
- **项目文件**：`sxtg2-mod/sxtg2.csproj`

### 程序集特性

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**位置**：`sxtg2-mod/Main/`（入口：`Main.cs`）

### DLL 引用

#### MelonLoader 相关
- **MelonLoader.dll**：`{游戏安装文件夹}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**：`{游戏安装文件夹}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine 相关
所有 Unity DLL 均位于 `{游戏安装文件夹}\Sixtar Gate STARTRAIL_Data\Managed\` 路径下：

- **UnityEngine.dll**：Unity 引擎核心
- **UnityEngine.CoreModule.dll**：Unity 核心模块
- **UnityEngine.AudioModule.dll**：音频模块（BGM 替换）
- **UnityEngine.VideoModule.dll**：视频模块（BGA 替换）
- **UnityEngine.UnityWebRequestModule.dll**：Web 请求模块
- **UnityEngine.UnityWebRequestAudioModule.dll**：音频 Web 请求模块（BGM 流式加载）
- **UnityEngine.UnityWebRequestTextureModule.dll**：纹理 Web 请求模块（缩略图加载）
- **UnityEngine.InputLegacyModule.dll**：输入模块（ESC 按键检测）
- **UnityEngine.ImageConversionModule.dll**：图像转换模块（缩略图加载）
- **UnityEngine.UI.dll**：Unity UI 模块（文本 Hook）

**项目文件引用**：`sxtg2-mod/sxtg2.csproj`
