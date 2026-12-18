[한국어](../../sxtg2%20커스텀%20리드미/03-development/IMPLEMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/IMPLEMENTATION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/IMPLEMENTATION.md) · [简体中文](IMPLEMENTATION.md)

> 本文档为韩语原版的翻译。

# 实现细节

本文档说明 **`sxtg2` 模组（当前解决方案/构建目标）** 的实现细节与 Hook 过程。

## 目录

1. [Hook 策略](#hook-策略)
2. [类型提取实现](#类型提取实现)
3. [音符注入实现](#音符注入实现)
4. [构造函数调用实现](#构造函数调用实现)
5. [字段设置实现](#字段设置实现)
6. [BGA/BGM 替换实现](#bgabgm-替换实现)

---

## Hook 策略

### 使用 Harmony 补丁

模组使用 Harmony 库来 Hook 游戏方法。

**初始化模式：**
```csharp
public static void Initialize()
{
    if (_isInitialized) return;
    
    var harmony = new Harmony("sxtg2.HookName");
    var targetType = TypeFinderHelper.FindType("TargetType");
    var targetMethod = targetType.GetMethod("TargetMethod");
    var postfix = new HarmonyMethod(typeof(HookClass).GetMethod("PostfixMethod"));
    
    harmony.Patch(targetMethod, postfix: postfix);
    _isInitialized = true;
}
```

### 核心 Hook 点

1. **`SXGTData` 构造函数**
   - 目的：保存 `SXGTData` 实例
   - 位置：`SXGTDataHook.SXGTDataConstructorPostfix`
   - 行为：仅保存实例，实际处理留待后续执行

2. **`ManagerPlay` 方法**
   - `set_bms`：设置谱面数据时
   - `FetchBMSToModules`：加载 BMS 文件时
   - `GetPatternFromDir`：加载谱面模式时
   - 位置：`ManagerPlayHook`
   - 行为：触发原版音符移除与自定义谱面注入

3. **文本设置（`UnityEngine.UI.Text`、`TMPro.TextMeshProUGUI`）**
   - 目的：检测 `"커스텀 차트"` 文本并自动注入 BMS
   - 位置：`TextHook.TextSetterPrefix`
   - 行为：在游玩加载场景检测到 `"커스텀 차트"` 文本时自动加载并注入 BMS 文件

4. **`ManagerMusicSelect` 方法**
   - `ChangeTrackCursor`：曲目选择变更时
   - `ChangeLevelCursor`：难度选择变更时
   - 位置：`ManagerMusicSelectHook`
   - 行为：选中自制曲目时注入缩略图与 `demo.ogg`

5. **场景加载事件**
   - 目的：检测场景切换并触发自动分析
   - 位置：`SceneDetector.OnSceneLoaded`
   - 行为：`MusicSelect` 场景加载时自动分析并注入 `TrackData`

---

## 类型提取实现

### 从 `laneData` 提取实际类型

**位置：** `SXGTDataHook.ClearAllNotes()`

1. 获取 `laneData` 字段。
2. 遍历各轨道（0~9）中的音符，通过 `note.GetType()` 区分 `ShortNote` 与 `HoldNote`。
3. 缓存到 `_shortNoteType`、`_holdNoteType`，并通过 `GetShortNoteType()` / `GetHoldNoteType()` 返回。

---

## 音符注入实现

**位置：** `CustomChartInjector.InjectBmsNotesToLaneData()`

1. 通过 `SXGTDataHook.GetActualNoteType()` 确认实际音符类型，并通过 `CustomChartInjector.CacheEnums(actualNoteType)` 缓存枚举（2025.12 优化）。
2. 检查 `laneData[lane]` 的 `List<T>` 泛型元素类型。
3. 遍历所有 `ParsedNote`，调用 `CreateGameNote(parsedNote, noteDataType)` 创建实例并添加到 `laneData`。

---

## 构造函数调用实现

**位置：** `CustomChartInjector.CreateGameNote()`

1. 若为 `NoteType.Long` 或 `NoteType.Open` 则视为长条音符，选用 `GetHoldNoteType()` / `GetShortNoteType()`。
2. 对于长条音符且 `Length > 0f`，优先查找接收 `duration`（`float`）或 `tickTime`（`float[]`）的 5 参数及以上构造函数。
3. 若未找到，则回退到 2 参数基础构造函数 `(timing, lane)`。

---

## 字段设置实现

- `FindFieldCaseInsensitive()`：优先精确匹配名称，缺失时忽略大小写查找 `FieldInfo`。
- `SetNoteField()`：设置 `duration`、`tickTime`、`tickLength`、`tickJudge`、`isFinished`、`isHeadJudged`、`elapsedTick`。
- `TrackDataAnalyzer.SetDifficultyFields()`：将 `track_info.txt` 中的难度数组写入 `Level`/`Level_LITE`（`String[]` 2 位补零格式，或 `int[]`/`byte[]`/`short[]`）。

---

## BGA/BGM 替换实现

### 游玩启动编排（`CustomPlayStartupFlow.cs`）

`ManagerPlayHook.PlayStart.cs` 中的 `OnPlaySceneStart(...)` 委托给 `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)`：

1. 通过 `CustomPlayContext.TryResolveCurrentCustomTrack(...)` 确认当前选中的自制曲目与专辑文件夹。
2. 若为原版曲目，清理选择状态与待处理的 `SXGTData` 后返回。
3. 若为自制曲目，更新 `CustomTrackHelper.SetSelectedTrack(...)`，并调用 `TextHook.LoadAndInjectBmsForTrack(...)` 重新加载游玩前 BMS。
4. 重置 BGA/BGM 替换标志，调用 `BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)`。
5. 执行 `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`，由 `CustomChartInjector` 按自定义音符数更新 `totalNotes` 与 `totalNoteWithTicks`。

### BGA / BGM 替换与同步

- **BGA**：`BgaFileResolver` 选择 `*.mp4`，`BgaVideoPlayerFinder` 查找 `VideoPlayer` 并以 `VideoSource.Url` + `file://...` 播放。
- **BGM**：`BgmFileResolver` 按 `ogg → mp3 → wav` 顺序选择音频，`BgmAudioSourceFinder` 查找 `AudioSource`，通过 `UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)` 协程异步加载并播放。
- **同步**：在 `Main.OnUpdate()` 中由 `BGABGMSyncHook.CheckAndSync()` 执行 Soft Sync（调节 `playbackSpeed`）与 Hard Sync（强制跳转 `time`）。

## 文本 Hook、场景检测与 Steam 更新锁定

- **`TextHook.cs`**：Hook `UnityEngine.UI.Text` / `TMPro.TextMeshProUGUI` 的 `text` setter，在 Play/Loading 场景检测到 `"커스텀 차트"` 时自动注入 BMS。
- **`SceneDetector/`**：订阅 `SceneManager.sceneLoaded` 并配合周期检查，进入 `MusicSelect` 时触发 `MusicSelectAnalyzer.AnalyzeMusicSelectScene()`。
- **`SteamManifestLock.cs`**：为 `steamapps\appmanifest_1802720.acf` 添加 `FileAttributes.ReadOnly` 属性以阻止 Steam 自动更新。

## `TrackData`、缩略图与试听注入

- **`TrackDataAnalyzer.cs` 系列**：克隆首个 `TrackData`，应用 `TrackInfoParser.ParseTrackInfo()` 解析的标题、曲师与难度并加入 `trackDatas`。写入 `DisplayName` 仅对实例字段 `DisplayName` 使用 `GetField` + `SetValue`（读取时优先字段，缺失再尝试同名属性）。
- **`txt` 文件格式**：
  ```text
  제목: <曲目标题>
  아티스트: <曲师名称>
  난이도: 1,2,3
  ```
- **缩略图**：`ManagerMusicSelectHook.Thumbnail.cs` 通过 `ThumbnailLoader` 加载 `thumb.png`/`thumbnail.png`/`jacket.png` 等并应用到路径包含 `"Fullsize Jacket"` 的 `"Jacket Image"` 组件。
- **试听**：`ManagerMusicSelectHook.Demo.*` / `.Preview.*` 异步加载并播放 `demo.*` 与 `music.*`。
- **暂停界面**：`PauseMethodHelper.cs` 在 `ManagerPlay.PauseGame()` Postfix 中为 `RG_PS_Pause.jacketImage` 与 `"Eyecatch Image"` 应用自定义缩略图。

---

## 程序集特性与 DLL 引用

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

- **MelonLoader**：`{游戏安装文件夹}\MelonLoader\net35\MelonLoader.dll`、`0Harmony.dll`
- **Unity DLL**：`{游戏安装文件夹}\Sixtar Gate STARTRAIL_Data\Managed\` 下的 `UnityEngine*.dll`
- **项目文件**：`sxtg2-mod/sxtg2.csproj`

---

## 相关文档

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md)：游戏逻辑分析与音符生成过程
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md)：BMS 文件解析详情
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md)：综合参考文档
