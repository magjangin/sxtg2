[한국어](../../sxtg2%20커스텀%20리드미/02-systems/NOTE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/NOTE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/NOTE_SYSTEM.md) · [简体中文](NOTE_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🎵 音符系统

**音符创建、转换、注入、皮肤与视觉演出系统**

---

## 音符类型

```csharp
// ParsedNote (BMS -> 中间格式)
public class ParsedNote
{
    public float Time { get; set; }        // 秒为单位
    public int Lane { get; set; }          // 0-9
    public NoteType NoteType { get; set; } // Normal, Long, Open
    public float Length { get; set; }      // 长条长度
}

// 游戏音符
RhythmGame.ShortNote  // 普通音符
RhythmGame.HoldNote   // 长条音符
```

---

## 音符创建

### 创建 `ShortNote`

```csharp
public static object CreateShortNote(ParsedNote parsed)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    // 创建
    var note = constructor.Invoke(new object[] { 
        parsed.Time, 
        parsed.Lane 
    });
    
    // 设置字段
    SetField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetField(note, "nColor", GetNoteColor(parsed.Lane));
    SetField(note, "targetLane", parsed.Lane);
    SetField(note, "timing", parsed.Time);
    
    return note;
}
```

### 创建 `HoldNote`

```csharp
public static object CreateHoldNote(ParsedNote parsed)
{
    var type = TypeCache.HoldNoteType;
    
    // 查找构造函数（接收 duration 的版本）
    var constructor = type.GetConstructor(new[] { 
        typeof(float),  // timing
        typeof(object), // nType
        typeof(object), // nColor
        typeof(int),    // targetLane
        typeof(float)   // duration
    });
    
    // 创建
    var note = constructor.Invoke(new object[] { 
        parsed.Time,
        GetEnumValue("NoteType", "HOLD"),
        GetNoteColor(parsed.Lane),
        parsed.Lane,
        parsed.Length
    });
    
    // 生成 tickTime
    var tickTime = GenerateTickTimeArray(parsed.Time, parsed.Length);
    SetField(note, "tickTime", tickTime);
    SetField(note, "tickLength", tickTime.Length);
    SetField(note, "tickJudge", new bool[tickTime.Length]);
    SetField(note, "isFinished", false);
    SetField(note, "isHeadJudged", false);
    SetField(note, "elapsedTick", 0);
    
    return note;
}
```

---

## `tickTime` 生成

```csharp
public static float[] GenerateTickTimeArray(float timing, float duration)
{
    const float FIRST_TICK_OFFSET = 0.188f;
    const float TICK_INTERVAL = 0.094f;
    
    var tickList = new List<float>();
    var endTime = timing + duration;
    var currentTime = timing + FIRST_TICK_OFFSET;
    
    while (currentTime < endTime)
    {
        tickList.Add(currentTime);
        currentTime += TICK_INTERVAL;
    }
    
    return tickList.ToArray();
}

// 示例
// timing = 91.5, duration = 1.5
// tickTime = [91.688, 91.782, 91.876, ..., 92.813]
```

---

## 音符颜色规则

```csharp
public static object GetNoteColor(int lane)
{
    // OPEN/CLOSE（轨道 9）
    if (lane == 9)
        return GetEnumValue("NoteColor", "OPEN");
    
    // RED（轨道 4, 5）
    if (lane == 4 || lane == 5)
        return GetEnumValue("NoteColor", "RED");
    
    // BLUE（其余）
    return GetEnumValue("NoteColor", "BLUE");
}
```

---

## 音符注入

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    if (_parsedBmsNotes == null || _parsedBmsNotes.Count == 0)
        return;
    
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);
    
    // 按轨道分组
    var notesByLane = _parsedBmsNotes
        .GroupBy(n => n.Lane)
        .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Time).ToList());
    
    // 注入到各轨道
    foreach (var kvp in notesByLane)
    {
        int lane = kvp.Key;
        var notes = kvp.Value;
        
        var laneList = laneData[lane];
        laneList.Clear();
        
        foreach (var parsed in notes)
        {
            object gameNote;
            
            if (parsed.NoteType == NoteType.Normal)
                gameNote = CreateShortNote(parsed);
            else
                gameNote = CreateHoldNote(parsed);
            
            laneList.Add(gameNote);
        }
        
        MelonLogger.Msg($"轨道 {lane}: 注入 {notes.Count} 颗音符");
    }
}
```

---

## 音符配对（长条）

```csharp
public static void MatchHoldNotes(List<ParsedNote> notes)
{
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // 长条起始 (02)
            if (note.NoteType == NoteType.Long)
            {
                // 查找下一个 HoldEnd (03)
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var endNote = laneNotes[j];
                    
                    if (endNote.NoteType == NoteType.HoldEnd)
                    {
                        // 计算长度
                        note.Length = endNote.Time - note.Time;
                        
                        // 移除结束音符
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
            
            // OPEN (04)
            else if (note.NoteType == NoteType.Open)
            {
                // 查找下一个 CLOSE (05)
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var closeNote = laneNotes[j];
                    
                    if (closeNote.NoteType == NoteType.Close)
                    {
                        note.Length = closeNote.Time - note.Time;
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
        }
    }
    
    // 移除 HoldEnd 和 Close 音符
    notes.RemoveAll(n => 
        n.NoteType == NoteType.HoldEnd || 
        n.NoteType == NoteType.Close
    );
}
```

---

## 音符校验

```csharp
public static bool ValidateNote(ParsedNote note)
{
    // 时间校验
    if (note.Time < 0)
    {
        MelonLogger.Warning($"无效时间: {note.Time}");
        return false;
    }
    
    // 轨道校验
    if (note.Lane < 0 || note.Lane > 9)
    {
        MelonLogger.Warning($"无效轨道: {note.Lane}");
        return false;
    }
    
    // 长条长度校验
    if ((note.NoteType == NoteType.Long || note.NoteType == NoteType.Open) 
        && note.Length <= 0)
    {
        MelonLogger.Warning($"无效长条长度: {note.Length}");
        return false;
    }
    
    return true;
}
```

---

## 音符排序

```csharp
public static void SortNotes(List<ParsedNote> notes)
{
    // 按时间 -> 轨道顺序排序
    notes.Sort((a, b) =>
    {
        int timeCompare = a.Time.CompareTo(b.Time);
        if (timeCompare != 0)
            return timeCompare;
        
        return a.Lane.CompareTo(b.Lane);
    });
}
```

---

## 音符统计

```csharp
public static void LogNoteStatistics(List<ParsedNote> notes)
{
    var total = notes.Count;
    var normal = notes.Count(n => n.NoteType == NoteType.Normal);
    var hold = notes.Count(n => n.NoteType == NoteType.Long);
    var open = notes.Count(n => n.NoteType == NoteType.Open);
    
    MelonLogger.Msg($"=== 音符统计 ===");
    MelonLogger.Msg($"总音符: {total}");
    MelonLogger.Msg($"普通: {normal}");
    MelonLogger.Msg($"长条: {hold}");
    MelonLogger.Msg($"开合: {open}");
    
    // 按轨道统计
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"轨道 {group.Key}: {group.Count()} 颗");
    }
}
```

---

## 音符调试

```csharp
public static void LogNoteDetails(object note)
{
    var type = note.GetType();
    
    MelonLogger.Msg($"=== {type.Name} ===");
    
    // 主要字段
    var timing = GetField(note, "timing");
    var lane = GetField(note, "targetLane");
    var nType = GetField(note, "nType");
    var nColor = GetField(note, "nColor");
    
    MelonLogger.Msg($"Timing: {timing}");
    MelonLogger.Msg($"Lane: {lane}");
    MelonLogger.Msg($"Type: {nType}");
    MelonLogger.Msg($"Color: {nColor}");
    
    // 长条音符附加信息
    if (type.Name.Contains("HoldNote"))
    {
        var duration = GetField(note, "duration");
        var tickTime = GetField(note, "tickTime") as float[];
        
        MelonLogger.Msg($"Duration: {duration}");
        MelonLogger.Msg($"TickTime Length: {tickTime?.Length}");
        
        if (tickTime != null && tickTime.Length > 0)
        {
            MelonLogger.Msg($"First Tick: {tickTime[0]}");
            MelonLogger.Msg($"Last Tick: {tickTime[tickTime.Length - 1]}");
        }
    }
}
```

---

## 音符皮肤（自定义精灵）

上述内容介绍将 BMS 数据转换并注入为游戏音符对象的流程，本节则介绍对已生成音符替换**视觉皮肤**的独立功能（原从 `InventoryPopup` 模组移植，`H:\source\repos\InventoryPopup`）。

### Hook 点

在 `RhythmGame.NoteGenerator.Generate(LaneIndex, Note)` 的 Postfix 中接收返回的 `RG_NoteObject` 并处理。由于项目不直接引用 `Assembly-CSharp`，故以 `object` 接收并通过反射访问 `RectTransform` 字段。

```csharp
// RhythmGame.RG_NoteObject 的实际字段（基于反编译）
[SerializeField] private RectTransform shortNote;    // 主音符本体
[SerializeField] private RectTransform holdTexture;   // 长条躯干
[SerializeField] private RectTransform tailNote;      // 长条末端
```

### 处理顺序（`Hooks/GameplayHooks.cs` 中的 `NoteSpriteHook`）

若 `config.txt` 中 `CustomNotes=0`，则完全跳过以下过程（连渲染器恢复的 `SetNativeSize` 也不执行，与原版完全一致）。配置会在进入游玩场景时重新读取，从下一首起生效。

1. 从 `Generate` 返回值（`RG_NoteObject`）读取 `gameObject` 名称（例如 `_Blue(Clone)`、`Default_Blue(Clone)`），提取音符类型（`Blue`/`Red`/`Gate`）（`CustomNoteSpriteLoader.ExtractNoteType`）。由于名称末尾带 `(Clone)`，因此不按下划线位置截断，而是按是否包含 `_blue`/`_red`/`_gate`（忽略大小写）判断。
2. 通过反射获取 `shortNote`/`tailNote`/`holdTexture` 字段并替换 `Image.sprite`。
   - `shortNote`：无回退（仅 Gate 回退到 Blue）
   - `tailNote`/`holdTexture`：按 `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 共用名顺序查找，全无则不应用
3. 调用 `NoteRendererRecovery.RecoverNoteRenderer` 执行 `Image.SetNativeSize()` + `SetAllDirty()`，解决替换精灵后 UI 未立即刷新的问题。

### 精灵来源

`CustomNoteSpriteLoader` 读取 `{游戏安装文件夹}\CustomNotes\*.png`，通过 `Sprite.Create` 转换后按文件名（忽略大小写）缓存。文件夹规则见 `01-user-guide/INSTALL_AND_LAYOUT.md` 第 5 节。`Thumbnail.png` 不参与音符匹配，仅用于背包列表槽位图标。

示例图片位于 [`note-skins/`](../../sxtg2%20커스텀%20리드미/02-systems/note-skins/)。`blue.png`/`red.png` 为基础音符头图片，`눈송이`（雪花）、`왓카`（WACCA）、`컬러풀`（多彩）为完整皮肤示例（红/蓝一对）。

### 背包音符皮肤条目（`Features/CustomNoteSkinFeature.cs`，2026-10-12 新增）

游戏的音符皮肤来自从 `InventoryItem` CSV 读取的 `Util.items["NoteSkin"]` 列表，选中后会将 ID 写入 `userData.noteSkin`。游玩时根据该 ID 查找音符预制体文件夹（`Util.GetNoteSkinDir` → `Rhythm Game Part/PlayScene/NoteSkin/{ID}/`）和击打特效（`Lane.PlayShortEffect(noteSkinName)` → 动画状态机状态名）。因此若 `userData.noteSkin` 中残留非真实皮肤 ID，会导致预制体为 null 且特效失效，卸载模组后亦然。

- **添加条目**：在 `Setter_NoteSkin.OnInitialize` Prefix 中，只要存在任意音符 PNG 就在列表末尾添加 ID 为 `sxtg2Custom` 的条目。名称与说明由 `CSVParser.GetLocalizedString` Prefix 仅针对 `NoteSkin_sxtg2Custom_*` 键作答（KR/JP/EN）。缩略图由 `InventoryItemInfo.GetThumbnailSprite` Prefix 提供（`Thumbnail.png`，缺失则回退为原版问号图标）。
- **装备状态由 config 记住**：光标移到自定义项时原版代码会写入 `userData.noteSkin = "sxtg2Custom"`，但 `ChangeCursorDelta` Finalizer 会立即将其恢复为底板皮肤 `Default` 并向 `config.txt` 写入 `CustomNotes=1`。切到其他皮肤则写 `CustomNotes=0`。因此存档中始终只留真实皮肤 ID。作为安全保护，`UserAccountModule.SaveUserData` Prefix 与 `Util.GetNoteSkinDir` Prefix 也会将自定义 ID 转为 `Default`。
- **重新打开时**：原版 `OnInitialize` 会将光标对准 `userData.noteSkin`（即 `Default`）。此时即便触发 `ChangeCursorDelta(0)` 也不会改动 `CustomNotes`（初始化标志保护），随后在 Postfix 中若已装备自定义皮肤，则按原版相同顺序（`SelectIndex` → `ChangeCursorDelta(0)`）将光标移到自定义条目。
- **预览**：`InventoryPopup.RefreshNoteGenerate(string)` Prefix 将自定义 ID 转为 `Default` 以便加载预制体，随后仅对在背包 `currentGear` 下触发 `RG_NoteObject.SetTiming` 的音符应用 `NoteSpriteHook.ApplyCustomSkin`（与游玩音符共用同一函数）。打开背包时（无参调用）若已装备自定义皮肤则显示自定义样式。
- **选曲确认窗**：`ConfirmWindow.RefreshItemInfo` Postfix 在装备自定义皮肤时将音符栏图标与名称替换为自定义样式。
- 由于底板皮肤是 `Default`，缺少 PNG 的音符（如白色音符）与击打特效均来自 `Default`。若仍沿用旧版方式仅在 `config.txt` 中设置 `CustomNotes=1` 而当前装备着其他皮肤（未经过背包操作），则会直接叠加在该皮肤之上。

---

## 音符抖动效果（`NoteSway`，2026-07-27 新增）

音符如雪花般左右摇曳下落的纯视觉特效。通过 `SaveCustomKey/config.txt` 中的 `NoteSway` 项开启（默认关闭）。实现位于 `Hooks/GameplayHooks.cs` 中的 `NoteSwayHook`。

### 为什么推动根节点

原版 `RG_NoteObject.CalculatePosition(curTime)` 将 **`x` 始终固定为 `0`**，只设置子对象的 `y`：

```csharp
shortNote.anchoredPosition = new Vector3(0f, num, 0f);
if (Duration != 0f)
{
    holdMask.sizeDelta        = (x, num2 - num);           // 长度 = 尾y - 头y
    holdMask.anchoredPosition = (0, num + (num2-num)/2);   // 中心
    holdTexture.anchoredPosition = (0, -holdMask.y + 450); // 抵消遮罩移动
    tailNote.anchoredPosition = (0, num2);
}
```

长条躯干是一个**单一 `RectTransform` 矩形**，无法弯成 S 形。因此采用推动 `RG_NoteObject` **根 `RectTransform`** 整体移动的方式，而非移动子对象。

- 头、躯干、尾作为一个刚性整体移动（用户已确认新版游戏本身的特效也是僵直长条整体移动）。
- 若只横向移动 `holdMask`，其中的 `holdTexture` 会相对错位，看起来花纹向反方向滑动（原版在 y 轴上正是做了该抵消）。移动根节点时遮罩与纹理同步移动，不会产生此问题。
- 游戏不会修改根节点的 `x`。`ForceSetPosition` 是唯一操作根节点的方法，但当前版本中**无任何调用点**。因此首次观测时将 `x` 捕获为基准点（`BaseX`）是安全的。

### 抖动公式

```text
offset = amplitude * sin(curTime * speed * 2π + phase)
```

- `curTime` 为曲目进行时间（而非 `Time.time`），因此暂停时抖动也会随之暂停。
- `phase` 为 `Mathf.Repeat(Timing * 12.9898f, 2π)` — 以 `Timing` 为种子分散每颗音符的相位，具有确定性，重试轨迹完全相同。
- 若开启 `NoteSwayDamping`，振幅会从抵达判定线前 `NoteSwayDampingTime` 秒起收敛至 0。音符在屏幕上方飘舞，临近击打时回到原位，不影响准确度。

### 与判定的关系

判定由 `RG_PS_Judgement.TryJudgeShortNote` 仅对比 `Note.timing` 与时间，不看屏幕位置。因此无论振幅多大，该特效**对判定没有任何影响**。

### 注意

若 `Lane` 预制体挂有 `RectMask2D`，振幅过大时超出轨道的音符会被裁剪。由于这是预制体配置，无法从代码检查，请从默认值（`12px`）开始边看实机画面边微调。

状态（`BaseX`/`Phase`）按音符实例 ID 缓存，场景切换时通过 `NoteSwayHook.Reset()` 清空。

---

## 音符速度混乱（`NoteSpeedChaos`，2026-07-27 新增）

为每颗音符赋予不同下落速度倍率的**挑战用**功能。通过 `SaveCustomKey/config.txt` 的 `NoteSpeedChaos` 开启（默认关闭）。实现位于 `Hooks/GameplayHooks.cs` 中的 `NoteSpeedChaosHook`。

### 为何定位为“挑战用”

原版位置公式对所有音符使用相同的 `noteSpeed`：

```csharp
y = Max((Timing - curTime) * noteSpeed * 2.5f, 0f)
```

若对不同音符施加不同倍率，**音符之间会互相超车**。例如给 10 秒的音符 1.8 倍速、给 12 秒的音符 0.6 倍速，后击打的音符在屏幕上反而会画在更下方。这是旨在提升读谱难度的预期效果，但需注意**这与正常的 SV（变速）不同**。

规范的 SV 并非按音符设倍率，而是为整首曲子构建唯一的累计距离函数 `F(t)`，按 `y = (F(Timing) - F(curTime)) * 2.5f` 计算。由于 `F` 单调递增，音符顺序绝不会颠倒；斜率为 0 即 STOP，负斜率即倒滚。由于当时自制曲目未使用 BPM 变化，因此未实现 SV。

### 长条处理

由于原版在 `holdMask.sizeDelta.y` 中存入 `尾y - 头y`，因此对头部和长度施加相同倍率，并将尾部重新设为 `头部 + 长度`。快的长条看起来细长，慢的长条看起来短粗。移动遮罩后，也需按原版公式重新施加 `holdTexture` 抵消（`-holdMask.y + holdTextureYOffset`），避免花纹反向滑动。

### 调整音符提前生成时间

`NoteGenerator.CheckNoteGenerate` **与速度无关**，始终按固定提前时间生成音符：

```csharp
private readonly float notePreGenerateTime = 3f;
if (_curTime + notePreGenerateTime >= note.timing) { Generate(...); }
```

倍率小于 1（更慢）的音符在生成时刻本该已处于屏幕内部，若不处理会凭空冒出。因此需在 `NoteGenerator.Start` Postfix 中将 `notePreGenerateTime` 延长至 `3 / 最低倍率`。虽然它是 `private readonly`，但属于实例字段，反射 `SetValue` 可以生效。

### 倍率决定方式

- `NoteSpeedChaosPerLane=0`：以 `Timing` 为种子，每颗音符不同倍率（完全混乱）
- `NoteSpeedChaosPerLane=1`：以父级 `NoteGroup`（轨道）实例 ID 为种子，按轨道设置不同倍率。同轨道内保持顺序，仍具备可读性。

基于种子且具备确定性，重试时图案一致。若配置中写了 `Min > Max`，加载配置时会自动交换两者。

### 与判定的关系

与 `NoteSway` 相同，判定仅比对 `Note.timing` 与时间，因此**准确度本身不受影响**，难度提升纯粹源于读谱难度。

---

## 上隐 / 下隐（`LaneCover`，2026-10-11 新增）

通过 `config.txt` 的 `Sudden`（上方遮挡 %）和 `Hidden`（判定线侧遮挡 %）开启的挑战功能。两者均为 0 时不执行任何操作。实现位于 `Hooks/GameplayHooks.cs` 中的 `LaneCoverHook`（`NoteGenerator.Generate` Postfix）。

### 为何使用裁剪而非透明度

若用透明度整颗隐藏音符，长条躯干跨过遮挡边界时无法只隐藏“界外那一半”。因此改为在每个生成的音符根节点上挂载 `RectMask2D`，通过 `padding` 仅保留可见带（横向无限，纵向为 [下隐边界, 上隐边界]）。Unity 会自动将其与长条躯干原有的 `holdMask` 取交集。通过 `softness`（= `LaneCoverSoftness`）柔化边界。因 Unity 2020.3 支持 `RectMask2D.padding`/`softness` 而得以实现。

### 边界计算

- `CalculatePosition` 将子节点 `y` 设为 `(Timing - curTime) * noteSpeed * 2.5`，故音符根节点局部 `y = 0` 即为判定线——更准确地说是 `shortNote` 的锚点基准（`rect.yMin + rect.height * Lerp(anchorMin.y, anchorMax.y, pivot.y)`）。
- 比例（%）按**实际屏幕像素**测量：判定线到音符出现的屏幕边缘为 100%。由于轨道 Gear 在 `ScreenSpaceCamera` 画布内处于摄像机前方较深处（`Gear Layer` z = 1256、`Lane Group` 缩放 2.5）以透视投影绘制，按画布坐标测量时 100% 落在屏幕 y 约 206px 而非屏幕边缘（`Sudden=30%` 实际遮住了屏幕轨道约 57%）。现在改为通过二分查找求解投影到目标屏幕 `y` 时的轨道距离（每帧每轨一次，`TryGetLaneDistances`）。
- `RectMask2D` 在根画布坐标系中应用 padding（`Clipping.FindCullAndClipWorldRect`），因此边界也换算到该坐标系计算。若轨道非竖直（横向分量更大）则跳过并输出一次警告。
- **padding 每帧重新计算**（`RG_NoteObject.CalculatePosition` Postfix，仅当值实际改变时才赋值）。最初只在生成时计算一次，但首颗音符会在曲目开始前 3 秒轨道展开动画中途生成，测得判定线远低于最终位置（画布 y 约 -435 vs 实际约 -180），固定后的裁剪带直接让所有音符不可见（2026-10-11 实机测试）。任意帧计算失败时保持“不遮挡”（好过不可见）。
- 判定线按**“当前 `shortNote` 图像中心 − 剩余下落距离（`anchoredPosition.y`）”**测量，而非锚点基准，因为该游戏音符预制体的锚点基准（画布 y 约 -435、轨道底部）与实际判定位置（约 -180）不同。
- **纵向拉长音符根矩形**（`TryExpandRootRect`）：反编译 `UnityEngine.UI` 证实，`RectMask2D.PerformClipping` 若裁剪带与遮罩自身矩形不相交就会**剔除全部子对象**。音符根矩形只是轨道底部的微小一点，与裁剪带不相交导致全部消失（“致盲”的真正原因）。将高度拉长至 `20000` 并把轴心移至 `锚点 - (旧高度/新高度)×(锚点 - 旧轴心)`，使子对象锚点基准保持不变。若根/子锚点本身纵向拉伸或根节点自己绘制图像，则不拉长也不遮罩；若某帧仍不相交也不遮罩。
- 不采用将音符移入容器的方案：门开启时游戏会在 `RG_PS_Judgement` 中对 GATE 轨 `NoteGroup` 的所有直接子对象调用 `GetComponent<Animator>().Play("Note Appearance")`。
- 设置 `LaneCoverDebug=1` 时会在屏幕上绘制算出的判定线（红）、旧锚点判定线（黄）、遮挡边界（青）以及渐入渐出结束线（黄绿）。

### 渐入 / 渐出（`FadeIn*` / `FadeOut*`，2026-10-12 新增）

配置包含开关 + 起始位置 + 长度（`FadeIn`/`FadeInStart`/`FadeInLength`、`FadeOut`/`FadeOutStart`/`FadeOutLength`），与上隐/下隐合并为轨道上四个位置的规则独立位于 `Helpers/LaneCoverBand.cs`（不依赖 Unity，由 `sxtg2.LogicTests` 校验）。位置从判定线 = 0% 到屏幕边缘 = 100%。

```text
100 ── FarEdge     此上方不可见（上隐边界 / 渐入起点中较低者）
       FarOpaque   下落至此期间透明 -> 不透明 (FadeInStart - FadeInLength)
       （完全可见区间）
       NearOpaque  从此开始不透明 -> 透明 (FadeOutStart)
0 ──── NearEdge    此下方不可见（下隐边界 / 渐出终点中较高者）
```

- 同侧同时开启上隐与渐入时，遮挡较多的一侧决定外边界，完全变实的位置遵循渐入配置（若渐入始于被上隐遮住的区间，则在贴近上隐边界处以透明出现）。下隐与渐出同理。
- 渐入渐出通过同一 `RectMask2D` 的 `softness` 实现。Unity 2020.3 的 `UI/Default` 着色器对距裁剪边界内侧距离 `d` 处的透明度乘以 `saturate(2d / (softness + 4*像素))`，因此会在边界内侧 **`softness/2`** 范围内让透明度从 0 升至 1。故将 `softness` 设为渐入渐出跨度（遮罩画布单位）的 2 倍。
- 渐入渐出结束位置同样通过屏幕像素比例二分查找求取轨道距离（`LaneDistances.NearOpaque`/`FarOpaque`）。
- 由于 `softness` 对上下边界**共用同一个值**，无法分别为上下指定不同宽度。因为每颗音符都有各自的遮罩，便采用距离音符头部（`shortNote` 中心）更近一侧边界的宽度。头部同一时间最多只靠近一侧边界，因此头部显现与消失准确无误；同时跨越上下两边界的超长长条躯干在远端边界的模糊宽度可能不同（头部经过轨道中段时会切换）。
- 未开启渐入渐出的边界仍沿用 `LaneCoverSoftness`。`Apply` 仅在 padding 与 softness 变化时才赋值。
- 受透视投影影响，同样 % 在上方（远端）对应的画布单位要长得多，`softness` 上限限制为 `20000`。
- 配置校验（`SaveCustomKeyConfig.Validate`）：可见区间（`FarEdge - NearEdge`）窄于 10% 时关闭渐入渐出；`FarOpaque < NearOpaque`（渐入未结束就开始渐出）仅记录警告。

### 与判定的关系 / 验证方式

由于判定只看时间，准确度完全不受影响。应用到首颗音符时会输出一次 `[LaneCover]` 日志（含判定线、边界与渐入渐出终点的屏幕 y 以及音符着色器），若判定线大幅移动则每个场景最多输出 4 行日志。若音符使用了不支持 UI 裁剪的自定义着色器，即使有日志输出，画面上也可能不会被裁剪。
