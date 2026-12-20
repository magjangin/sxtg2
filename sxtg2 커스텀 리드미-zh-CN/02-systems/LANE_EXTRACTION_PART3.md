# 按轨道提取(laneData)详情 - 基于 sxtg2 (Part 3)

> [返回主文档](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)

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
