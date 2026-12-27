[한국어](../../sxtg2%20커스텀%20리드미/02-systems/GAME_LOGIC.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/GAME_LOGIC.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/GAME_LOGIC.md) · [简体中文](GAME_LOGIC.md)

> 本文档为韩语原版的翻译。

# 游戏逻辑分析

本文档对 **Sixtar Gate: STARTRAIL** 游戏的实际逻辑进行分析，详细说明真实的游戏类型结构、音符生成过程、类型提取方式与执行时机等。

## 目录

1. [游戏类型结构](#游戏类型结构)
2. [`laneData` 结构](#lanedata-结构)
3. [音符生成过程](#音符生成过程)
4. [类型提取过程](#类型提取过程)
5. [执行时机](GAME_LOGIC_PART2.md#执行时机)
6. [主要方法调用顺序](GAME_LOGIC_PART2.md#主要方法调用顺序)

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

---

## 续篇 (Part 2)

- [GAME_LOGIC_PART2.md](GAME_LOGIC_PART2.md)
