[한국어](../../sxtg2%20커스텀%20리드미/03-development/DEBUGGING_GUIDE.md) · [English](DEBUGGING_GUIDE.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/DEBUGGING_GUIDE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/DEBUGGING_GUIDE.md)

> This is a translation of the Korean document.

# 🐛 Debugging Guide

**Debugging methods and tools for the `sxtg2` mod**

---

## MelonLoader Logs

### Log Location

```text
GameFolder/MelonLoader/Latest.log
```

### Log Levels

```csharp
MelonLogger.Msg("Info message");
MelonLogger.Warning("Warning message");
MelonLogger.Error("Error message");
```

### Filtering Logs

```bash
# Windows PowerShell
Get-Content "MelonLoader/Latest.log" | Select-String "sxtg2"

# CMD
findstr "sxtg2" MelonLoader\Latest.log
```

---

## Visual Studio Debugger

### 1. Project Settings

```xml
<!-- sxtg2.csproj -->
<PropertyGroup>
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
</PropertyGroup>
```

### 2. Attach Debugger

```text
1. Open Visual Studio
2. Debug -> Attach to Process
3. Select "Sixtar Gate STARTRAIL.exe"
4. Attach
```

### 3. Set Breakpoints

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    // Set breakpoint here
    if (_parsedBmsNotes == null)
        return;
    
    // Debugger pauses here
    var laneData = GetLaneData(sxgtData);
}
```

---

## Debugging Common Issues

### Mod Not Loading

```csharp
// Add logs to Main.cs
public override void OnInitializeMelon()
{
    MelonLogger.Msg("=== sxtg2 Initialization Start ===");
    
    try
    {
        // Initialization code
        MelonLogger.Msg("Initialization complete");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"Initialization failed: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
    }
}
```

### BMS Files Not Recognized

```csharp
public static void ScanAndParseBmsFiles()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    MelonLogger.Msg($"hwa folder path: {hwaPath}");
    MelonLogger.Msg($"Folder exists: {Directory.Exists(hwaPath)}");
    
    if (!Directory.Exists(hwaPath))
    {
        MelonLogger.Warning("hwa folder does not exist");
        return;
    }
    
    var bmsFiles = Directory.GetFiles(hwaPath, "*.bms", SearchOption.AllDirectories);
    MelonLogger.Msg($"Found BMS files: {bmsFiles.Length}");
    
    foreach (var file in bmsFiles)
    {
        MelonLogger.Msg($"  - {Path.GetFileName(file)}");
    }
}
```

### Notes Not Injected

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    MelonLogger.Msg("=== Note Injection Start ===");
    
    if (_parsedBmsNotes == null)
    {
        MelonLogger.Error("No parsed notes");
        return;
    }
    
    MelonLogger.Msg($"Notes to inject: {_parsedBmsNotes.Count}");
    
    var laneData = GetLaneData(sxgtData);
    if (laneData == null)
    {
        MelonLogger.Error("laneData not found");
        return;
    }
    
    MelonLogger.Msg("laneData accessed successfully");
    
    // Per-lane injection
    foreach (var kvp in notesByLane)
    {
        MelonLogger.Msg($"Lane {kvp.Key}: injected {kvp.Value.Count} notes");
    }
    
    MelonLogger.Msg("=== Note Injection Complete ===");
}
```

---

## Type Debugging

```csharp
public static void DebugTypeInfo(object obj)
{
    var type = obj.GetType();
    
    MelonLogger.Msg($"=== Type: {type.FullName} ===");
    
    // Fields
    MelonLogger.Msg("Fields:");
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        var value = field.GetValue(obj);
        MelonLogger.Msg($"  {field.Name} = {value}");
    }
    
    // Properties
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
            MelonLogger.Msg($"  {prop.Name} = (inaccessible)");
        }
    }
}
```

---

## Performance Profiling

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

// Usage example
Profiler.Start("BMS Parsing");
var notes = BmsParser.ParseBmsFile(path);
Profiler.Stop("BMS Parsing");
```

---

## Memory Debugging

```csharp
public static void LogMemoryUsage()
{
    var totalMemory = GC.GetTotalMemory(false);
    var mb = totalMemory / (1024.0 * 1024.0);
    
    MelonLogger.Msg($"Memory usage: {mb:F2} MB");
}
```

---

## Unity Object Debugging

```csharp
public static void DebugGameObject(GameObject obj)
{
    MelonLogger.Msg($"=== GameObject: {obj.name} ===");
    MelonLogger.Msg($"Active: {obj.activeSelf}");
    MelonLogger.Msg($"Layer: {obj.layer}");
    MelonLogger.Msg($"Tag: {obj.tag}");
    
    // Components
    MelonLogger.Msg("Components:");
    foreach (var component in obj.GetComponents<Component>())
    {
        MelonLogger.Msg($"  - {component.GetType().Name}");
    }
    
    // Child objects
    MelonLogger.Msg($"Children: {obj.transform.childCount}");
    for (int i = 0; i < obj.transform.childCount; i++)
    {
        var child = obj.transform.GetChild(i);
        MelonLogger.Msg($"  - {child.name}");
    }
}
```

---

## Scene Debugging

```csharp
public static void DebugCurrentScene()
{
    var scene = SceneManager.GetActiveScene();
    
    MelonLogger.Msg($"=== Scene: {scene.name} ===");
    MelonLogger.Msg($"Path: {scene.path}");
    MelonLogger.Msg($"BuildIndex: {scene.buildIndex}");
    MelonLogger.Msg($"IsLoaded: {scene.isLoaded}");
    
    // Root objects
    var rootObjects = scene.GetRootGameObjects();
    MelonLogger.Msg($"Root Objects: {rootObjects.Length}");
    
    foreach (var obj in rootObjects)
    {
        MelonLogger.Msg($"  - {obj.name}");
    }
}
```

---

## Conditional Logging

```csharp
#if DEBUG
    MelonLogger.Msg("Printed only in debug mode");
#endif

// Or
private const bool VERBOSE_LOGGING = true;

if (VERBOSE_LOGGING)
{
    MelonLogger.Msg("Verbose log");
}
```

---

## Stack Trace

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

## Using dnSpy

### 1. Download dnSpy
```text
https://github.com/dnSpy/dnSpy/releases
```

### 2. Open Game Assembly
```text
File -> Open -> Assembly-CSharp.dll
(GameFolder/Sixtar Gate STARTRAIL_Data/Managed/)
```

### 3. Search Types
```text
Ctrl+Shift+K -> Enter type name
e.g., "SXGTData", "ManagerPlay"
```

### 4. Inspect Decompiled Code
```csharp
// View the game's actual code
public class SXGTData
{
    public Dictionary<int, List<Note>> laneData;
    // ...
}
```

---

## Common Error Patterns

### `NullReferenceException`
```csharp
// Bad
var note = notes[0];
note.Time = 1.0f; // Fails if notes is null

// Good
if (notes != null && notes.Count > 0)
{
    var note = notes[0];
    note.Time = 1.0f;
}
```

### `InvalidCastException`
```csharp
// Bad
var shortNote = (ShortNote)note; // Fails if note is HoldNote

// Good
if (note is ShortNote shortNote)
{
    // Use shortNote
}
```

### `ReflectionTypeLoadException`
```csharp
// Safe type loading
try
{
    var types = assembly.GetTypes();
}
catch (ReflectionTypeLoadException ex)
{
    MelonLogger.Warning($"Some types failed to load: {ex.LoaderExceptions.Length}");
    var loadedTypes = ex.Types.Where(t => t != null);
    // Use loadedTypes
}
```
