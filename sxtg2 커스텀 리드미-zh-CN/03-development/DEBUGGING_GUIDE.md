[한국어](../../sxtg2%20커스텀%20리드미/03-development/DEBUGGING_GUIDE.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/DEBUGGING_GUIDE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/DEBUGGING_GUIDE.md) · [简体中文](DEBUGGING_GUIDE.md)

> 本文档为韩语原版的翻译。

# 🐛 调试指南

**`sxtg2` 模组调试方法与工具**

---

## MelonLoader 日志

### 日志位置

```text
游戏文件夹/MelonLoader/Latest.log
```

### 日志级别

```csharp
MelonLogger.Msg("普通消息");
MelonLogger.Warning("警告消息");
MelonLogger.Error("错误消息");
```

### 日志过滤

```bash
# Windows PowerShell
Get-Content "MelonLoader/Latest.log" | Select-String "sxtg2"

# CMD
findstr "sxtg2" MelonLoader\Latest.log
```

---

## Visual Studio 调试器

### 1. 项目配置

```xml
<!-- sxtg2.csproj -->
<PropertyGroup>
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
</PropertyGroup>
```

### 2. 附加调试器

```text
1. 打开 Visual Studio
2. 调试 -> 附加到进程
3. 选择 "Sixtar Gate STARTRAIL.exe"
4. 附加
```

### 3. 设置断点

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    // 在此处设置断点
    if (_parsedBmsNotes == null)
        return;
    
    // 调试器将在此停下
    var laneData = GetLaneData(sxgtData);
}
```

---

## 常见问题调试

### 模组未加载

```csharp
// 在 Main.cs 添加日志
public override void OnInitializeMelon()
{
    MelonLogger.Msg("=== sxtg2 初始化开始 ===");
    
    try
    {
        // 初始化代码
        MelonLogger.Msg("初始化完成");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"初始化失败: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
    }
}
```

### BMS 文件未被识别

```csharp
public static void ScanAndParseBmsFiles()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    MelonLogger.Msg($"hwa 文件夹路径: {hwaPath}");
    MelonLogger.Msg($"文件夹存在: {Directory.Exists(hwaPath)}");
    
    if (!Directory.Exists(hwaPath))
    {
        MelonLogger.Warning("不存在 hwa 文件夹");
        return;
    }
    
    var bmsFiles = Directory.GetFiles(hwaPath, "*.bms", SearchOption.AllDirectories);
    MelonLogger.Msg($"找到 BMS 文件: {bmsFiles.Length} 个");
    
    foreach (var file in bmsFiles)
    {
        MelonLogger.Msg($"  - {Path.GetFileName(file)}");
    }
}
```

### 音符未注入

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    MelonLogger.Msg("=== 音符注入开始 ===");
    
    if (_parsedBmsNotes == null)
    {
        MelonLogger.Error("没有已解析的音符");
        return;
    }
    
    MelonLogger.Msg($"待注入音符: {_parsedBmsNotes.Count} 颗");
    
    var laneData = GetLaneData(sxgtData);
    if (laneData == null)
    {
        MelonLogger.Error("未找到 laneData");
        return;
    }
    
    MelonLogger.Msg("成功访问 laneData");
    
    // 按轨道注入
    foreach (var kvp in notesByLane)
    {
        MelonLogger.Msg($"轨道 {kvp.Key}: 注入 {kvp.Value.Count} 颗音符");
    }
    
    MelonLogger.Msg("=== 音符注入完成 ===");
}
```

---

## 类型调试

```csharp
public static void DebugTypeInfo(object obj)
{
    var type = obj.GetType();
    
    MelonLogger.Msg($"=== Type: {type.FullName} ===");
    
    // 字段
    MelonLogger.Msg("Fields:");
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        var value = field.GetValue(obj);
        MelonLogger.Msg($"  {field.Name} = {value}");
    }
    
    // 属性
    MelonLogger.Msg("Properties:");
    foreach (var prop in type.GetProperties())
    {
        try
        {
            var value = prop.GetValue(obj);
            MelonLogger.Msg($"  {prop.Name} = {value}");
        }
        catch
        {
            MelonLogger.Msg($"  {prop.Name} = (不可访问)");
        }
    }
}
```

---

## 性能分析

```csharp
public class Profiler
{
    private static Dictionary<string, Stopwatch> _timers = new Dictionary<string, Stopwatch>();
    
    public static void Start(string name)
    {
        if (!_timers.ContainsKey(name))
            _timers[name] = new Stopwatch();
        
        _timers[name].Restart();
    }
    
    public static void Stop(string name)
    {
        if (_timers.ContainsKey(name))
        {
            _timers[name].Stop();
            MelonLogger.Msg($"[Profiler] {name}: {_timers[name].ElapsedMilliseconds}ms");
        }
    }
}

// 使用示例
Profiler.Start("BMS 解析");
var notes = BmsParser.ParseBmsFile(path);
Profiler.Stop("BMS 解析");
```

---

## 内存调试

```csharp
public static void LogMemoryUsage()
{
    var totalMemory = GC.GetTotalMemory(false);
    var mb = totalMemory / (1024.0 * 1024.0);
    
    MelonLogger.Msg($"内存占用: {mb:F2} MB");
}
```

---

## Unity 对象调试

```csharp
public static void DebugGameObject(GameObject obj)
{
    MelonLogger.Msg($"=== GameObject: {obj.name} ===");
    MelonLogger.Msg($"Active: {obj.activeSelf}");
    MelonLogger.Msg($"Layer: {obj.layer}");
    MelonLogger.Msg($"Tag: {obj.tag}");
    
    // 组件
    MelonLogger.Msg("Components:");
    foreach (var component in obj.GetComponents<Component>())
    {
        MelonLogger.Msg($"  - {component.GetType().Name}");
    }
    
    // 子对象
    MelonLogger.Msg($"Children: {obj.transform.childCount}");
    for (int i = 0; i < obj.transform.childCount; i++)
    {
        var child = obj.transform.GetChild(i);
        MelonLogger.Msg($"  - {child.name}");
    }
}
```

---

## 场景调试

```csharp
public static void DebugCurrentScene()
{
    var scene = SceneManager.GetActiveScene();
    
    MelonLogger.Msg($"=== Scene: {scene.name} ===");
    MelonLogger.Msg($"Path: {scene.path}");
    MelonLogger.Msg($"BuildIndex: {scene.buildIndex}");
    MelonLogger.Msg($"IsLoaded: {scene.isLoaded}");
    
    // 根对象
    var rootObjects = scene.GetRootGameObjects();
    MelonLogger.Msg($"Root Objects: {rootObjects.Length}");
    
    foreach (var obj in rootObjects)
    {
        MelonLogger.Msg($"  - {obj.name}");
    }
}
```

---

## 条件日志

```csharp
#if DEBUG
    MelonLogger.Msg("仅在 Debug 模式输出");
#endif

// 或者
private const bool VERBOSE_LOGGING = true;

if (VERBOSE_LOGGING)
{
    MelonLogger.Msg("详细日志");
}
```

---

## 堆栈跟踪

```csharp
public static void LogStackTrace()
{
    var stackTrace = new StackTrace(true);
    
    MelonLogger.Msg("=== Stack Trace ===");
    for (int i = 0; i < stackTrace.FrameCount; i++)
    {
        var frame = stackTrace.GetFrame(i);
        var method = frame.GetMethod();
        var fileName = frame.GetFileName();
        var lineNumber = frame.GetFileLineNumber();
        
        MelonLogger.Msg($"{i}: {method.DeclaringType}.{method.Name}");
        if (fileName != null)
            MelonLogger.Msg($"   at {fileName}:{lineNumber}");
    }
}
```

---

## 使用 dnSpy

### 1. 下载 dnSpy
```text
https://github.com/dnSpy/dnSpy/releases
```

### 2. 打开游戏程序集
```text
文件 -> 打开 -> Assembly-CSharp.dll
(游戏文件夹/Sixtar Gate STARTRAIL_Data/Managed/)
```

### 3. 搜索类型
```text
Ctrl+Shift+K -> 输入类型名
例如: "SXGTData", "ManagerPlay"
```

### 4. 查看反编译代码
```csharp
// 可直接查看游戏实际代码
public class SXGTData
{
    public Dictionary<int, List<Note>> laneData;
    // ...
}
```

---

## 常见错误模式

### `NullReferenceException`
```csharp
// 错误示例
var note = notes[0];
note.Time = 1.0f; // notes 为 null 时报错

// 正确示例
if (notes != null && notes.Count > 0)
{
    var note = notes[0];
    note.Time = 1.0f;
}
```

### `InvalidCastException`
```csharp
// 错误示例
var shortNote = (ShortNote)note; // note 为 HoldNote 时报错

// 正确示例
if (note is ShortNote shortNote)
{
    // 使用 shortNote
}
```

### `ReflectionTypeLoadException`
```csharp
// 安全的类型加载
try
{
    var types = assembly.GetTypes();
}
catch (ReflectionTypeLoadException ex)
{
    MelonLogger.Warning($"部分类型加载失败: {ex.LoaderExceptions.Length} 个");
    var loadedTypes = ex.Types.Where(t => t != null);
    // 使用 loadedTypes
}
```
