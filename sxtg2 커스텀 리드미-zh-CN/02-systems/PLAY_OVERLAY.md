[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PLAY_OVERLAY.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/PLAY_OVERLAY.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/PLAY_OVERLAY.md) · [简体中文](PLAY_OVERLAY.md)

> 本文档为韩语原版的翻译。

# 游玩叠加层（判定条 / 按键显示）

介绍通过 IMGUI（`OnGUI`）绘制在游玩场景上方的两个叠加层。由于不触碰游戏自身的 UI 画布，而是在 MelonLoader 的 `OnGUI` 回调中直接绘制，因此不会对游戏原版 UI 层级产生任何影响。

- 实现：`sxtg2-mod/Features/JudgmentBarFeature.cs`、`sxtg2-mod/Features/KeyViewerFeature.cs`
- 入口：`sxtg2-mod/Main/Main.cs` 中的 `OnUpdate()` / `OnGUI()`
- 显示开关：`SaveCustomKey/config.txt` 中的 `EnableJudgmentBar`、`EnableKeyViewer`（完整配置文件说明见 `01-user-guide/INSTALL_AND_LAYOUT.md` 第 6 节）

两个叠加层均仅在 `AutoPlayHook.IsPlayScene` 为真且未处于暂停状态（`ManagerPlay.Instance.isOnPause`）时更新和渲染。该标志由 `Main.UpdatePlaySceneState()` 通过 `ConfigValueParser.IsPlaySceneName()` 判断，已排除 `PlayLoading` 场景。

---

## 1) 判定条（JudgmentBar）

每击打一颗音符时，将实际判定误差（ms）作为刻度线留在标尺上，并以文本显示最后一次击打的数值。

### 数据来源

当音符判定确定后，游戏会向所有 `PlayWidget` 广播判定结果：

```text
RG_PS_Judgement.TryJudgeShortNote(judgeTime, note)
  judgeTime -= userData.adjustSync / 1000      // 应用用户同步偏移补偿
  -> ManagerPlay.WidgeInvoke(pw => pw.OnGetJudge((EJudges)i, note.timing - judgeTime))
```

`FastSlowMeter_OnGetJudge_Patch` 以 Postfix 方式 Hook 该 `OnGetJudge(EJudges, float)`，获取**判定等级（`EJudges`）**与**误差（秒）**。因此屏幕上显示的 ms 就是游戏实际用于判定的原值，并且已经包含玩家的同步偏移补偿。

正负号规则与原版 `FastSlowMeter` 一致——**正数 = FAST（击打偏早）**，负数 = SLOW。

### 判定范围因难度而异

颜色与刻度并非硬编码常量，而是遵循游戏注入的实际判定范围。`ManagerPlay.Set()` 会按难度将 `JudgeBalancer.BalanceList[(int)lv]` 通过 `RG_PS_Judgement.SetJudgeRange()` 传入；模组在进入场景及曲目开始（`ManagerPlay.FetchBMSToModules` Postfix）时通过 `JudgmentBar.RefreshJudgeRange()` 读取 `ManagerPlay.Instance.judgeModule.JudgeRange` 并以 ms 为单位缓存。切换场景时由 `JudgmentBar.Reset()` 清空历史记录与范围。

| 难度 | BLUESTAR | WHITESTAR | YELLOWSTAR | REDSTAR |
| --- | --- | --- | --- | --- |
| Comet | 72ms | 119ms | 170ms | 204ms |
| Nova | 54ms | 102ms | 153ms | 204ms |
| SuperNova / Quasar | 36ms | 85ms | 136ms | 187ms |

在判定模块尚未准备就绪的帧中，使用 SuperNova/Quasar 基准作为回退值。

### 显示规则

- 刻度颜色：完全对应游戏判定等级 — BLUESTAR 蓝 / WHITESTAR 白 / YELLOWSTAR 黄 / REDSTAR 红
- 背景框：分别叠加显示 BLUESTAR / WHITESTAR / YELLOWSTAR 边界
- 判定条总宽：按 REDSTAR 边界（= 可判定的最大误差）自动缩放
- 文本：`+32.4 ms · BLUESTAR (FAST)` 格式（保留 1 位小数）
- 刻度与文本在 1.5 秒内逐渐淡出。
- 刚产生的判定会在 0.12 秒内更亮、更长，随后恢复为等级颜色（v1.7.0）。位置不会移动。
- 布局：`JudgmentBarVertical=1` 时位于屏幕左侧竖条（`x=60`），`0` 时位于屏幕正中横条
- 样式：可通过 `JudgmentBarShape` 在 `0`（矩形条）、`1`（胶囊）、`2`（三角/菱形）中选择。
  - 与旧版 `JudgmentBarCapsule=1` 配置保持 100% 向下兼容。
  - 三角（Triangle）样式会生成中心（0ms）最宽、向两端（±MaxMs）误差极限逐渐变尖的菱形遮罩纹理（`GetTriangleTexture`）并进行抗锯齿渲染。
  - 可通过 `JudgmentBarRangeShape`（`-1` = 跟随背景轨，`0` = 矩形，`1` = 胶囊，`2` = 三角）统一或单独调整内部等级范围框（BLUESTAR/WHITESTAR/YELLOWSTAR）的样式。
- 左右位置：通过 `JudgmentBarSide` 选择 `Left`（屏幕左边缘，留白 60px）/ `Right`（屏幕右边缘，留白 60px）/ `Center`（默认值 — 竖条保持居左，横条保持居中）。竖条放在 `Right` 时，击打文本标签会自动贴在条左侧，不会超出屏幕裁剪。

### 未来计划：分等级累计判定计数器

**计划中**：计划新增在游玩期间实时显示 BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR 4 个等级累计数量的小组件（计划设计为像判定条那样通过类似 `EnableJudgmentBar` 的开关控制启闭）。

- 游戏原版中数据已经完整累计：`RG_PS_Judgement.JudgeCount`（`sxtg2/RhythmGame.Play/RG_PS_Judgement.cs`）为 `JudgeCounter` 类型（`sxtg2/JudgeCounter.cs`，`int[4]` 数组），每次音符判定时在 `JudgeDivergence()` 中通过 `JudgeCount.AddJudge(j)` 累加，可直接按 `JudgeCount[(int)EJudges.BLUESTAR]` 等方式按等级读取。
- 原版游戏只有实时显示 REDSTAR（Miss）的 `RedStarCounter`（`sxtg2/RhythmGame.Play/RedStarCounter.cs`，继承 `PlayWidget`，文本 `"Red : N"`），没有 BLUESTAR/WHITESTAR/YELLOWSTAR 的实时组件——新组件即将其扩展为涵盖全部 4 个等级。
- 实现方向倾向于像 `JudgmentBar` 一样在 `OnGUI` 中直接绘制，数据源可复用 `FastSlowMeter_OnGetJudge_Patch`（同文件，Hook `RG_PS_Judgement.JudgeDivergence`），或每帧直接读取 `RG_PS_Judgement.Instance.JudgeCount`。

### 精度限制（游戏原版特性）

`ManagerPlay.CurTime` 并非基于音频时钟，而是基于 `Time.time` 计算（`CurTime = Time.time - SumPausedTime - playSceneStartTime`），按键输入也通过 `Update` 轮询处理。因此判定时刻的分辨率按帧量化（60fps 下约 16.7ms）。显示的 ms 值是在“与游戏自身所做判定完全一致”的意义上精确，而非物理绝对误差。

### 防止重复登记（`BindingFlags.DeclaredOnly`）

`OnGetJudge` 会通过 `WidgeInvoke` **广播给所有 `PlayWidget`**。过去由于 `JudgeTextViewer` 未重写双参数版本，继承自基类的 `PlayWidget.OnGetJudge(EJudges, float)` 也会被一并 Hook，导致单次击打可能重复登记多次。v1.5.0 中在 `FastSlowMeter_OnGetJudge_Patch.TargetMethods` 添加了 `BindingFlags.DeclaredOnly`，修正为仅单一 Hook `FastSlowMeter.OnGetJudge(EJudges, float)`。

---

## 2) 按键显示（KeyViewer）

在游玩场景底部中央实时显示 7 条轨道的输入状态。

### 轨道布局

屏幕从左到右顺序为 `LT LL L GATE R RR RT`（`SixtarInput.RhythmGame_*`）。与游戏内部轨道索引（`LaneIndex`）顺序不同，按键显示遵循屏幕上的视觉排布顺序。

### 按键标签

从 `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()` 读取实际 `KeyCode`，因此在游戏设置中改键后标签会同步变化。切换场景时通过 `KeyViewer.Reset()` 清空缓存并在下次轮询时重新读取。

标签会缩写显示，如 `Alpha1` → `1`、`Space` → `SPC`、`LeftShift` → `LSFT`；绑定为 `KeyCode.None` 的轨道（如未使用的 GATESUB）会以半透明 `-` 显示。

### 输入检测

在 `Main.OnUpdate()` 中由 `KeyViewer.Poll()` 直接轮询 `Input.GetKey()`。不使用游戏自带的 `ManagerPlay.LaneTouchStates`，是因为该数组在暂停（`isOnPause`）或 Gate 未打开（`gear.IsGateOpened == false`）时不会更新，按下按键也会一直保持 false。按键显示理应直接反映物理按键输入。

### 显示规则与颜色自定义

- 按下时立即点亮；松开时立即变暗，余光在 0.12 秒内消失（v1.7.0）。
- 方框尺寸 `44×44`，间距 `6`，距屏幕底部 `56px`
- 可在 `config.txt` 中自定义颜色：
  - `KeyViewerPressedColor`：普通音符键按下时的背景色（默认 `#26BFD9D9` / 青色）
  - `KeyViewerNormalColor`：未按下时的背景色（默认 `#141414A6` / 半透明深色）
  - `KeyViewerGatePressedColor`：中央 GATE 键按下时的专用背景色（默认 `#FF4081E6` / 洋红）
- 支持的颜色格式：
  - HEX 十六进制色码：`#00FFCC`、`#26BFD9D9`
  - RGBA 数值：`255,128,0`、`0.15,0.75,0.85,0.85`
  - **韩文颜色名**：`시안`（青）、`마젠타`（洋红）、`노랑`（黄）、`빨강`（红）、`파랑`（蓝）、`초록`（绿）、`흰색`（白）、`검정`（黑）、`주황`（橙）、`보라`（紫）、`분홍`（粉）、`하늘색`（天蓝）、`민트`（薄荷绿）等
- 按渲染顺序在判定条之后绘制，若重叠则按键显示位于上层。（默认坐标下不会重叠——仅在窗口小于 `868×500` 时与竖向判定条重叠，或窗口高度低于 `224px` 时与横向判定条重叠。）
