# 实现细节 (Part 2)

> [返回主文档](IMPLEMENTATION.md)

## BGA/BGM 替换实现

### 游玩启动编排

**位置：** `CustomPlayStartupFlow.cs`

`ManagerPlayHook.PlayStart.cs` 的 `OnPlaySceneStart(...)` 不再直接冗长地处理自定义游玩启动流程，而是委托给 `CustomPlayStartupFlow.Run(managerPlayInstance, sourceMethodName)`。

**过程：**
1. 通过 `CustomPlayContext.TryResolveCurrentCustomTrack(...)` 确定当前选中的自制曲目与专辑文件夹。
2. 若为普通曲目，则清理选中状态与待处理的 `SXGTData` 后返回。
3. 若为自制曲目，则通过 `CustomTrackHelper.SetSelectedTrack(...)` 更新当前曲目状态。
4. 通过 `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)` 在游玩前重新加载 BMS。
5. 重置 BGA/BGM 替换标志，若存在 `ManagerPlay.bgm` 字段则传递给 `BGMPlayerHook`。
6. 调用 `BGAPlayerHook.ReplacePlaySceneBGA(albumFolder)` / `BGMPlayerHook.ReplacePlaySceneBGM(albumFolder)`。
7. 执行 `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`。在此过程中，`CustomChartInjector` 根据自定义音符数量更新 `totalNotes` 与 `totalNoteWithTicks`。

### BGA 替换

**位置：** `BGAPlayerHook.cs`

**过程：**
1. 初始化时通过 `InitialMediaFileScanner.FindFirstBga(...)` 扫描 hwa 根目录的首个 BGA。
2. 在游玩启动流程 (`CustomPlayStartupFlow`) 中调用 `ResetReplacementFlag()` 重置状态。
3. 通过 `BgaFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` 选择当前自制专辑文件夹的 `*.mp4`。
4. 通过 `BgaVideoPlayerFinder.Find()` 查找替换目标 `VideoPlayer`，并设置以下值：
   - `videoPlayer.url = "file://..."`  
   - `videoPlayer.source = VideoSource.Url`  
   - `videoPlayer.clip = null` (使用 URL 流式播放)
5. 替换成功后设置内部标志以防止重复替换。

**同步（重要）：**
- 替换之后，在 `Main.OnUpdate()` 中 `BGABGMSyncHook.CheckAndSync()` 会以**较短的内部间隔（基准值）**对比 BGA/BGM 播放时间。
- **误差校正逻辑 (Soft/Hard Sync)**：
  - **小~中等误差区间**：使用调节 `playbackSpeed` 平滑对齐的 **Soft Sync**（防止画面跳帧）。
  - **大误差区间**：使用强制跳转 `time` 的 **Hard Sync**（即时同步）。

### BGM 替换

**位置：** `BGMPlayerHook.cs`

**过程：**
1. 初始化时通过 `InitialMediaFileScanner.FindFirstBgm(...)` 扫描 hwa 根目录的首个 BGM。
2. 在游玩启动流程 (`CustomPlayStartupFlow`) 中通过 `ResetReplacementFlag()` 重置状态。
3. 通过 `BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false)` 选择当前自制专辑文件夹的音频文件。
   - 优先级：`*.ogg` → `*.mp3` → `*.wav`
4. 通过 `BgmAudioSourceFinder.Find(_managerPlayBGM)` 选择目标 `AudioSource`。
   - 尽可能优先使用 `ManagerPlay` 的 `bgm` 字段
   - 若无则在场景内搜索 `AudioSource`（优先播放中/持有剪辑）
5. 通过 `BGMPlayerHook.Playback.cs` 的协程执行异步加载与替换。
   - 使用 `UnityWebRequest` + `DownloadHandlerAudioClip(streamAudio=true)` 流式加载
   - 成功后替换 `audioSource.clip`、`loop=true`、`Play()`
6. 加载期间通过 `_isLoading` 标志防止重复替换。

## 文本 Hook 实现

### 文本设置检测

**位置：** `TextHook.cs`

**过程：**
1. 初始化时 Hook `UnityEngine.UI.Text` 与 `TMPro.TextMeshProUGUI` 的 `text` 属性 setter
2. 设置文本时检查当前场景
3. 仅在游玩加载场景处理（场景名包含 "Play" 或 "Loading"）
4. 检测“커스텀 차트”文本
5. 通过 `FindCurrentTrackId()` 获取当前选中的 Track ID
   - 查找 `ManagerMusicSelect` 实例
   - 从 `currentSelectedTrack` 属性/字段获取 TrackData
   - 获取 TrackData 的 `ID` 字段/属性
6. 调用 `LoadAndInjectBmsForTrack()`
   - 基于 DisplayName 查找专辑文件夹
   - 查找 BMS 文件（专辑文件夹优先，基于 Track ID）
   - 调用 `BmsParser.ParseBmsFile()`
   - 设置 `CustomChartInjector.SetParsedBmsNotes()`

**代码示例：**
```csharp
public static bool TextSetterPrefix(ref object __instance, ref string __0)
{
    string currentScene = SceneManager.GetActiveScene().name;
    bool isPlayLoadingScene = currentScene.Contains("Play") || 
                             currentScene.Contains("Loading");
    
    if (isPlayLoadingScene && __0.Contains("커스텀 차트"))
    {
        string trackId = FindCurrentTrackId();
        LoadAndInjectBmsForTrack(trackId);
    }
    
    return true;
}
```

## 场景检测实现

### 场景变更检测

**位置：** `sxtg2-mod/Features/SceneDetector/`

**过程：**
1. 初始化时订阅 `SceneManager.sceneLoaded` 事件
2. 场景加载时调用 `OnSceneLoaded()`
3. 检测到 MusicSelect 场景时调用 `MusicSelectAnalyzer.AnalyzeMusicSelectScene()`（短延迟）
4. 周期性检查场景（短间隔，防止事件未触发）

**代码示例：**
```csharp
private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
{
    _currentSceneName = scene.name;
    
    if (scene.name.Contains("MusicSelect"))
    {
        _musicSelectAnalysisDelay = SceneDetectionDefaults.AnalysisDelaySeconds; // 基准延迟后分析
    }
}
```

## Steam 更新阻止实现

### Steam 清单锁定

**位置：** `SteamManifestLock.cs`

**目的：**
- 防止 Steam 自动更新游戏
- 游戏版本变更可能导致模组兼容性问题，因此阻止更新

**过程：**
1. 从游戏安装路径查找 `steamapps` 文件夹
   - 确认 `Application.dataPath` 的上级文件夹是否为 `common` 文件夹
   - `common` 文件夹的上级文件夹即为 `steamapps` 文件夹
2. 构造 Steam 清单文件路径
   - 文件名：`appmanifest_1802720.acf` (App ID: 1802720)
   - 路径：`{steamapps 文件夹}\appmanifest_1802720.acf`
3. 将文件属性设为只读
   - 仅在文件存在时处理
   - 若已为只读则仅输出日志
   - 若非只读则添加 `FileAttributes.ReadOnly`

**代码示例：**
```csharp
public static void Lock()
{
    // 获取游戏安装路径
    string gamePath = Path.GetDirectoryName(Application.dataPath);
    
    // 查找 steamapps 文件夹
    DirectoryInfo commonDir = Directory.GetParent(gamePath);
    if (commonDir == null || commonDir.Name != "common") return;
    
    DirectoryInfo steamappsDir = commonDir.Parent;
    if (steamappsDir == null) return;
    
    string manifestPath = Path.Combine(steamappsDir.FullName, ManifestFileName);
    
    if (File.Exists(manifestPath))
    {
        FileAttributes attributes = File.GetAttributes(manifestPath);
        if ((attributes & FileAttributes.ReadOnly) != FileAttributes.ReadOnly)
        {
            File.SetAttributes(manifestPath, attributes | FileAttributes.ReadOnly);
            MelonLogger.Msg($"[SteamManifestLock] 已将清单文件锁定为只读: {manifestPath}");
        }
    }
}
```

**调用时机：**
- 在 `Main.OnInitializeMelon()` 初始化时机调用
- 在 TextHook 初始化之后、其他 Hook 初始化之前执行

**参考：**
- 将清单文件设为只读后，Steam 不会更新游戏
- 若需手动更新，必须在文件属性中取消只读

## TrackData 注入实现

### TrackData 复制与注入

**位置：** `TrackDataAnalyzer.cs` 系列

**过程：**
1. 在 MusicSelect 场景复制首个 TrackData
2. 使用基础构造函数创建新实例
3. 复制所有字段（包括数组、Dictionary）
4. 使用 `TrackInfoParser.ParseTrackInfo()` 解析 txt 文件
5. 设置 DisplayName、Artist、难度字段
6. 添加至 `trackDatas` 列表

**拆分的文件：**
- `TrackDataAnalyzer.AlbumFolders.cs`：专辑文件夹枚举与选择
- `TrackDataAnalyzer.TrackInfo.cs`：将 `track_info.txt` 解析结果应用到 TrackData
- `TrackDataAnalyzer.TrackList.cs`：反映到 TrackList/trackDatas
- `TrackDataAnalyzer.Difficulty.cs`：难度数组转换与设置
- `TrackDataAnalyzer.Inject.cs`：TrackData 克隆与注入流程

### TrackData.DisplayName (字段·读取)

- **注入(写入)：** `sxtg2-mod/Features/TrackDataAnalyzer.Inject.cs` 的 `ApplyTrackInfo()` 仅通过 `GetField` 查找实例**字段** `DisplayName` 并 `SetValue`，不使用属性 setter。已在 Sixtar Gate STARTRAIL 目标构建中运行时确认字段存在且可设置。
- **读取：** `ReflectionHelper.GetFirstMemberValueSafe` 等对每个候选名称（`DisplayName`, `displayName`, `Title`）**优先字段**，若无再尝试**同名属性 getter**。例如：`ManagerMusicSelectHook.Preview.cs` 的 `PlayPreviewPrefix` 同样优先字段、若无再属性。

**txt 文件格式：**
```
제목: 曲目标题
아티스트: 作曲者名称
난이도: 1,2,3
```

## 缩略图与试听注入实现

### 缩略图注入

**位置：** `ManagerMusicSelectHook.Thumbnail.cs`

**过程：**
1. 曲目选择变更时调用 `ChangeTrackCursorPostfix()`
2. 确认自制曲目 (`CustomTrackHelper.IsCustomTrack()`)
3. 调用 `ThumbnailLoader.LoadThumbnail()`
   - 优先搜索专辑文件夹
   - 文件名模式：`thumb.png`, `thumbnail.png`, `jacket.png`, `{trackId}_thumb.png` 等
   - 通过 `Texture2D.LoadImage()` 加载图片
   - 通过 `Sprite.Create()` 创建 Sprite
4. 通过 `FindFullsizeJacketImages()` 查找目标图片
   - 在名为 "Jacket Image" 的图片中
   - 仅选择路径包含 "Fullsize Jacket" 的组件
5. 通过 `ApplyThumbnailToImages()` 设置缩略图
   - `targetImage.sprite = sprite`（不调整大小，保持原始尺寸）

### 试听音乐注入

**位置：** `ManagerMusicSelectHook.Demo.cs` 系列

**过程：**
1. `ManagerMusicSelectHook.Demo.FileResolver.cs` 在自制专辑文件夹中查找 `demo.*` 文件。
2. `ManagerMusicSelectHook.Demo.AudioSource.cs` 查找播放目标 `AudioSource`。
3. `ManagerMusicSelectHook.Demo.cs` 通过协程加载文件并执行 `AudioSource.clip` 设置与播放。
4. preview 侧由 `ManagerMusicSelectHook.Preview.FileResolver.cs`、`.Preview.AudioSources.cs`、`.Preview.Audio.cs` 分别负责文件选择、AudioSource 搜索/静音、异步加载/播放。

---

## 主要代码位置

### 类型提取
- `SXGTDataHook.ClearAllNotes()`：从 laneData 提取实际类型
- `SXGTDataHook.GetShortNoteType()`：返回 ShortNote 类型
- `SXGTDataHook.GetHoldNoteType()`：返回 HoldNote 类型
- `SXGTDataHook.ExtractNoteDataTypeFromLaneData()`：从 laneData 提取 Note 类型

### 音符创建
- `CustomChartInjector.CreateGameNote()`：游戏音符创建高层流程
- `CustomChartInjector.NoteConstructors.cs`：Short/Hold 构造函数选择与调用
- `CustomChartInjector.NoteEnums.cs`：游戏 enum 类型/值缓存
- `CustomChartInjector.FindFieldCaseInsensitive()`：忽略大小写查找字段
- `CustomChartInjector.SetNoteField()`：设置字段
- `CustomChartInjector.GenerateTickTimeArray()`：生成 tickTime 数组

### Hook
- `SXGTDataHook.SXGTDataConstructorPostfix`：Hook SXGTData 构造函数
- `SXGTDataHook.ProcessPendingNoteRemovalAndInjection()`：执行原版音符移除与注入
- `ManagerPlayHook.SetBmsPostfix`：Hook set_bms 方法
- `ManagerPlayHook.FetchBMSToModulesPostfix`：Hook FetchBMSToModules 方法
- `ManagerPlayHook.GetPatternFromDirPostfix`：Hook GetPatternFromDir 方法

### 主要文件信息

- **SXGTDataHook.cs 系列** - 核心 Hook 文件
  - Hook SXGTData 构造函数
  - 触发自定义谱面注入
  - 类型提取由 `SXGTDataHook.NoteTypeExtraction.cs` 处理，音符数更新由 `CustomChartInjector` 处理

- **TrackDataAnalyzer.cs 系列**
  - TrackData 分析与注入
  - 多专辑支持
  - 难度字段设置

- **BGMPlayerHook.cs 系列**
  - BGM 文件查找与替换
  - 基于专辑文件夹的 BGM 搜索
  - 通过 UnityWebRequest 异步加载

- **PauseMethodHelper.cs 系列**
  - 在原版 `ManagerPlay.PauseGame()` Postfix 中为 `RG_PS_Pause.jacketImage` 设置自定义缩略图。
  - 不直接检测 ESC 或强制呼出暂停菜单。
    - 调用 `RG_PS_Pause.Show()` 显示暂停菜单
  - `SetEyecatchImage()`：设置 Eyecatch 图片
    - 在 ManagerPlay 中查找 TrackData（按 playTrack → trackData → bms 顺序）
    - 提取 Track ID 与 DisplayName
    - 查找名为 "Eyecatch Image" 的 Image 组件
    - 从专辑文件夹加载缩略图（使用 ThumbnailLoader，基于 DisplayName）
    - 若专辑文件夹未找到则在 hwa 根文件夹搜索
    - 为 Eyecatch Image 设置 sprite

- **ManagerMusicSelectHook.Preview.cs 系列**
  - 自制曲目 Preview 播放
  - demo/music 文件查找与播放

- **SteamManifestLock.cs**
  - 将 Steam 清单文件设为只读
  - 自动阻止游戏更新
  - 自动查找 steamapps 文件夹

---

## 程序集特性

模组使用以下程序集特性：

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**位置**: `sxtg2-mod/Main/` (入口: `Main.cs`)

## DLL 引用

项目引用以下 DLL：

### MelonLoader 相关
- **MelonLoader.dll**: MelonLoader 框架
  - 路径：`{游戏安装文件夹}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: Harmony 补丁库
  - 路径：`{游戏安装文件夹}\MelonLoader\net35\0Harmony.dll`

### Unity Engine 相关
- **UnityEngine.dll**: Unity 引擎核心
- **UnityEngine.CoreModule.dll**: Unity 核心模块
- **UnityEngine.AudioModule.dll**: 音频模块（用于 BGM 替换）
- **UnityEngine.VideoModule.dll**: 视频模块（用于 BGA 替换）
- **UnityEngine.UnityWebRequestModule.dll**: Web 请求模块
- **UnityEngine.UnityWebRequestAudioModule.dll**: 音频 Web 请求模块（用于 BGM 流式加载）
- **UnityEngine.UnityWebRequestTextureModule.dll**: 纹理 Web 请求模块（用于缩略图加载）
- **UnityEngine.InputLegacyModule.dll**: 输入模块（用于 ESC 键检测）
- **UnityEngine.ImageConversionModule.dll**: 图像转换模块（用于缩略图加载）
- **UnityEngine.UI.dll**: Unity UI 模块（用于文本 Hook）

**参考**: 所有 Unity DLL 均位于 `{游戏安装文件夹}\Sixtar Gate STARTRAIL_Data\Managed\` 路径下。

**项目文件**: `sxtg2-mod/sxtg2.csproj`

---

## 相关文档

- [GAME_LOGIC.md](../02-systems/GAME_LOGIC.md): 游戏逻辑分析与音符生成过程
- [BMS_PARSING.md](../02-systems/BMS_PARSING.md): BMS 文件解析详情
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): 综合参考文档
