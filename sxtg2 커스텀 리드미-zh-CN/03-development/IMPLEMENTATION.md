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
6. [BGA/BGM 替换实现](IMPLEMENTATION_PART2.md#bgabgm-替换实现)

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

### 主要 Hook 点

1. **SXGTData 构造函数**
   - 目的：保存 SXGTData 实例
   - 位置：`SXGTDataHook.SXGTDataConstructorPostfix`
   - 行为：仅保存实例，实际处理留待后续执行

2. **ManagerPlay 方法**
   - `set_bms`：设置谱面数据时
   - `FetchBMSToModules`：加载 BMS 文件时
   - `GetPatternFromDir`：加载谱面模式时
   - 位置：`ManagerPlayHook`
   - 行为：触发原版音符移除与自定义谱面注入

3. **文本设置 (UnityEngine.UI.Text, TMPro.TextMeshProUGUI)**
   - 目的：检测“커스텀 차트”文本并自动注入 BMS
   - 位置：`TextHook.TextSetterPrefix`
   - 行为：在游玩加载场景检测到“커스텀 차트”文本时自动加载并注入 BMS 文件

4. **ManagerMusicSelect 方法**
   - `ChangeTrackCursor`：曲目选择变更时
   - `ChangeLevelCursor`：难度选择变更时
   - 位置：`ManagerMusicSelectHook`
   - 行为：选中自制曲目时注入缩略图与 demo.ogg

5. **场景加载事件**
   - 目的：检测场景切换并触发自动分析
   - 位置：`SceneDetector.OnSceneLoaded`
   - 行为：MusicSelect 场景加载时自动分析并注入 TrackData

---

## 类型提取实现

### 从 laneData 提取实际类型

**位置：** `SXGTDataHook.ClearAllNotes()`

**过程：**

1. **访问 laneData**
   ```csharp
   var laneDataField = sxgtDataType.GetField("laneData", ...);
   var laneData = laneDataField.GetValue(sxgtDataInstance);
   ```

2. **检查各轨道音符**
   ```csharp
   for (int lane = 0; lane <= 9; lane++)
   {
       var noteList = itemProp.GetValue(laneData, new object[] { lane });
       var itemProperty = noteList.GetType().GetProperty("Item");
       
       for (int i = 0; i < beforeCount; i++)
       {
           var note = itemProperty.GetValue(noteList, new object[] { i });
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

3. **保存类型**
   ```csharp
   private static Type _shortNoteType = null;
   private static Type _holdNoteType = null;
   ```

4. **类型返回方法**
   ```csharp
   public static Type GetShortNoteType()
   {
       return _shortNoteType ?? _actualNoteType;
   }
   
   public static Type GetHoldNoteType()
   {
       return _holdNoteType ?? _actualNoteType;
   }
   ```

---

## 音符注入实现

### 注入过程

**位置：** `CustomChartInjector.InjectBmsNotesToLaneData()`

**第 1 阶段：确认实际音符类型**
```csharp
// 使用从 laneData 提取的实际音符类型
var actualNoteType = Hooks.SXGT.SXGTDataHook.GetActualNoteType();
if (actualNoteType != null)
{
    noteDataType = actualNoteType;
}

// **优化 (2025.12)**: 
// 为避免重复的 Reflection (`Assembly.GetTypes`)，在 `NoteFactory` 中缓存 Enum 类型与值 (SHORT, HOLD, RED 等)。
CustomChartInjector.CacheEnums(actualNoteType);
```

**第 2 阶段：确认 laneData 的实际泛型类型**
```csharp
var noteList = itemProp.GetValue(laneData, new object[] { lane });
var noteListType = noteList.GetType();
Type actualListElementType = null;

if (noteListType.IsGenericType)
{
    var genericArgs = noteListType.GetGenericArguments();
    if (genericArgs.Length > 0)
    {
        actualListElementType = genericArgs[0];  // List<T> 的 T
    }
}
```

**第 3 阶段：创建并添加音符**
```csharp
foreach (var parsedNote in notes)
{
    // 根据音符类型以合适类型创建
    var gameNote = CreateGameNote(parsedNote, noteDataType);
    
    // 添加至 laneData（自动转换）
    addMethod.Invoke(noteList, new object[] { gameNote });
}
```

---

## 构造函数调用实现

### 按类型查找构造函数

**位置：** `CustomChartInjector.CreateGameNote()`

**第 1 阶段：确认音符类型**
```csharp
bool isHoldNote = parsedNote.NoteType == BmsParser.NoteType.Long || 
                 parsedNote.NoteType == BmsParser.NoteType.Open;
```

**第 2 阶段：选择合适类型**
```csharp
Type actualNoteType = noteDataType;
if (isHoldNote)
{
    var holdNoteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
    if (holdNoteType != null)
    {
        actualNoteType = holdNoteType;
    }
}
else
{
    var shortNoteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
    if (shortNoteType != null)
    {
        actualNoteType = shortNoteType;
    }
}
```

**第 3 阶段：优先查找长条音符构造函数**
```csharp
if (isHoldNote && parsedNote.Length > 0f)
{
    var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
    
    // 查找接收 duration 或 tickTime 的构造函数
    var holdCtor = constructors.FirstOrDefault(c =>
    {
        var parameters = c.GetParameters();
        if (parameters.Length >= 5)
        {
            var lastParam = parameters[parameters.Length - 1];
            return lastParam.ParameterType == typeof(float) || 
                   lastParam.ParameterType == typeof(float[]);
        }
        return false;
    });
    
    if (holdCtor != null)
    {
        // 向构造函数传入 duration 或 tickTime
        var parameters = holdCtor.GetParameters();
        var paramValues = new List<object> { parsedNote.Time, nTypeValue, nColorValue, parsedNote.Lane };
        
        var lastParam = parameters[parameters.Length - 1];
        if (lastParam.ParameterType == typeof(float))
        {
            paramValues.Add(parsedNote.Length);  // 传入 duration
        }
        else if (lastParam.ParameterType == typeof(float[]))
        {
            paramValues.Add(tickTimeArray);  // 传入 tickTime
        }
        
        noteInstance = holdCtor.Invoke(paramValues.ToArray());
    }
}
```

**第 4 阶段：尝试基础构造函数**
```csharp
// 若无长条音符构造函数则使用基础构造函数
if (noteInstance == null)
{
    var ctor2 = constructors.FirstOrDefault(c => c.GetParameters().Length == 2);
    if (ctor2 != null)
    {
        noteInstance = ctor2.Invoke(new object[] { parsedNote.Time, parsedNote.Lane });
    }
}
```

---

## 字段设置实现

### 忽略大小写查找字段

**位置：** `CustomChartInjector.FindFieldCaseInsensitive()`

```csharp
private static FieldInfo FindFieldCaseInsensitive(Type type, string fieldName)
{
    if (type == null || string.IsNullOrEmpty(fieldName))
        return null;

    // 优先按精确名称查找
    var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    if (field != null)
        return field;

    // 忽略大小写查找
    var allFields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    return allFields.FirstOrDefault(f => 
        string.Equals(f.Name, fieldName, StringComparison.OrdinalIgnoreCase));
}
```

### 设置字段

**位置：** `CustomChartInjector.SetNoteField()`

```csharp
private static void SetNoteField(object instance, Type type, string fieldName, object value)
{
    try
    {
        if (instance == null || type == null || value == null)
            return;

        // 忽略大小写查找字段
        var field = FindFieldCaseInsensitive(type, fieldName);
        if (field != null)
        {
            field.SetValue(instance, value);
        }
    }
    catch
    {
        // 忽略字段设置失败
    }
}
```

### 设置长条音符字段

```csharp
// duration
SetNoteField(noteInstance, actualNoteType, "duration", parsedNote.Length);

// tickTime 数组
var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
SetNoteField(noteInstance, actualNoteType, "tickTime", tickTimeArray);
SetNoteField(noteInstance, actualNoteType, "tickLength", tickTimeArray.Length);

// tickJudge 数组
var tickJudgeArray = new bool[tickTimeArray.Length];
SetNoteField(noteInstance, actualNoteType, "tickJudge", tickJudgeArray);

// 状态字段
SetNoteField(noteInstance, actualNoteType, "isFinished", false);
SetNoteField(noteInstance, actualNoteType, "isHeadJudged", false);
SetNoteField(noteInstance, actualNoteType, "elapsedTick", 0);
```

### 修改 TrackData 难度字段 (✅ 已实现)

**位置：** `TrackDataAnalyzer.SetDifficultyFields()`

**目的：** 
- 将从 `track_info.txt` 解析的自定义难度写入游戏的 TrackData 对象
- 确保选曲界面显示正确的难度

**过程：**

**第 1 阶段：解析难度信息**
```csharp
// 在 TrackInfoParser.cs 中解析 track_info.txt
// 例: "난이도: 7, 9, 11, 13" → List<int> { 7, 9, 11, 13 }
private static List<int> ParseDifficulties(string value)
{
    var difficulties = new List<int>();
    var parts = value.Split(new[] { ',', '/' }, StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var part in parts)
    {
        string trimmed = part.Trim();
        if (int.TryParse(trimmed, out int difficulty))
        {
            difficulties.Add(difficulty);
        }
    }
    
    return difficulties;
}
```

**第 2 阶段：查找 TrackData 字段**
```csharp
// 通过反射查找 TrackData 中与难度相关的字段
// 主要目标字段: Level, Level_LITE
string[] targetFieldNames = { "Level", "Level_LITE" };

foreach (var fieldName in targetFieldNames)
{
    FieldInfo field = trackDataType.GetField(fieldName, 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    
    if (field != null)
    {
        // 根据字段类型处理
    }
}
```

**第 3 阶段：数组类型转换与赋值**

难度字段可能具有多种类型：

```csharp
// A. String 数组（游戏的常见格式）
if (elementType == typeof(string))
{
    // 转换为 2 位补零格式: 7 → "07", 11 → "11"
    string[] difficultyArray = new string[parsedDifficulties.Count];
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray[i] = parsedDifficulties[i].ToString("D2");
    }
    
    // 赋值给 TrackData 对象
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  难度数组设置: {field.Name} (String[]) = [{string.Join(", ", difficultyArray)}]");
}

// B. 数值数组 (int[], byte[], short[] 等)
else if (elementType == typeof(int) || elementType == typeof(byte) || elementType == typeof(short))
{
    // 创建合适数值类型的数组
    Array difficultyArray = Array.CreateInstance(elementType, parsedDifficulties.Count);
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray.SetValue(Convert.ChangeType(parsedDifficulties[i], elementType), i);
    }
    
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  难度数组设置: {field.Name} ({elementType.Name}[]) = [{string.Join(", ", parsedDifficulties)}]");
}
```

**第 4 阶段：处理额外难度字段**
```csharp
// 除 Level, Level_LITE 外可能还存在其他难度相关字段
foreach (var field in fields)
{
    string fieldName = field.Name.ToLower();
    
    // 查找包含 "level" 或 "difficulty" 的字段
    if ((fieldName.Contains("level") || fieldName.Contains("difficulty")) && 
        !targetFieldNames.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
    {
        // 应用与上述相同的转换逻辑
    }
}
```

**执行时机：**
```csharp
// MusicSelect 场景加载时自动执行
// SceneDetector → MusicSelectAnalyzer → TrackDataAnalyzer
// 1. CloneAndModifyTrackData() 复制原版 TrackData
// 2. SetDifficultyFields() 修改难度
// 3. 将修改后的 TrackData 重新设置到 TrackList
```

**日志示例：**
```
[SetDifficultyFields] 开始分配难度数组: [7, 9, 11, 13]
  难度数组设置: Level (String[]) = [07, 09, 11, 13]
  难度数组设置: Level_LITE (String[]) = [07, 09, 11, 13]
```

**注意事项：**
- ⚠️ **引用类型特性**：TrackData 是引用类型，修改克隆对象字段后会反映到 TrackList
- ⚠️ **数组长度**：难度数组长度可能与原版不同 (4个 → 5个 等)
- ⚠️ **类型安全**：通过 `Convert.ChangeType()` 支持多种数值类型
- ✅ **2 位补零**：String 数组使用 "07"、"09" 格式与游戏 UI 兼容

---

---

## 续篇 (Part 2)

- [IMPLEMENTATION_PART2.md](IMPLEMENTATION_PART2.md)
