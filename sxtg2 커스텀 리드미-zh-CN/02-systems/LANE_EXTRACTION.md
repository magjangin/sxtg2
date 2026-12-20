[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/LANE_EXTRACTION.md) · [简体中文](LANE_EXTRACTION.md)

> 本文档为韩语原版的翻译。

# 按轨道提取(laneData)详情 - 基于 sxtg2

本文档旨在让你“按原代码”理解从 `SXGTData.laneData` 中**按轨道(0~9)提取/分析/移除音符**的逻辑。

---

## 目录
1. [什么是 laneData？](#1-什么是-lanedata)
2. [按轨道访问 - 通用反射模式](#2-按轨道访问---通用反射模式)
3. [按轨道“提取”(读取/分析) - NoteDataExtractor](#3-按轨道提取读取分析---notedataextractor)
4. [按轨道“类型提取”(构造函数缓存) - SXGTDataHook](#4-按轨道类型提取实际类型构造函数缓存---sxgtdatahook)
5. [按轨道“移除”(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes](#5-按轨道移除clearremoveat---sxgtdatahookclearallnotes)
6. [为什么轨道范围是 0~9？](#6-为什么轨道范围是-09)
7. [调试检查表](#7-调试检查表)
8. [性能优化建议](#8-性能优化建议)
9. [总结](#9-总结)

---

## 1) 什么是 laneData？

### 结构说明

`SXGTData` 类内部的 `laneData` 字段是将游戏中的所有音符**按轨道分类存储**的核心数据结构。

**类型**: `Dictionary<int, List<NoteType>>`
- **键(int)**: 轨道编号 (0~9，共 10 条轨道)
- **值(List)**: 放置在该轨道上的所有音符对象列表

### 视觉表示

```
laneData
├─ [0] → List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] → List<Note> { ShortNote(200ms), ... }
├─ [2] → List<Note> { ... }
├─ ...
└─ [9] → List<Note> { ... }
```

### 关键要点

1. **类型多态性**
   - 列表的声明类型为基类(`Note`)
   - 但实际实例是 `ShortNote`、`HoldNote` 等**派生类型**
   - 因此需要在运行时通过 `note.GetType()` 确认真实类型

2. **轨道编号含义**
   - 0~9: 游戏的物理轨道位置
   - 每条轨道拥有独立的音符序列
   - 在 BMS 中，`#xxx1y` 的 `y` 值对应轨道编号

3. **时间顺序保证**
   - 每条轨道内的音符通常按 `timing` 升序排列
   - 但并不绝对保证，必要时应显式排序

---

## 2) 按轨道访问 - 通用反射模式

### 为什么需要反射？

游戏代码经过混淆，无法确定准确的类型名/字段名。因此必须通过**运行时反射**进行动态访问。

### 通用访问模式(分步解析)

```csharp
// Step 1: 获取 laneData 字段
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: 获取实际的 laneData 对象 (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: 查找 Dictionary 的 indexer 属性 (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: 获取指定轨道的音符列表
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

### 分步说明

| 步骤 | 目的 | 注意事项 |
|------|------|----------|
| 1 | 获取 `laneData` 字段元信息 | 字段名可能被混淆 |
| 2 | 从实例提取实际 Dictionary 对象 | 必须进行 `null` 检查 |
| 3 | 访问 Dictionary 的 `[]` 运算符 | `Item` 属性是 C# indexer 的内部实现 |
| 4 | 按轨道编号查询 List | 若该轨道不存在可能抛出异常 |

### 使用位置

该模式在项目中被反复使用：

| 文件 | 方法 | 用途 |
|------|------|------|
| `Helpers/Finders/NoteDataFinder.cs` | `GetLaneNotes(...)` | 查询指定轨道的音符列表 |
| `NoteDataExtractor.cs` | `ExtractNoteData(...)` | 遍历全部轨道并提取音符信息 |
| `SXGTDataHook.cs` | `ClearAllNotes(...)` | 遍历全部轨道并移除音符 + 类型缓存 |

### 为什么不直接访问？

```csharp
// ❌ 不可行（类型名被混淆/编译期未知）
var laneData = sxgtData.laneData;
var notes = laneData[0];

// ✅ 可行（运行时反射）
var noteList = itemProp.GetValue(laneData, new object[] { 0 });
```

---

## 3) 按轨道“提取”(读取/分析) - NoteDataExtractor

**文件**: [`sxtg2-mod/Processors/NoteDataExtractor.cs`](../../sxtg2-mod/Processors/NoteDataExtractor.cs)

### 目的

在**不修改**原始 `laneData` 的前提下，遍历所有轨道的音符，仅提取所需信息并转换为分析用数据。

### 提取目标信息

从每个音符中提取以下字段：

| 字段名 | 类型 | 含义 |
|--------|------|------|
| `timing` | float/double | 音符时机（毫秒） |
| `nType` | int/enum | 音符类型 (Short=0, Hold=1 等) |
| `nColor` | int/enum | 音符颜色/轨道信息 |

### 运行流程(基于实际代码)

```csharp
// 实际文件: sxtg2-mod/Processors/NoteDataExtractor.cs
public static List<NoteInfo> ExtractNoteData(object laneData, Type noteDataType)
{
    var notes = new List<NoteInfo>();
    
    try
    {
        if (laneData == null || noteDataType == null)
            return notes;

        // 1. 从 laneData 获取 Item 属性
        var laneDataType = laneData.GetType();
        var itemProp = laneDataType.GetProperty("Item");

        // 2. 从各轨道提取音符 (0~9)
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 3. 获取轨道的音符列表
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList != null)
                {
                    // 4. 通过 Count 属性确认音符数量
                    var countProperty = noteList.GetType().GetProperty("Count");
                    if (countProperty != null)
                    {
                        var count = (int)countProperty.GetValue(noteList);
                        
                        // 5. 通过 Item[index] 访问每个音符
                        for (int i = 0; i < count; i++)
                        {
                            var itemProperty = noteList.GetType().GetProperty("Item");
                            if (itemProperty != null)
                            {
                                // 6. 获取单个音符对象
                                var note = itemProperty.GetValue(noteList, new object[] { i });
                                if (note != null)
                                {
                                    // 7. 提取音符字段值 (调用 ExtractNoteInfo)
                                    var noteInfo = ExtractNoteInfo(note, noteDataType, lane);
                                    if (noteInfo != null)
                                    {
                                        notes.Add(noteInfo);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // 忽略单个轨道的提取失败
            }
        }
    }
    catch (Exception ex)
    {
        MelonLogger.Warning($"[NoteDataExtractor] 音符数据提取失败: {ex.Message}");
    }

    return notes;
}

// 单个音符信息提取 (独立方法)
private static NoteInfo ExtractNoteInfo(object note, Type noteDataType, int lane)
{
    try
    {
        // 使用 BindingFlags 同时搜索 public/private 字段
        var timingField = noteDataType.GetField("timing", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nTypeField = noteDataType.GetField("nType", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nColorField = noteDataType.GetField("nColor", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        var timing = timingField != null ? (float)timingField.GetValue(note) : 0f;
        var nType = nTypeField != null ? nTypeField.GetValue(note) : null;
        var nColor = nColorField != null ? nColorField.GetValue(note) : null;

        return new NoteInfo
        {
            Timing = timing,
            Lane = lane,
            NoteType = nType,  // 实际代码使用 NoteType
            NoteColor = nColor // 实际代码使用 NoteColor
        };
    }
    catch
    {
        return null;
    }
}
```

### 主要特性(基于实际实现)

1. **参数差异**
   - 文档初稿: `ExtractNoteData(object sxgtData, Type noteDataType)`
   - **实际代码**: `ExtractNoteData(object laneData, Type noteDataType)`
   - ⚠️ 第一个参数不是 `sxgtData`，而是 **`laneData` 本身**！

2. **非破坏性读取**
   - 不修改原始 `laneData`
   - 可在不影响游戏逻辑的情况下进行分析

3. **单轨异常隔离**
   - 一条轨道的错误不会阻塞其他轨道处理
   - 使用 `try-catch` 独立处理各轨道（无异常消息静默跳过）

4. **类型不匹配处理**
   - 通过 `noteDataType` 参数指定字段查询类型
   - 若传入错误类型，找不到字段时返回默认值(0 或 null)

5. **使用 BindingFlags**
   - `Public | NonPublic | Instance` 亦可访问 private 字段
   - 兼容被混淆的字段

### 失败案例与解决方案

| 症状 | 原因 | 解决方法 |
|------|------|----------|
| 所有 `timing` 均为 0 | `noteDataType` 不匹配 | 替换为实际音符类型 (`note.GetType()`) |
| 仅特定轨道提取失败 | 该轨道为空或 null | 正常行为（跳过空轨道） |
| 有 Count 但访问 Item 失败 | 集合类型不是 List | 需要其他访问方式 (GetEnumerator 等) |

### 使用示例(实际调用方式)

```csharp
// ⚠️ 注意: 必须直接传入 laneData 对象
// 先从 sxgtData 提取 laneData
var laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var laneData = laneDataField.GetValue(sxgtDataInstance);

// 调用 NoteDataExtractor
var extractedNotes = NoteDataExtractor.ExtractNoteData(laneData, actualNoteType);

// 检查各轨道音符数量
var laneNoteCounts = extractedNotes.GroupBy(n => n.Lane)
                                   .ToDictionary(g => g.Key, g => g.Count());

// 检查时机分布
if (extractedNotes.Count > 0)
{
    var timingRange = new {
        Min = extractedNotes.Min(n => n.Timing),
        Max = extractedNotes.Max(n => n.Timing)
    };
    
    // 按类型分布 (NoteType 为 object 类型，因此使用 ToString() 比较)
    MelonLogger.Msg($"共提取音符: {extractedNotes.Count}个");
    MelonLogger.Msg($"时机范围: {timingRange.Min}ms ~ {timingRange.Max}ms");
}
```

---

## 4) 按轨道“类型提取”(实际类型/构造函数缓存) - SXGTDataHook

**文件**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### 为什么需要类型提取？

注入自定义音符需要以下信息：

1. **准确的音符类型**: `ShortNote`、`HoldNote` 等实际类
2. **构造函数签名**: 各类型的构造函数参数结构
3. **字段信息**: `timing`、`lane`、`duration` 等准确字段名

由于混淆/版本差异，这些信息在编译期无法得知，因此需要**采样游戏内的实际音符对象**，在运行时获取。

### 类型提取策略

```
原谱面中的音符
  → 检查实际运行时类型 (note.GetType())
  → 分析构造函数参数 (GetConstructors())
  → 将信息缓存至静态字段
  → 后续创建自定义音符时复用
```

### 运行流程(基于实际代码)

```csharp
// 实际文件: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs 的 ClearAllNotes 方法
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    try
    {
        MelonLogger.Msg("[SXGTDataHook] 开始移除原版音符");

        // 1. 获取 laneData 字段
        var laneDataField = sxgtDataType.GetField("laneData", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        if (laneDataField == null)
        {
            MelonLogger.Warning("[SXGTDataHook] 未找到 laneData 字段。");
            return;
        }

        var laneData = laneDataField.GetValue(sxgtDataInstance);
        if (laneData == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData 为 null。");
            return;
        }

        // 2. 获取 Dictionary 的 Item 属性
        var itemProp = laneData.GetType().GetProperty("Item");
        if (itemProp == null)
        {
            MelonLogger.Warning("[SXGTDataHook] 未找到 laneData Item 属性。");
            return;
        }

        var stats = new NoteRemovalStats();

        // 3. 遍历轨道 0~9
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 4. 获取指定轨道的音符列表
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList == null) continue;

                // 5. 提取类型信息 (在移除之前执行！)
                ExtractNoteTypesFromLane(noteList, lane, stats);

                // 6. 移除音符
                RemoveNotesFromLane(noteList, lane, stats);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SXGTDataHook] 轨道 {lane} 处理失败: {ex.Message}");
            }
        }

        // 7. 输出结果日志
        MelonLogger.Msg($"[SXGTDataHook] 音符移除完成: 共移除 {stats.TotalRemoved} 个, " +
                       $"清空 {stats.ClearedLanes} 条轨道, " +
                       $"发现的音符类型: {string.Join(", ", stats.FoundNoteTypes)}");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"[SXGTDataHook] 音符移除错误: {ex.Message}");
    }
}
```

### 类型提取流程(实际实现)

```csharp
// ExtractNoteTypesFromLane 方法
private static void ExtractNoteTypesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    var itemProperty = noteList.GetType().GetProperty("Item");
    if (itemProperty == null) return;

    MelonLogger.Msg("[SXGTDataHook] 开始从 laneData 提取音符类型");

    for (int i = 0; i < beforeCount; i++)
    {
        // 优化: 找到所有所需类型后即提前中断
        if (_shortNoteType != null && _holdNoteType != null)
        {
            break;
        }

        try
        {
            var note = itemProperty.GetValue(noteList, new object[] { i });
            if (note != null)
            {
                // 检查实际音符类型
                var actualNoteType = note.GetType();
                stats.FoundNoteTypes.Add(actualNoteType.FullName);
                
                // 按音符类型保存并查找构造函数
                StoreNoteTypeAndFindConstructors(actualNoteType);
                
                // 判断是否为长条音符
                if (IsHoldNote(note, actualNoteType))
                {
                    stats.HoldNoteCount++;
                }
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] 轨道 {lane} 音符 {i} 处理失败: {ex.Message}");
        }
    }
}

// StoreNoteTypeAndFindConstructors 方法
private static void StoreNoteTypeAndFindConstructors(Type actualNoteType)
{
    var typeName = actualNoteType.Name;
    
    // ShortNote 类型判别 (基于名称)
    if (typeName.Contains("ShortNote") || typeName.Contains("Short"))
    {
        if (_shortNoteType == null)
        {
            _shortNoteType = actualNoteType;
            _actualNoteType = actualNoteType; // 同时设为默认类型
            
            // 查找 ShortNote 构造函数 (timing, lane)
            _shortNoteConstructor = FindShortNoteConstructor(actualNoteType);
        }
    }
    // HoldNote 类型判别
    else if (typeName.Contains("HoldNote") || typeName.Contains("Hold"))
    {
        if (_holdNoteType == null)
        {
            _holdNoteType = actualNoteType;
            
            // 查找 HoldNote 构造函数群
            FindHoldNoteConstructors(actualNoteType);
        }
    }
    // 其他音符类型
    else
    {
        // 保存首个发现的音符类型 (作为默认类型使用)
        if (_actualNoteType == null)
        {
            _actualNoteType = actualNoteType;
        }
    }
}
```

### 缓存的信息

| 变量名 | 类型 | 说明 | 示例值 |
|--------|------|------|--------|
| `_actualNoteType` | Type | 基础音符类型 | `NoteData` 或混淆名 |
| `_shortNoteType` | Type | Short 音符类型 | `ShortNote` 或混淆名 |
| `_holdNoteType` | Type | Hold 音符类型 | `HoldNote` 或混淆名 |
| `_shortNoteConstructor` | ConstructorInfo | Short 构造函数 | `ShortNote(float, int)` |
| `_holdNoteBasicConstructor` | ConstructorInfo | Hold 基础构造函数 | `HoldNote(float, int)` |
| `_holdNoteDurationConstructor` | ConstructorInfo | Hold duration 构造函数 | `HoldNote(float, int, int, int, float)` |
| `_holdNoteTickTimeConstructor` | ConstructorInfo | Hold tickTime 构造函数 | `HoldNote(float, int, int, int, float[])` |

### 构造函数判别逻辑

```csharp
private static void CacheHoldNoteConstructors(Type holdType)
{
    var constructors = holdType.GetConstructors();
    
    foreach (var ctor in constructors)
    {
        var parameters = ctor.GetParameters();
        
        // 通过参数数量与类型区分
        if (parameters.Length == 5)
        {
            var lastParamType = parameters[4].ParameterType;
            
            if (lastParamType == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, duration)
                _holdNoteDurationConstructor = ctor;
            }
            else if (lastParamType.IsArray && 
                     lastParamType.GetElementType() == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, tickTime[])
                _holdNoteTickTimeConstructor = ctor;
            }
        }
        else if (parameters.Length == 2)
        {
            // HoldNote(timing, lane) - 基础构造函数
            _holdNoteBasicConstructor = ctor;
        }
    }
}
```

### 类型提取的重要性

1. **版本兼容性**
   - 即使游戏更新导致类型名变更也能自动适配
   - 无需硬编码类型名，动态获取

2. **混淆应对**
   - 即使类名被混淆也能在运行时准确获取
   - 即使是 `a`、`b`、`c` 这样的名称也能通过结构判别

3. **正确创建实例**
   - 使用缓存的构造函数创建正确类型的音符
   - 确保符合游戏代码预期的对象类型

### 类型提取失败场景

| 情况 | 结果 | 解决方法 |
|------|------|----------|
| 所有轨道均为空 | 类型缓存失败 | 重启游戏并选择含有音符的曲目 |
| 仅缺失特定类型(Hold) | 该类型构造函数未缓存 | 无法注入 Hold 音符，仅支持 Short |
| 构造函数签名变更 | 参数不匹配导致创建失败 | 需更新构造函数判别逻辑 |

### 使用示例(在 CustomChartInjector 中)

```csharp
// 使用缓存的类型信息创建 Short 音符
if (_shortNoteConstructor != null)
{
    object shortNote = _shortNoteConstructor.Invoke(new object[] { 
        1000f,  // timing
        5       // lane
    });
    
    // 添加到 laneData[5]
    AddNoteToLane(sxgtData, 5, shortNote);
}

// 使用缓存的类型信息创建 Hold 音符
if (_holdNoteDurationConstructor != null)
{
    object holdNote = _holdNoteDurationConstructor.Invoke(new object[] {
        2000f,  // timing
        1,      // nType (Hold)
        0,      // nColor
        3,      // lane
        500f    // duration
    });
    
    AddNoteToLane(sxgtData, 3, holdNote);
}
```

---

## 5) 按轨道“移除”(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes

**文件**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### 目的

**完全移除**原版音符，为自定义音符注入创造干净状态。

### 移除策略(实际实现 - 两阶段安全移除)

```csharp
// 实际文件: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs 的 RemoveNotesFromLane 方法
private static void RemoveNotesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    // 第 1 阶段: 尝试使用 Clear 方法移除
    var clearMethod = noteList.GetType().GetMethod("Clear");
    if (clearMethod != null)
    {
        clearMethod.Invoke(noteList, null);
        
        // 移除后校验
        int afterCount = (int)countProp.GetValue(noteList);

        if (afterCount == 0)
        {
            // Clear 成功
            stats.TotalRemoved += beforeCount;
            stats.ClearedLanes++;
        }
        else
        {
            // Clear 失败 - 切换至 RemoveAt
            MelonLogger.Warning($"[SXGTDataHook] 轨道 {lane}: Clear 失败 " +
                              $"({beforeCount} -> {afterCount}), 尝试使用 RemoveAt 强制移除");
            ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
        }
    }
    else
    {
        // 没有 Clear 方法时直接使用 RemoveAt
        ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
    }
}

// 第 2 阶段: 使用 RemoveAt 强制移除
private static void ForceRemoveNotesWithRemoveAt(object noteList, 
    PropertyInfo countProp, int beforeCount, NoteRemovalStats stats)
{
    var removeAtMethod = noteList.GetType().GetMethod("RemoveAt");
    if (removeAtMethod != null && countProp != null)
    {
        int currentCount = beforeCount;
        
        // ⚠️ 重要: 循环移除索引 0（不是从后往前！）
        while (currentCount > 0)
        {
            removeAtMethod.Invoke(noteList, new object[] { 0 });
            currentCount = (int)countProp.GetValue(noteList);
        }
        
        stats.TotalRemoved += beforeCount;
        stats.ClearedLanes++;
    }
}
```

### 实际实现的差异

文档初稿与实际代码的主要差异：

| 项目 | 文档初稿 | 实际代码 |
|------|----------|----------|
| 移除方向 | 从后往前 (i = count-1; i >= 0) | **从前往后重复 (RemoveAt(0))** |
| 移除逻辑 | for 循环 | **while 循环 + Count 再校验** |
| 统计收集 | 无 | **使用 NoteRemovalStats 对象** |
| 日志输出 | 简易 | **详细的分阶段日志** |

### 为什么要重复 RemoveAt(0)？

```csharp
// ✅ 实际代码方式 - 重复 RemoveAt(0)
while (currentCount > 0)
{
    removeAtMethod.Invoke(noteList, new object[] { 0 });  // 始终移除首个元素
    currentCount = (int)countProp.GetValue(noteList);     // 确认剩余数量
}

// 为什么这种方式更安全？
// - 始终移除首个元素，不可能出现索引越界
// - 每次校验 Count 以验证是否实际移除
// - 防止死循环（若 Count 未变化可检测）
```

### 为什么需要两阶段移除？

| 阶段 | 方法 | 目的 | 失败可能性 |
|------|------|------|------------|
| 1 | `Clear()` | 一次性移除所有元素（快速） | 集合为只读或自定义实现时 |
| 2 | `RemoveAt()` | 逐个安全移除元素（安全） | 不存在 `RemoveAt` 本身或抛出异常时 |

### 移除顺序重要的原因(更新)

```csharp
// ❌ 从后往前移除（文档初稿中提出的方式）
for (int i = count - 1; i >= 0; i--)
{
    list.RemoveAt(i);  // 安全但较复杂
}

// ✅ 实际实现 - 从前往后重复移除（更简洁且安全）
while (count > 0)
{
    list.RemoveAt(0);  // 始终移除首个元素
    count = list.Count; // 重新确认实际数量
}

// 实际实现更优的原因:
// 1. 无需计算索引（始终为 0）
// 2. 每次校验 Count 可检测移除失败
// 3. 在反射环境中更稳定
```

### NoteRemovalStats 类(实际代码)

```csharp
// 追踪音符移除统计的类
private class NoteRemovalStats
{
    public HashSet<string> FoundNoteTypes { get; set; } = new HashSet<string>();
    public int TotalRemoved { get; set; } = 0;
    public int ClearedLanes { get; set; } = 0;
    public int HoldNoteCount { get; set; } = 0;
}
```

### 全轨道移除流程(反映实际代码)

```csharp
// 由 ProcessNoteRemovalAndInjection 调用
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    MelonLogger.Msg("[SXGTDataHook] 开始移除原版音符");

    // 获取 laneData 字段
    var laneDataField = sxgtDataType.GetField("laneData", 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    var laneData = laneDataField.GetValue(sxgtDataInstance);
    var itemProp = laneData.GetType().GetProperty("Item");

    var stats = new NoteRemovalStats();

    // 遍历轨道 0~9
    for (int lane = 0; lane <= 9; lane++)
    {
        try
        {
            var noteList = itemProp.GetValue(laneData, new object[] { lane });
            if (noteList == null) continue;

            // 1. 提取类型 (移除前！)
            ExtractNoteTypesFromLane(noteList, lane, stats);

            // 2. 移除音符
            RemoveNotesFromLane(noteList, lane, stats);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] 轨道 {lane} 处理失败: {ex.Message}");
        }
    }

    // 3. 输出结果日志
    MelonLogger.Msg($"[SXGTDataHook] 音符移除完成:");
    MelonLogger.Msg($"  - 总移除: {stats.TotalRemoved}个");
    MelonLogger.Msg($"  - 清空轨道数: {stats.ClearedLanes}条");
    MelonLogger.Msg($"  - 发现的类型: {string.Join(", ", stats.FoundNoteTypes)}");
    MelonLogger.Msg($"  - Hold 音符: {stats.HoldNoteCount}个");
}
```

### 移除失败案例与解决方案

| 症状 | 原因 | 解决方法 |
|------|------|----------|
| Clear 后仍有音符残留 | 只读集合 | 自动执行 RemoveAt 回退 |
| RemoveAt 也失败 | 集合不可修改 | 确认游戏版本，需更改 laneData 访问方式 |
| 仅部分轨道无法移除 | 特定轨道的集合类型不同 | 查看分轨日志后添加对应轨道处理逻辑 |
| 移除过程中抛出异常 | 游戏状态变更期间尝试移除 | 调整为合适的 Hook 时机（加载完成后） |

### 移除验证方法

```csharp
// 移除后检查轨道状态
private static void VerifyAllLanesCleared(object sxgtData)
{
    bool allCleared = true;
    
    for (int lane = 0; lane <= 9; lane++)
    {
        object noteList = GetNoteListForLane(sxgtData, lane);
        int count = GetCount(noteList);
        
        if (count > 0)
        {
            Logger.Warning($"轨道 {lane} 仍有 {count} 个音符残留");
            allCleared = false;
        }
    }
    
    if (allCleared)
    {
        Logger.Info("✓ 所有轨道已成功清空");
    }
}
```

---

## 6) 为什么轨道范围是 0~9？

### 固定的轨道范围

在当前代码中，轨道编号是**硬编码常量**：

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // 按轨道处理
}
```

**使用位置**:
- [`NoteDataExtractor.cs`](../../sxtg2-mod/Processors/NoteDataExtractor.cs) - `ExtractNoteData`
- [`SXGTDataHook.cs`](../../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs) - `ClearAllNotes`
- [`CustomChartInjector.cs`](../../sxtg2-mod/Processors/CustomChartInjector.cs) - 音符注入

### 轨道范围选择依据

| 原因 | 说明 |
|------|------|
| **游戏规格** | 大多数音游使用 5~10 条轨道 |
| **BMS 标准** | BMS 最多 36 个通道，但实际音符在 10 条轨道内 |
| **安全范围** | 固定为 0~9 可覆盖绝大多数曲目 |
| **性能** | 仅遍历 10 条轨道，开销极小 |

### 需要扩展轨道数时

若游戏使用超过 10 条轨道：

```csharp
// 动态获取轨道范围
private static int GetMaxLaneCount(object sxgtData)
{
    var laneData = GetLaneDataDictionary(sxgtData);
    
    // 通过 Dictionary 的 Keys 属性检查实际轨道编号
    var keysProperty = laneData.GetType().GetProperty("Keys");
    var keys = keysProperty.GetValue(laneData);
    
    // 查找最大键值
    int maxLane = 0;
    foreach (object key in (IEnumerable)keys)
    {
        int lane = (int)key;
        if (lane > maxLane) maxLane = lane;
    }
    
    return maxLane;
}

// 使用
int maxLane = GetMaxLaneCount(sxgtData);
for (int lane = 0; lane <= maxLane; lane++)
{
    // ...
}
```

### BMS 与轨道映射

| BMS 通道 | 含义 | laneData 轨道 |
|----------|------|---------------|
| `#xxx11` | Player 1, Lane 1 | 0 |
| `#xxx12` | Player 1, Lane 2 | 1 |
| `#xxx13` | Player 1, Lane 3 | 2 |
| `#xxx14` | Player 1, Lane 4 | 3 |
| `#xxx15` | Player 1, Lane 5 | 4 |
| `#xxx16` | Player 1, Lane 6 | 5 |
| `#xxx17` | Player 1, Lane 7 | 6 |
| `#xxx18` | Player 1, Lane 8 | 7 |
| `#xxx19` | Player 1, Lane 9 | 8 |
| `#xxx1A` | Player 1, Lane A (第 10 轨) | 9 |

---

## 7) 调试检查表

用于确认按轨道提取/移除是否正常工作的分步检查项。

### 7.1) 轨道访问检查

**检查项**:
- [ ] 是否找到了 `laneData` 字段？
- [ ] `laneData` 是否非 null？
- [ ] 是否获取了 Dictionary 的 `Item` 属性？

**检查方法**:
```csharp
Logger.Debug($"laneData 类型: {laneData?.GetType().FullName ?? "null"}");
Logger.Debug($"laneData Keys 数量: {GetDictionaryKeyCount(laneData)}");
```

**预期日志**:
```
[DEBUG] laneData 类型: System.Collections.Generic.Dictionary`2[System.Int32,System.Collections.Generic.List`1[NoteData]]
[DEBUG] laneData Keys 数量: 10
```

### 7.2) 类型提取检查

**检查项**:
- [ ] `_actualNoteType` 是否已缓存？
- [ ] `_shortNoteType` / `_holdNoteType` 是否已缓存？
- [ ] 所有构造函数是否均已缓存？

**检查方法**:
```csharp
Logger.Info($"[类型缓存状态]");
Logger.Info($"  actualNoteType: {_actualNoteType?.FullName ?? "无"}");
Logger.Info($"  shortNoteType: {_shortNoteType?.FullName ?? "无"}");
Logger.Info($"  holdNoteType: {_holdNoteType?.FullName ?? "无"}");
Logger.Info($"  shortConstructor: {_shortNoteConstructor != null}");
Logger.Info($"  holdDurationConstructor: {_holdNoteDurationConstructor != null}");
```

**预期日志**:
```
[INFO] [类型缓存状态]
[INFO]   actualNoteType: Game.NoteData
[INFO]   shortNoteType: Game.ShortNote
[INFO]   holdNoteType: Game.HoldNote
[INFO]   shortConstructor: True
[INFO]   holdDurationConstructor: True
```

### 7.3) 音符移除检查

**检查项**:
- [ ] 所有轨道的音符数量是否已归零？
- [ ] 是否输出了“按轨道音符数量”日志？
- [ ] 是否执行了 RemoveAt 回退？

**检查方法**:
```csharp
// 移除前
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[移除前] 轨道 {lane}: {count}个");
}

// 执行移除
ClearAllNotes(sxgtData);

// 移除后
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[移除后] 轨道 {lane}: {count}个");
}
```

**预期日志**:
```
[INFO] [移除前] 轨道 0: 45个
[INFO] [移除前] 轨道 1: 38个
...
[INFO] [SXGTDataHook] 开始移除原版音符
[INFO] [移除后] 轨道 0: 0个
[INFO] [移除后] 轨道 1: 0个
...
```

### 7.4) NoteDataExtractor 运行检查

**检查项**:
- [ ] 提取的音符数量是否与原版一致？
- [ ] `timing` 值是否为非 0 的实际值？
- [ ] `nType` / `nColor` 是否为有效值？

**检查方法**:
```csharp
var notes = NoteDataExtractor.ExtractNoteData(sxgtData, _actualNoteType);

Logger.Info($"共提取音符: {notes.Count}个");
Logger.Info($"平均 timing: {notes.Average(n => n.Timing)}ms");
Logger.Info($"Short 音符: {notes.Count(n => n.Type == 0)}个");
Logger.Info($"Hold 音符: {notes.Count(n => n.Type == 1)}个");
```

**预期日志**:
```
[INFO] 共提取音符: 384个
[INFO] 平均 timing: 125430.5ms
[INFO] Short 音符: 312个
[INFO] Hold 音符: 72个
```

### 7.5) 问题诊断流程图

```
音符未能正确提取
  ↓
timing 是否全为 0？
  ├─ Yes → noteDataType 不匹配
  │         → 通过 note.GetType() 检查实际类型
  └─ No  → 音符数量是否为 0？
            ├─ Yes → laneData 访问失败
            │         → 检查 laneData 是否为 null
            │         → 检查 Dictionary Item 属性
            └─ No  → 仅部分轨道失败？
                      ├─ Yes → 查看对应轨道异常日志
                      └─ No  → 正常运行
```

### 7.6) 常见错误与解决

| 错误消息 | 原因 | 解决方法 |
|----------|------|----------|
| `NullReferenceException at laneData` | 未找到 laneData 字段 | 检查字段名、核对游戏版本 |
| `TargetInvocationException` | 以错误参数调用构造函数 | 重新核对构造函数签名 |
| `ArgumentOutOfRangeException` | 访问了不存在的轨道 | 添加 Dictionary ContainsKey 检查 |
| `InvalidCastException` | 类型转换失败 | 确认实际类型、移除强制转换 |

---

## 8) 性能优化建议

### 8.1) 减少不必要的反射调用

```csharp
// ❌ 每次都反射
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = note.GetType().GetField("timing").GetValue(note);  // 每次都 GetField!
}

// ✅ 缓存字段信息
var timingField = noteType.GetField("timing");
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = timingField.GetValue(note);  // 使用缓存的 FieldInfo
}
```

### 8.2) 跳过空轨道

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = GetNoteListForLane(sxgtData, lane);
    int count = GetCount(noteList);
    
    if (count == 0)
    {
        continue;  // 不处理空轨道
    }
    
    // 实际处理
}
```

### 8.3) 并行处理(谨慎使用)

```csharp
// 仅可对只读任务并行化
Parallel.For(0, 10, lane =>
{
    try
    {
        var notes = ExtractNotesFromLane(sxgtData, lane);
        ProcessNotes(notes);
    }
    catch (Exception ex)
    {
        Logger.Error($"轨道 {lane} 处理错误: {ex}");
    }
});

// ⚠️ 注意: 切勿并行化 laneData 修改操作！
```

### 8.4) 内存效率

```csharp
// ❌ 每次创建新数组
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });  // 新数组!
}

// ✅ 复用数组
object[] indexArgs = new object[1];
for (int i = 0; i < count; i++)
{
    indexArgs[0] = i;
    var note = noteItemProp.GetValue(noteList, indexArgs);
}
```

---

## 9) 总结

### 操作对比表

| 操作 | 负责类 | 核心方法 | 是否修改 laneData | 主要目的 |
|------|--------|----------|-------------------|----------|
| **类型信息收集** | `SXGTDataHook` | `ClearAllNotes` | ❌ (读取前) | 运行时类型缓存 |
| **音符移除** | `SXGTDataHook` | `ClearAllNotes` | ✅ (修改) | 删除原版音符 |
| **音符分析/提取** | `NoteDataExtractor` | `ExtractNoteData` | ❌ (只读) | 统计/分析 |
| **自定义音符注入** | `CustomChartInjector` | `InjectNotes` | ✅ (添加) | 添加 BMS 音符 |

### 核心原则

1. **反射模式**
   - 所有轨道访问均采用反射 + indexer 模式
   - 利用运行时类型信息应对混淆

2. **类型提取**
   - 运行时从实际对象中提取类型信息
   - 自动应对版本变更/混淆

3. **安全移除**
   - 两阶段安全移除音符（Clear → RemoveAt 回退）
   - 避免索引错误

4. **固定轨道范围**
   - 轨道范围固定为 0~9（必要时可动态扩展）
   - 对应 BMS 通道 `#xxx11`~`#xxx1A`

5. **异常隔离**
   - 单个轨道错误隔离处理（不影响其他轨道）
   - 使用 try-catch 独立处理各轨道

### 整体处理流程

```
1. 曲目选择/加载
   ↓
2. 创建 SXGTData 对象 (游戏内部)
   ↓
3. 访问 laneData (反射)
   ↓
4. 收集类型信息 (从首个音符)
   ├─ 缓存 _shortNoteType
   ├─ 缓存 _holdNoteType
   └─ 缓存构造函数
   ↓
5. 移除原版音符 (Clear/RemoveAt)
   ├─ 轨道 0: Clear
   ├─ 轨道 1: Clear
   └─ ...
   ↓
6. 注入自定义音符 (BMS 解析结果)
   ├─ 创建 ShortNote → 添加至轨道
   └─ 创建 HoldNote → 添加至轨道
   ↓
7. 开始游戏游玩
```

### 改进方向建议

1. **动态轨道范围**: 为游戏使用 10 条以上轨道的情况预备动态范围设置
2. **类型校验**: 加强对缓存类型信息的有效性检查
3. **性能剖析**: 识别瓶颈区间并进行优化
4. **错误恢复**: 在移除失败时增加重试逻辑
5. **日志改进**: 提供更详细的调试信息
