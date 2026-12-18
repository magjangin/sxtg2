[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_FORMAT.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_FORMAT.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/BMS_FORMAT.md) · [简体中文](BMS_FORMAT.md)

> 本文档为韩语原版的翻译。

# 📄 BMS 文件格式

**BMS 文件格式详细规范**

---

## 文件结构

```bms
#PLAYER 1
#GENRE Dance
#TITLE Sample Song
#ARTIST Test Artist
#BPM 120
#PLAYLEVEL 5

#WAV01 kick.wav
#WAV02 snare.wav
#BMP01 bg.bmp

#00111:01010000
#00112:00020300
#00116:01000100
```

---

## 头部命令

### 元数据

```bms
#PLAYER 1          # 玩家数（1 或 2）
#GENRE Dance       # 曲风
#TITLE Song Name   # 曲目标题
#ARTIST Artist     # 曲师
#PLAYLEVEL 5       # 难度等级
```

### BPM 设置

```bms
#BPM 120           # 基础 BPM
#BPM01 180         # BPM 索引 01 = 180
#BPM02 140         # BPM 索引 02 = 140
```

**实现：**
```csharp
if (key == "BPM")
{
    if (value.Length == 2) // #BPMXX
    {
        var index = value.Substring(0, 2);
        var bpm = float.Parse(value.Substring(2));
        bpmDict[index] = bpm;
    }
    else // #BPM
    {
        var bpm = float.Parse(value);
        bpmDict["00"] = bpm;
        
        // 添加到 dataList
        dataList.Add(new BpmData 
        { 
            Tick = 0, 
            Freq = 60f / bpm 
        });
    }
}
```

### 资源定义

```bms
#WAV01 kick.wav    # 音源 01
#WAV02 snare.wav   # 音源 02
#WAVZZ bass.wav    # 音源 ZZ（36 进制）

#BMP01 bg.bmp      # 图像 01
#BMP02 layer.bmp   # 图像 02
```

**参考：** `sxtg2` 会忽略资源定义。

---

## 数据行

### 基本格式

```text
#MMMCC:数据

MMM: Measure（小节号，3 位，可选）
CC:  Channel（通道号，2 位）
数据: 十六进制值（每 2 位一组）
```

### 示例

```bms
#00111:01010000
  ^^^   ^^^^^^^^
  │││   └─ 数据（01, 01, 00, 00）
  ││└─ 通道 11
  └┴─ 小节 001

#16:0203
 ^  ^^^^
 │  └─ 数据（02, 03）
 └─ 通道 16（省略小节 = 000）
```

---

## 通道定义

### 音符通道（支持）

```text
11: P1 轨道 1 -> 游戏轨道 1
12: P1 轨道 2 -> 游戏轨道 2
13: P1 轨道 3 -> 游戏轨道 3
14: P1 轨道 4 -> 游戏轨道 4
15: P1 轨道 5 -> 游戏轨道 5
16: P1 轨道 6 -> 游戏轨道 0
18: P1 轨道 7 -> 游戏轨道 6
```

**实现：**
```csharp
private static readonly Dictionary<int, int> LaneMapping = new Dictionary<int, int>
{
    { 16, 0 },
    { 11, 1 },
    { 12, 2 },
    { 13, 3 },
    { 14, 4 },
    { 15, 5 },
    { 18, 6 }
};
```

### BGA 通道（忽略）

```text
01: BGA 基础层
02: BGA 图层 1
03: BGA 图层 2
04: BGA Poor
```

### BPM 变化通道（早期不支持 — v1.5.0+ 通过 `BmsTimeline` 支持）

```text
03: BPM 变化（十六进制）
08: Extended BPM 变化
```

### STOP 通道（早期不支持 — v1.6.0+ 通过 `BmsTimeline` 支持）

```text
09: STOP 序列
```

---

## 音符值

### 普通音符

```text
01: 普通音符 -> SHORT
00: 空槽位
```

### 长条音符

```text
02: 长条起始 -> HOLD
03: 长条结束（已移除）
```

**示例：**
```bms
#00111:02000300
        ^    ^
        │    └─ 长条结束（槽位 2）
        └─ 长条起始（槽位 0）
```

### 开合音符（OPEN/CLOSE）

```text
04: OPEN -> HOLD（轨道 9）
05: CLOSE（已移除）
```

**示例：**
```bms
#00104:04000500
        ^    ^
        │    └─ CLOSE（槽位 2）
        └─ OPEN（槽位 0）
```

---

## Tick 计算

```text
tick = measure + (槽位索引 / 总槽位数)
```

**示例：**
```bms
#00116:01020304
```

- Measure：`001`
- 数据长度：`8`（4 个值 × 2 位）
- 总槽位：`4`

```text
槽位 0 (01): tick = 1 + (0 / 4) = 1.000
槽位 1 (02): tick = 1 + (1 / 4) = 1.250
槽位 2 (03): tick = 1 + (2 / 4) = 1.500
槽位 3 (04): tick = 1 + (3 / 4) = 1.750
```

**实现：**
```csharp
var objLength = data.Length / 2; // 总槽位数

for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2);
    if (noteValue == "00") continue;
    
    var slotIndex = i / 2;
    var tick = (float)measure + ((float)slotIndex / objLength);
    
    // ...
}
```

---

## 时间计算

```text
time = tick × 4 × (60 / BPM)
```

**示例：**
```text
BPM: 120
tick: 1.25

time = 1.25 × 4 × (60 / 120)
     = 1.25 × 4 × 0.5
     = 2.5 秒
```

**实现：**
```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    var data = dataList.FindAll(d => d.Tick < tick);
    if (data.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    float time = 0f;
    for (var j = data.Count - 1; j >= 0; j--)
    {
        var obj = data[j];
        var offset = (j == 0) ? tick - obj.Tick : data[j - 1].Tick - obj.Tick;
        time += offset * 4f * obj.Freq;
    }
    
    return time;
}
```

---

## 文件示例

### 简单 BMS

```bms
#BPM 120
#TITLE Simple Song

#00111:01010000
#00112:00020300
#00116:01000100
```

### 包含长条音符

```bms
#BPM 140
#TITLE Hold Test

#00111:02000000
#00111:00000300
#00112:01010101
```

### 包含开合音符

```bms
#BPM 160
#TITLE Open Test

#00104:04000000
#00104:00000500
#00111:01010101
```

---

## 解析顺序

```text
1. 读取文件
   ↓
2. 逐行处理
   ├─ 头部？ -> 保存 BPM / 元数据
   └─ 数据？ -> 解析音符
   ↓
3. 音符排序（按时间顺序）
   ↓
4. 长条音符配对
   ↓
5. 移除结束音符
   ↓
6. 校验与统计
```

**实现：**
```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    var lines = File.ReadAllLines(filePath);
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 1. 逐行解析
    foreach (var line in lines)
    {
        if (line.StartsWith("#"))
        {
            if (line.Contains(" "))
                ParseHeader(line, bpmDict, dataList);
            else if (line.Contains(":"))
                ParseNoteData(line, notes, dataList, bpmDict);
        }
    }
    
    // 2. 排序
    notes = notes.OrderBy(n => n.Time).ToList();
    
    // 3. 长条配对
    CalculateHoldNoteLengths(notes);
    
    // 4. 统计
    LogStatistics(notes);
    
    return notes;
}
```
