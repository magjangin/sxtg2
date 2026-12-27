[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/LANE_EXTRACTION.md) · [简体中文](LANE_EXTRACTION.md)

> 本文档为韩语原版的翻译。

# 按轨道提取(laneData)详情 - 基于 sxtg2

本文档旨在让你“按原代码”理解从 `SXGTData.laneData` 中**按轨道(0~9)提取/分析/移除音符**的逻辑。

---

## 目录
1. [什么是 laneData？](#1-什么是-lanedata)
2. [按轨道访问 - 通用反射模式](#2-按轨道访问---通用反射模式)
3. [按轨道“提取”(读取/分析) - NoteDataExtractor](#3-按轨道提取读取分析---notedataextractor)
4. [按轨道“类型提取”(构造函数缓存) - SXGTDataHook](LANE_EXTRACTION_PART2.md#4-按轨道类型提取实际类型构造函数缓存---sxgtdatahook)
5. [按轨道“移除”(Clear/RemoveAt) - SXGTDataHook.ClearAllNotes](LANE_EXTRACTION_PART2.md#5-按轨道移除clearremoveat---sxgtdatahookclearallnotes)
6. [为什么轨道范围是 0~9？](LANE_EXTRACTION_PART2.md#6-为什么轨道范围是-09)
7. [调试检查表](LANE_EXTRACTION_PART3.md#7-调试检查表)
8. [性能优化建议](LANE_EXTRACTION_PART3.md#8-性能优化建议)
9. [总结](LANE_EXTRACTION_PART3.md#9-总结)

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

**文件**: `sxtg2-mod/Processors/NoteDataExtractor.cs`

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

---

## 续篇 (Part 2)

- [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)
- [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)
