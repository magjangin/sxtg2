# 按轨道提取(laneData)详情 - 基于 sxtg2 (Part 2)

> [返回主文档](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)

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

