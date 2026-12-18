[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_PARSING.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_PARSING.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/BMS_PARSING.md) · [简体中文](BMS_PARSING.md)

> 本文档为韩语原版的翻译。

# BMS 文件解析详情

本文档详细说明 BMS 文件的解析过程。*（注：本篇以 v1.5.0/v1.6.0 通过 `BmsTimeline` 新增 `#mmm02` 变拍、`#mmm03`/`#mmm08` BPM 变速、`#STOPxx`/`#mmm09` 及 3 位数 `#BPMxxx` 之前的基线解析器为准。）*

## 目录

1. [初始化与文件扫描](#初始化与文件扫描)
2. [BMS 文件解析详情](#bms-文件解析详情-1)
3. [Tick 计算](#tick-计算)
4. [时间计算逻辑](#时间计算逻辑)
5. [长条音符长度计算](#长条音符长度计算)
6. [保存解析结果](#保存解析结果)
7. [当前实现的限制](#当前实现的限制)

---

## 初始化与文件扫描

**位置：** `sxtg2-mod/Main/Main.BmsBootstrap.cs`、`sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs`

### 1. 准备 `hwa` 文件夹（重要）

旧版 `sxtg2` 实现**不会自动创建 `hwa` 文件夹**。  
因此用户需要在游戏安装目录中手动创建 `hwa` 文件夹（v1.6.2+ 会在启动时自动创建）。

- **路径**：`{游戏_安装_文件夹}/hwa`
- 若文件夹不存在，`Main.ScanAndParseBmsFiles()` 会静默退出（仅输出日志）。

### 2. BMS 文件扫描（+ 默认谱面选择）

`Main.ScanAndParseBmsFiles()` 会在以下位置查找 BMS 文件：

- **支持扩展名**：`*.bms`、`*.bme`、`*.bml`
- **搜索范围（重要）**：
  - `hwa` **根文件夹**：`TopDirectoryOnly`
  - `hwa` 下的**第一级专辑文件夹**：在每个文件夹内 `TopDirectoryOnly`
- **不进行递归搜索。**（但 `TextHook` 的基于 TrackId 搜索拥有独立逻辑）

### 3. BMS 文件解析（统计）与应用对象

`Main.ScanAndParseBmsFiles()` 会对找到的所有 BMS 执行以下操作：

- 通过 `BmsParser.ParseBmsFileWithStatistics(...)` 解析每个 BMS 文件
- 在日志中输出音符统计（总音符/普通/长条/开合以及尾音符缺失）
- 将“最先找到的文件”的解析结果设为**默认谱面**并存入 `CustomChartInjector.SetParsedBmsNotes(...)`

而在进入游玩时，还可能额外发生以下步骤：

- `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)` 会重新查找并解析符合当前曲目的 BMS，**覆盖** `CustomChartInjector.SetParsedBmsNotes(...)`。

---

## BMS 文件解析详情

**位置：** `sxtg2-mod/Loaders/BmsParser.cs`

解析过程按行读取并处理两种类型的行。

### 头部行解析（包含空格的行）

**格式：** `#KEY VALUE`（例如：`#BPM 120`、`#BPM01 180`）

```csharp
if (line.Contains(' '))
{
    var split = line.Substring(1).Split(new[] { ' ' }, 2);
    if (split.Length >= 2)
    {
        var key = split[0];
        var value = split[1];
        
        if (key.Contains("BPM"))
        {
            // 提取 BPM 信息
        }
    }
}
```

**处理内容：**

- `#BPM`：设置基础 BPM
  - 存入 `bpmDict["00"]`
  - 向 `dataList` 添加 `BpmData` 对象（`Tick=0`、`Freq=60/BPM`）
- `#BPMXX`：定义特定 BPM 索引（旧版仅保存未使用）
  - 存入 `bpmDict[XX]`

**参考：** 在旧基线实现中，**不检测 BPM 变化通道（03, 04, 08）**。仅解析头部的 `#BPMXX`，实际的 BPM 变化不会在音符数据通道中处理。*（v1.5.0+ 已通过 `BmsTimeline` 支持。）*

### 音符数据行解析（包含冒号的行）

**格式：** `#MMMCC:数据` 或 `#CC:数据`
- `MMM`：Measure（小节）编号（3 位，可选）
- `CC`：Channel（通道）编号（2 位）
- `数据`：十六进制音符数据（每 2 位一组读取）

**解析过程：**

1. **提取 Measure 与 Channel**
   ```csharp
   // 5 位及以上：measure + channel（例：00116）
   if (channel.Length >= 5)
   {
       var measureStr = channel.Substring(0, channel.Length - 2);
       var channelNum = channel.Substring(channel.Length - 2);
       if (int.TryParse(measureStr, out int m))
       {
           measure = m;
       }
   }
   // 2 位：仅 channel（无 measure，按 measure=0 处理）
   else if (channel.Length >= 2)
   {
       var channelNum = channel.Substring(channel.Length - 2);
       measure = 0;
   }
   ```

2. **通道过滤（重要）**
   - 支持通道：11, 12, 13, 14, 15, 16, 18
   - **例外地也会处理通道 04, 05 行。**
   - 其余通道（按旧版包含 BPM 变化通道 03, 08）在基线实现中被忽略。
   - 音符值 04, 05 **（在被处理的行内）** 会被识别为 OPEN/CLOSE 音符并转换为轨道 9。

3. **音符数据解析**（`ParseNoteData()`）
   - 每 2 位读取数据提取音符值
   - `00` 为空槽位，忽略
   - 对每颗音符：
     - **Tick 计算**：`tick = measure + (i / objLength)`
     - **时间计算**：调用 `CalculateTime(tick, dataList)`
     - **音符类型判断**：通过 `NoteTypeMapping` 将音符值（01, 02, 03, 04, 05）转换为 `NoteType`
     - **轨道映射**：使用 `LaneMapping` 将 BMS 通道转换为游戏轨道
     - **OPEN/CLOSE 音符**：强制设为轨道 9

**轨道映射：**
```text
BMS 通道 -> 游戏轨道
16 -> 0
11 -> 1
12 -> 2
13 -> 3
14 -> 4
15 -> 5
18 -> 6
音符值 04/05 -> 9（开合音符：仅限处理目标通道）
```

**音符类型映射：**
```text
BMS 音符值 -> NoteType
01 -> Normal（普通音符）
02 -> Long（长条起始）
03 -> HoldEnd（长条结束）
04 -> Open（开音符）
05 -> Close（合音符）
```

---

## Tick 计算

**位置：** `BmsParser.ParseNoteData()`

```csharp
// tick 计算：measure + measure 内位置 (0.0 ~ 1.0)
var tick = (float)measure + ((float)(i / 2) / objLength);
```

**说明：**
- `measure`：小节号（整数）
- `i`：数据字符串内索引（每 2 位读取，故 `i / 2` 为槽位索引）
- `objLength`：measure 的总槽位数（数据长度 / 2）
- `tick`：以 measure 为单位的浮点值
  - 例：measure 1 的第一个槽位 = `1.0`
  - 例：measure 1 的中间槽位 = `1.5`
  - 例：measure 2 的最后一个槽位 = `2.999...`

---

## 时间计算逻辑

**位置：** `BmsParser.CalculateTime()`

将 BMS 文件中的音符位置（`tick`）转换为实际时间（秒）的核心逻辑。

### 基本概念

- BMS 中音符位置由 `measure`（小节）和 `measure 内位置` 表示
- `tick = measure + (measure 内位置 / measure 长度)`
- 例：measure 1 的中点 = `1.5` tick
- **1 measure = 4 beats**（基于 4/4 拍）

### BPM 处理

```csharp
// 基础 BPM 设置（#BPM 头部）
var bpm = float.Parse(value);
var freq = 60f / bpm; // 四分音符每拍时长（计算时乘以 4f 换算为小节时长）
```

**重要：** 在该公式中 `freq` 为 1 拍的秒数（`60f / bpm`），换算为小节时再乘以 `4f`。

### 时间计算算法

**1. 无 BPM 数据时：**
```csharp
if (dataList.Count == 0)
{
    return tick * 0.4f; // 默认时间计算（1 measure = 4 beats）
}
```

**2. 无 BPM 变化时：**
```csharp
var data = dataList.FindAll(d => d.Tick < tick);
if (data.Count == 0)
{
    // 若无 BPM 变化则使用第一个 BPM
    var firstBpm = dataList[0];
    time = tick * 4f * firstBpm.Freq; // 1 measure = 4 beats
    return time;
}
```

**3. 存在 BPM 变化时：**

基线实现使用如下算法：

```csharp
// 查找小于当前 tick 的 BPM 变化
var data = dataList.FindAll(d => d.Tick < tick);

// 倒序遍历并累加各 BPM 区间的时长
for (var j = data.Count - 1; j >= 0; j--)
{
    var obj = data[j];
    var offset = 0f;
    var freq = obj.Freq;
    
    // 计算与前一 BPM 变化点的 offset
    if (j - 1 >= 0)
    {
        var prevObj = data[j - 1];
        offset = prevObj.Tick - obj.Tick;
    }
    
    // 最后一段计算到当前 tick 为止
    else
    {
        offset = tick - obj.Tick;
    }
    
    // 将 offset 换算为拍数并计算时间
    time += offset * 4f * freq;
}
```

**具体示例（基准值）：**
```text
基础 BPM: BASE_BPM (freq = 60/BASE_BPM)
中间 BPM: FAST_BPM (freq = 60/FAST_BPM)

若音符位于 measure 3.5：
- 前段区间：base BPM 区间累计时间
- 后段区间：变速后 BPM 区间累计时间
- 总时间：各区间时间之和
```

**参考：** 在旧基线实现中，BPM 变化仅按 measure 粒度处理，无法检测音符数据通道（03, 04, 08）中的 BPM 变化。

---

## 长条音符长度计算

**位置：** `BmsParser.CalculateHoldNoteLengths()`

解析完成后，计算长条音符的长度。

### 普通长条音符（02-03 配对）

1. 按轨道分组音符
2. 按时间顺序排序
3. 在每条轨道中：
   - 找到 `02`（长条起始）音符时
   - 在同一轨道中寻找下一个 `03`（长条结束）音符
   - 长度 = `endNote.Time - note.Time`
   - 保存至 `note.Length`
   - `03` 音符随后被移除

**重要：** `09` 音符不作为长条处理，仅将 `02-03` 配对视为长条。

### 事件长条音符（04-05 配对）

1. 仅在轨道 9 处理（OPEN/CLOSE 音符全部使用轨道 9）
2. 找到 `04`（OPEN）音符时
3. 在同一轨道中寻找下一个 `05`（CLOSE）音符
4. 长度 = `closeNote.Time - openNote.Time`
5. 保存至 `openNote.Length`
6. `05` 音符随后被移除

### 移除结束音符

```csharp
// 计算长度后移除 HoldEnd 与 Close 音符（使其不在游戏中显示）
notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
```

长条结束音符（`03`、`05`）仅用于计算长度，不会在实际游戏中显示。

---

## 保存解析结果

**位置：** `sxtg2-mod/Main/Main.BmsBootstrap.cs` → `ScanAndParseBmsFiles()`、`sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs` → `ParseAndInjectBms(...)`

```csharp
// 保存解析后的音符供自制谱面注入使用
sxtg2.Processors.CustomChartInjector.SetParsedBmsNotes(parsedNotes);
```

解析后的音符列表会保存在 `CustomChartInjector` 中，随后注入游戏的 `SXGTData`。

**`ParsedNote` 结构：**
```csharp
public class ParsedNote
{
    public float Time { get; set; }        // 时间（秒）
    public int Lane { get; set; }          // 游戏轨道 (0-6, 9)
    public NoteType NoteType { get; set; } // 音符类型
    public float Length { get; set; }      // 长条音符长度（秒）
    public string OriginalNoteValue { get; set; } // 原始音符值 (01, 02, 03 等)
}
```

---

## 当前实现的限制

*（v1.5.0/v1.6.0 之前的历史限制）*

### 1. 不支持 BPM 变化通道
- 不检测通道 03, 04, 08（BPM 变化通道）
- 虽解析头部的 `#BPMXX`，实际仅使用基础 BPM
- 不支持按小节的 BPM 变化

### 2. 仅使用单一 BMS 文件
- 初始化时（`Main.ScanAndParseBmsFiles`）会将**最先找到的 BMS 设为“默认谱面”**。
- 但在实际游玩中，可通过 `TextHook/ManagerPlayHook` 路径**按曲目重新查找并解析 BMS 来覆盖**。
  - 即并非“永远只用第一个文件”，**最终会根据进入游玩时所选曲目动态切换**。

### 3. 扫描范围受限
- 初始化时的扫描仅以 `TopDirectoryOnly` 查找 `hwa` 根目录 + 第一级专辑文件夹（不递归）。
- 基于 TrackId 的搜索（`TextHook`）采用另一套逻辑可查找更广范围，但同样遵循“精确文件名（`trackId.*`）优先 + 回退”规则。

### 4. 不支持 BMS 扩展功能
- 不处理 STOP 通道、BGA 通道等
- 仅处理音符通道

### 5. 文件编码
- 旧版未做特殊编码处理（新版已显式使用 UTF-8）
- 建议使用 UTF-8 或 Shift-JIS
- 若存在韩文文件名或注释，旧版中可能出现编码问题

---

## 相关文档

- [GAME_LOGIC.md](GAME_LOGIC.md)：游戏逻辑分析与音符生成过程
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md)：实现细节与 Hook 过程
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md)：综合参考文档
