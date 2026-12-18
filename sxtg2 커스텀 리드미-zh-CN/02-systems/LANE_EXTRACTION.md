[한국어](../../sxtg2%20커스텀%20리드미/02-systems/LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/LANE_EXTRACTION.md) · [简体中文](LANE_EXTRACTION.md)

> 本文档为韩语原版的翻译。

# 按轨道提取（`laneData`）详情 - 基于 sxtg2

本文档旨在以“贴近原代码”的方式，梳理从 `SXGTData.laneData` 中**按轨道（0~9）提取、分析与移除音符**的逻辑。*（涵盖后来已重构/移除的 `NoteDataExtractor` 与 `SXGTDataHook` 的历史参考文档）*

---

## 目录
1. [什么是 `laneData`？](#1-什么是-lanedata)
2. [按轨道访问 — 通用反射模式](#2-按轨道访问--通用反射模式)
3. [按轨道“提取”（读取/分析） — `NoteDataExtractor`](#3-按轨道提取读取分析--notedataextractor)
4. [按轨道“类型提取”（实际类型/构造函数缓存） — `SXGTDataHook`](#4-按轨道类型提取实际类型构造函数缓存--sxgtdatahook)
5. [按轨道“移除”（`Clear`/`RemoveAt`） — `SXGTDataHook.ClearAllNotes`](#5-按轨道移除clearremoveat--sxgtdatahookclearallnotes)
6. [为什么轨道范围是 0~9？](#6-为什么轨道范围是-09)
7. [调试检查表](#7-调试检查表)
8. [性能优化建议](#8-性能优化建议)
9. [总结](#9-总结)

---

## 1) 什么是 `laneData`？

### 结构说明

`SXGTData` 类内部的 `laneData` 字段是将游戏中的所有音符**按轨道分类存储**的核心数据结构。

**类型**：`Dictionary<int, List<NoteType>>`
- **键 (`int`)**：轨道编号（0~9，共 10 条轨道）
- **值 (`List`)**：放置在该轨道上的所有音符对象列表

### 视觉表示

```text
laneData
├─ [0] -> List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] -> List<Note> { ShortNote(200ms), ... }
├─ [2] -> List<Note> { ... }
├─ ...
└─ [9] -> List<Note> { ... }
```

### 关键要点

1. **类型多态性**：列表声明元素类型为基类（`Note`），实际实例为 `ShortNote`、`HoldNote` 等**派生类型**，需在运行时通过 `note.GetType()` 确认真实类型。
2. **轨道编号含义**：0~9 为游戏物理轨道位置；BMS 中 `#xxx1y` 的 `y` 对应轨道编号。
3. **时间顺序**：各轨道内通常按 `timing` 升序排列，必要时仍应显式排序。

---

## 2) 按轨道访问 — 通用反射模式

由于游戏代码可能经过混淆或随版本变化，无法在编译期静态引用类型/字段名，必须使用**运行时反射**动态访问。

```csharp
// Step 1: 获取 laneData 字段
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: 获取实际的 laneData 对象 (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: 查找 Dictionary 的索引器属性 (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: 获取指定轨道的音符列表
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

---

## 3) 按轨道“提取”（读取/分析） — `NoteDataExtractor`

**文件**：`sxtg2-mod/Processors/NoteDataExtractor.cs` *（代码整理时已移除）*

在不修改原始 `laneData` 的前提下遍历所有轨道的音符，提取 `timing`、`nType`、`nColor` 字段用于分析。
- 首个参数接收的是 `laneData` 本身而非 `sxgtData`。
- 按轨道使用独立 `try-catch` 隔离异常，避免单轨错误影响其他轨道。
- 通过 `Public | NonPublic | Instance` 标志兼容私有及混淆字段。

---

## 4) 按轨道“类型提取”（实际类型/构造函数缓存） — `SXGTDataHook`

**文件**：`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs` *（已合并至 `GameplayHooks.cs` 等）*

```text
原谱面中的音符
  -> 检查实际运行时类型 (note.GetType())
  -> 检查构造函数参数 (GetConstructors())
  -> 将类型与构造函数缓存到静态字段
  -> 后续创建自定义音符时复用
```

- 缓存字段：`_actualNoteType`、`_shortNoteType`、`_holdNoteType`、`_shortNoteConstructor`、`_holdNoteBasicConstructor`、`_holdNoteDurationConstructor`、`_holdNoteTickTimeConstructor`。

---

## 5) 按轨道“移除”（`Clear`/`RemoveAt`） — `SXGTDataHook.ClearAllNotes`

采用**两阶段安全移除**策略：
1. **第 1 阶段 (`Clear()`)**：一次性清空列表（快速）；若为只读或自定义集合导致残留，进入第 2 阶段。
2. **第 2 阶段 (`RemoveAt(0)`)**：在 `while (currentCount > 0)` 循环中始终移除索引 `0` 并重新校验 `Count`，避免越界与死循环。

---

## 6) 为什么轨道范围是 0~9？

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // 按轨道处理
}
```

**使用位置**：
- `NoteDataExtractor.cs`（`ExtractNoteData`，历史）
- `SXGTDataHook.cs`（`ClearAllNotes`，历史）
- [`CustomChartInjector.cs`](../../sxtg2-mod/Processors/CustomChartInjector.cs) — 音符注入

若将来需要支持超过 10 条轨道，可通过 `Dictionary.Keys` 动态求取最大轨道号。

### BMS 与轨道映射

| BMS 通道 | 含义 | `laneData` 轨道 |
|----------|------|-----------------|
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

- **轨道访问**：确认已找到 `laneData` 字段、非空且已获取 `Item` 索引器属性。
- **类型提取**：确认 `_actualNoteType`、`_shortNoteType`、`_holdNoteType` 与构造函数均已缓存。
- **音符移除**：确认所有轨道音符数归零，必要时已触发 `RemoveAt` 回退。
- **常见异常**：`NullReferenceException at laneData`（核对字段名/游戏版本）、`TargetInvocationException`（核对构造函数签名）、`ArgumentOutOfRangeException`（检查 `ContainsKey`）、`InvalidCastException`（核对实际类型）。

---

## 8) 性能优化建议

- 在循环外缓存 `FieldInfo`，减少重复反射调用。
- 跳过 `Count == 0` 的空轨道。
- 仅可对只读分析并行化，**切勿并行修改 `laneData`**。
- 复用 `object[] indexArgs = new object[1];` 数组以减少 GC 分配。

---

## 9) 总结

| 操作 | 负责类 | 核心方法 | 是否修改 `laneData` | 主要目的 |
|------|--------|----------|---------------------|----------|
| **类型信息收集** | `SXGTDataHook` | `ClearAllNotes` | ❌（读取前） | 运行时类型缓存 |
| **音符移除** | `SXGTDataHook` | `ClearAllNotes` | ✅（修改） | 删除原版音符 |
| **音符分析/提取** | `NoteDataExtractor` | `ExtractNoteData` | ❌（只读） | 统计/分析 |
| **自定义音符注入** | `CustomChartInjector` | `InjectNotes` | ✅（添加） | 添加 BMS 音符 |

1. **反射模式**：所有轨道访问均采用反射 + 索引器模式，适配混淆环境。
2. **类型提取**：运行时从实际对象提取类型与构造函数。
3. **安全移除**：两阶段安全移除（`Clear` → `RemoveAt(0)` 回退）。
4. **固定轨道范围**：0~9 对应 BMS 通道 `#xxx11`~`#xxx1A`。
5. **异常隔离**：按轨道 `try-catch` 独立处理，互不影响。
