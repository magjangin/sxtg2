# 游戏逻辑分析 (Part 2)

> [返回主文档](GAME_LOGIC.md)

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
