[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/GAME_LOGIC.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/GAME_LOGIC.md) · [简体中文](GAME_LOGIC.md)

> 本文档为韩语原版的翻译。

# 游戏逻辑分析

本文档对 **Sixtar Gate: STARTRAIL** 游戏的实际逻辑进行分析，详细说明真实的游戏类型结构、音符生成过程、类型提取方式与执行时机等。

## 目录

1. [游戏类型结构](#游戏类型结构)
2. [`laneData` 结构](#lanedata-结构)
3. [音符生成过程](#音符生成过程)
4. [类型提取过程](#类型提取过程)
5. [执行时机](#执行时机)
6. [主要方法调用顺序](#主要方法调用顺序)

---

## 游戏类型结构

### `Note` 类型继承体系

游戏采用如下音符类型继承结构：

```text
RhythmGame.Note (base 类)
├── RhythmGame.ShortNote (普通音符)
└── RhythmGame.HoldNote (长条音符)
```

### `ShortNote` 类

**用途**：普通音符（BMS 值 01）

**主要字段**：
- `timing` (`float`)：音符时间（秒）
- `nType` (`NoteType`)：`SHORT`
- `nColor` (`NoteColor`)：`BLUE` 或 `RED`  
  - **代码规则**：轨道 4, 5 → `RED`，其余 → `BLUE`
- `targetLane` (`int`)：轨道编号 (0-9)
- `referObject` (`GameObject`)：引用游戏对象
- `luckyScore` (`int`)：幸运分数
- `nAction` (`NoteAction`)：音符动作

**构造函数**：
- `ShortNote(float timing, int targetLane)`：基础构造函数
- 构造后设置 `nType`、`nColor` 字段

### `HoldNote` 类

**用途**：长条音符（BMS 值 02-03、04-05）

**主要字段**：
- `timing` (`float`)：音符时间（秒）
- `nType` (`NoteType`)：`HOLD`
- `nColor` (`NoteColor`)：`BLUE`、`RED` 或 `OPEN`  
  - **代码规则**：
    - OPEN/CLOSE（轨道 9）→ `OPEN`
    - 轨道 4, 5 → `RED`
    - 其余 → `BLUE`
- `targetLane` (`int`)：轨道编号 (0-9)
- `duration` (`float`)：长条持续时间（秒） ⭐ **重要**
- `tickTime` (`float[]`)：tick 时间数组 ⭐ **重要**
- `tickLength` (`int`)：tick 数量
- `tickJudge` (`bool[]`)：tick 判定数组
- `isFinished` (`bool`)：是否完成
- `isHeadJudged` (`bool`)：头部是否已判定
- `elapsedTick` (`int`)：已经过的 tick 数
- `referObject` (`GameObject`)：引用游戏对象
- `luckyScore` (`int`)：幸运分数
- `nAction` (`NoteAction`)：音符动作

**构造函数选项**：
1. `HoldNote(float timing, int targetLane)` + 字段赋值
2. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float duration)`
3. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float[] tickTime)`

**重要**：创建长条音符时，**必须向构造函数传入 `duration` 或 `tickTime`**！

---

## `laneData` 结构

### 类型定义

```csharp
laneData: Dictionary<int, List<RhythmGame.Note>>
```

- **键**：轨道编号 (0-9)
- **值**：该轨道的音符列表
- **泛型类型**：`List<Note>`（base 类型）

### 类型兼容性

**重要**：可以向 `List<Note>` 添加派生类型（`ShortNote`、`HoldNote`）！

```csharp
// 可行：派生类型自动向上转型为 base 类型
List<Note> noteList = ...;
noteList.Add(new ShortNote(...));  // ✅ 可行
noteList.Add(new HoldNote(...));    // ✅ 可行
```

### 检查实际运行时类型

要在 `laneData` 中查看实际音符类型：

```csharp
var noteList = laneData[0];  // List<Note>
var firstNote = noteList[0];
var actualType = firstNote.GetType();  // 实际类型：ShortNote 或 HoldNote
```

---

## 音符生成过程

### 生成 `ShortNote`

**第 1 步：调用构造函数**
```csharp
var note = new ShortNote(timing, targetLane);
```

**第 2 步：设置字段**
```csharp
note.nType = NoteType.SHORT;
note.nColor = NoteColor.BLUE;  // 或 RED
```

**参考（代码颜色规则）：**
- 轨道 4, 5 → `RED`
- 轨道 9（OPEN/CLOSE）→ `OPEN`（`HoldNote`）
- 其余 → `BLUE`

**第 3 步：添加到 `laneData`**
```csharp
laneData[lane].Add(note);
```

### 生成 `HoldNote`

**方法 1：向构造函数传入 `duration`（推荐）**
```csharp
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, duration);
// tickTime 会在构造函数内部自动生成
```

**方法 2：向构造函数传入 `tickTime`**
```csharp
var tickTimeArray = GenerateTickTimeArray(timing, duration);
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, tickTimeArray);
```

**方法 3：基础构造函数 + 字段赋值**
```csharp
var note = new HoldNote(timing, targetLane);
note.nType = NoteType.HOLD;
note.nColor = NoteColor.BLUE;
note.duration = duration;
note.tickTime = GenerateTickTimeArray(timing, duration);
note.tickLength = note.tickTime.Length;
note.tickJudge = new bool[note.tickLength];
note.isFinished = false;
note.isHeadJudged = false;
note.elapsedTick = 0;
```

### 生成 `tickTime` 数组

**规则**：
- 首个 tick 起点：`timing + 0.188秒`
- tick 间隔：`0.094秒`
- 最后一个 tick：早于 `timing + duration`

**示例**：
```text
timing = 91.500秒
duration = 1.500秒

首个 tick：91.688秒 (91.500 + 0.188)
tick 间隔：0.094秒
ticks：91.688, 91.782, 91.876, ..., 92.813
末个 tick：92.813秒 (早于 91.500 + 1.500 = 93.000)
```

---

## 类型提取过程

### 从 `laneData` 提取实际类型

**第 1 步：在 `SXGTData` 构造函数调用时访问**
```csharp
// Hook SXGTData 构造函数
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    var laneData = __instance.laneData;
    // 此时 laneData 中包含原版音符
}
```

**第 2 步：检查各轨道中的音符**
```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = laneData[lane];
    for (int i = 0; i < noteList.Count; i++)
    {
        var note = noteList[i];
        var actualType = note.GetType();  // 提取实际类型
        
        // 按类型保存
        if (actualType.Name.Contains("ShortNote"))
        {
            _shortNoteType = actualType;
        }
        else if (actualType.Name.Contains("HoldNote"))
        {
            _holdNoteType = actualType;
        }
    }
}
```

**第 3 步：按类型查找构造函数**
```csharp
// ShortNote 构造函数
var shortNoteConstructors = _shortNoteType.GetConstructors();

// HoldNote 构造函数
var holdNoteConstructors = _holdNoteType.GetConstructors();
```

### 按类型创建音符

**普通音符 (`Normal`) → `ShortNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

**长条音符 (`Long`, `Open`) → `HoldNote`**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

---

## 执行时机

### BMS 文件注入时机

**✅ 正确时机：在游玩加载场景检测到 `"커스텀 차트"` 文本时**
```csharp
// 在 TextHook.TextSetterPrefix 中自动检测
private static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    // 仅在 Play/Loading 场景处理
    if (currentScene.Contains("Play") || currentScene.Contains("Loading"))
    {
        if (__0.Contains("커스텀 차트"))
        {
            // 按 Track ID 查找并注入 BMS 文件
            LoadAndInjectBmsForTrack(trackId);
        }
    }
}
```

**防止重复注入（基于代码）：**
- `TextHook` 拥有 `_bmsInjected` 标志，即使同一场景多次设置 `"커스텀 차트"` 文本，也会将 **BMS 解析/设置限制为 1 次**。
- 该标志由 `SceneDetector` 在场景切换时通过 `TextHook.ResetInjectionFlag()` 重置。

### 原版音符移除时机

**❌ 错误时机：紧跟 `SXGTData` 构造函数之后**
```csharp
// 问题：音符尚未完全初始化
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    ClearAllNotes(__instance);  // ❌ 太早了！
}
```

**✅ 正确时机：调用 `ManagerPlayHook` 方法时**
```csharp
// 调用 ManagerPlayHook.set_bms 时
private static void SetBmsPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正确时机
}

// 调用 ManagerPlayHook.FetchBMSToModules 时
private static void FetchBMSToModulesPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正确时机
}

// 调用 ManagerPlayHook.GetPatternFromDir 时
private static void GetPatternFromDirPostfix()
{
    SXGTDataHook.ProcessPendingNoteRemovalAndInjection();  // ✅ 正确时机
}
```

### 缩略图与试听注入时机

**✅ 正确时机：MusicSelect 场景中曲目选择发生变化时**
```csharp
// ManagerMusicSelectHook.ChangeTrackCursorPostfix
private static void ChangeTrackCursorPostfix(object __instance, int delta)
{
    // 若为自制曲目，则注入缩略图和 demo.ogg
    InjectThumbnailAndDemo(__instance);
}
```

### 执行顺序

```text
1. 调用 SXGTData 构造函数
   └─ SXGTDataHook.SXGTDataConstructorPostfix
      └─ 仅保存实例（不移除）

2. 调用 ManagerPlay.set_bms
   └─ ManagerPlayHook.SetBmsPostfix
      ├─ （若为自制曲目）通过 TextHook.LoadAndInjectBmsForTrack(...) 重新查找/解析 BMS
      ├─ 通过 BGAPlayerHook / BGMPlayerHook 尝试 1 次媒体替换
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ 移除原版音符 (ClearAllNotes) + 缓存类型/构造函数
         ├─ 注入自定义谱面 (InjectBmsNotesToLaneData)
         └─ 更新 totalNotes / totalNoteWithTicks
```

---

## 主要方法调用顺序

### MusicSelect 场景 → 曲目注入

```text
1. MusicSelect 场景加载
   ↓
2. SceneDetector.OnSceneLoaded（检测场景切换）
   └─ MusicSelectAnalyzer.AnalyzeMusicSelectScene（短延迟）
      ├─ 查找 ManagerMusicSelect 实例
      ├─ 从 trackDatas 列表复制首个 TrackData
      ├─ TrackInfoParser.ParseTrackInfo()（解析 txt 文件）
      │  ├─ 解析标题
      │  ├─ 解析曲师
      │  └─ 解析难度
      ├─ 设置 TrackData 字段
      │  ├─ 设置 DisplayName（对实例字段 `DisplayName` 调用 SetValue，`TrackDataAnalyzer.Inject`）
      │  ├─ 设置 Artist
      │  └─ 设置 Level / Level_LITE 数组
      └─ 加入 trackDatas 列表
   ↓
3. 曲目选择变化 (ManagerMusicSelectHook.ChangeTrackCursorPostfix)
   ├─ 确认当前所选曲目信息
   └─ 若为自制曲目则注入缩略图
   ↓
4. 调用 PlayPreview（游戏内部）
   └─ ManagerMusicSelectHook.PlayPreviewPrefix（Hook）
      ├─ 确认自制曲目
      ├─ 拦截原版 preview 播放 (return false)
      └─ 播放自定义音乐
         ├─ 查找 BGM 源并静音
         ├─ 在专辑文件夹查找音频文件
         │  ├─ 第 1 优先级：demo.ogg, demo.mp3, demo.wav
         │  └─ 第 2 优先级：music.ogg, music.mp3, music.wav
         └─ 通过协程异步加载并播放
```

### 游戏开始 → 音符生成

```text
4. PlayLoading 场景
   ↓
5. TextHook.TextSetterPrefix（检测文本设置）
   └─ 检测到 `"커스텀 차트"` 文本时
      ├─ 获取 ManagerMusicSelect.currentSelectedTrack.ID
      ├─ 在 hwa 文件夹查找 BMS 文件（基于 Track ID）
      ├─ 调用 BmsParser.ParseBmsFile()
      └─ 设置 CustomChartInjector.SetParsedBmsNotes()
   ↓
6. ManagerPlay.FetchBMSToModules() 或 GetPatternFromDir()
   ↓
7. SXGTReader.ReadBMSFile()
   ↓
8. 调用 SXGTData 构造函数
   ├─ 初始化 laneData
   ├─ 添加原版音符
   └─ SXGTDataHook.SXGTDataConstructorPostfix（Hook）
      └─ 保存实例（不移除）
   ↓
9. ManagerPlay.set_bms(SXGTData)
   └─ ManagerPlayHook.SetBmsPostfix（Hook）
      └─ SXGTDataHook.ProcessPendingNoteRemovalAndInjection
         ├─ 移除原版音符
         │  ├─ 从 laneData 提取实际类型
         │  └─ 保存 ShortNote/HoldNote 类型
         └─ 注入自定义谱面
            ├─ 按类型创建音符
            │  ├─ ShortNote：使用 GetShortNoteType()
            │  └─ HoldNote：使用 GetHoldNoteType()
            └─ 添加至 laneData
```

### 音符创建详细过程

```text
CreateGameNote(parsedNote, noteDataType)
├─ 检查音符类型 (Normal vs Long/Open)
├─ 选择类型
│  ├─ Normal -> ShortNote 类型
│  └─ Long/Open -> HoldNote 类型
├─ 查找构造函数
│  ├─ 长条音符：优先接收 duration/tickTime 的构造函数
│  └─ 普通音符：基础构造函数
├─ 调用构造函数
│  ├─ ShortNote: (timing, targetLane)
│  └─ HoldNote: (timing, nType, nColor, targetLane, duration) 或 (timing, targetLane)
├─ 设置字段
│  ├─ nType, nColor
│  └─ 长条音符：duration, tickTime, tickLength, tickJudge 等
└─ 返回
```

---

## 核心要点摘要

### 1. 类型结构
- **base 类型**：`RhythmGame.Note`
- **派生类型**：`RhythmGame.ShortNote`、`RhythmGame.HoldNote`
- **`laneData`**：`Dictionary<int, List<Note>>`（使用 base 类型）

### 2. 类型提取
- **时机**：`SXGTData` 构造函数调用后，原版音符移除前
- **方法**：通过 `note.GetType()` 确认实际类型
- **保存**：按类型保存在静态变量中

### 3. 音符创建
- **普通音符**：使用 `ShortNote` 类型
- **长条音符**：使用 `HoldNote` 类型
- **构造函数**：长条音符需向构造函数传入 `duration` 或 `tickTime`

### 3-1. 音符颜色规则（基于代码）
- 轨道 9（OPEN/CLOSE）→ `OPEN`
- 轨道 4, 5 → `RED`
- 其余 → `BLUE`

### 4. 执行时机
- **移除原版音符**：调用 `ManagerPlayHook` 方法时
- **注入自定义谱面**：移除原版音符之后立即执行

### 4-1. 分数/结束判定值更新（基于当前代码）
- `CustomChartInjector` 统计注入的音符数。
- 更新 `SXGTData.totalNotes` 和 `totalNoteWithTicks`。
- 不使用直接修改 `MaxScore`、`targetBestScore` 的修正。

> 注：`NumberInterpolatorHook` 在当前代码中已停用。

### 5. `tickTime` 生成规则
- 首个 tick：`timing + 0.188秒`
- 间隔：`0.094秒`
- 末个 tick：早于 `timing + duration`

### 6. BGA/BGM 同步（基于当前代码）
- 替换后，`BGABGMSyncHook` 以较短的内部周期检测 BGA/BGM 时间差，并根据误差范围应用 Soft Sync（速度调节）或 Hard Sync（强制跳转）。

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
- **MelonLoader.dll**：MelonLoader 框架
  - 路径：`{游戏安装文件夹}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**：Harmony 补丁库
  - 路径：`{游戏安装文件夹}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine 相关
所有 Unity DLL 均位于 `{游戏安装文件夹}\Sixtar Gate STARTRAIL_Data\Managed\` 路径下：

- **UnityEngine.dll**：Unity 引擎核心
- **UnityEngine.CoreModule.dll**：Unity 核心模块
- **UnityEngine.AudioModule.dll**：音频模块
- **UnityEngine.VideoModule.dll**：视频模块
- **UnityEngine.UnityWebRequestModule.dll**：Web 请求模块
- **UnityEngine.UnityWebRequestAudioModule.dll**：音频 Web 请求模块
- **UnityEngine.UnityWebRequestTextureModule.dll**：纹理 Web 请求模块
- **UnityEngine.InputLegacyModule.dll**：输入模块
- **UnityEngine.ImageConversionModule.dll**：图像转换模块
- **UnityEngine.UI.dll**：Unity UI 模块

**项目文件引用**：`sxtg2-mod/sxtg2.csproj`

---

## 相关文档

- [BMS_PARSING.md](BMS_PARSING.md)：BMS 文件解析详情
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md)：实现细节与 Hook 过程
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md)：综合参考文档
