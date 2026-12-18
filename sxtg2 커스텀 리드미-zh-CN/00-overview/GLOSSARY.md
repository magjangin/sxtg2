[한국어](../../sxtg2%20커스텀%20리드미/00-overview/GLOSSARY.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/GLOSSARY.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/00-overview/GLOSSARY.md) · [简体中文](GLOSSARY.md)

> 本文档为韩语原版的翻译。

# 术语表（Glossary） - sxtg2 文档通用

随着文档增多，术语容易混淆，因此将通用术语汇总于此。

## 游戏 / 数据结构

- **TrackData**：存放曲目元数据（ID、标题显示字符串等）的游戏侧类型
- **DisplayName**：模组写入标题时通过反射 `SetValue` 写入实例**字段** `DisplayName`（`TrackDataAnalyzer.Inject`）。其他代码读取值时则会按顺序尝试字段与属性候选。
- **SXGTData**：存放游戏“谱面数据”的核心对象（各轨道音符列表等）
- **laneData**：推测为 `Dictionary<int, List<Note>>` 形态的按轨道音符存储容器
- **Note / ShortNote / HoldNote**：游戏内部音符类型（普通 / 长条）
- **nType**：音符类型枚举（例如：`SHORT`、`HOLD`）
- **nColor**：音符颜色枚举（例如：`BLUE`、`RED`、`OPEN`）
- **duration**：长条持续时间（秒）
- **tickTime**：长条中间判定 / tick 时间点数组

## BMS 相关

- **Measure（小节）**：对应 BMS `#MMMCC:...` 中的 `MMM`
- **Channel（通道）**：对应 BMS 中的 `CC`
- **Tick**：按 `measure + (slotIndex / totalSlots)` 计算的位置值（浮点数）
- **OPEN/CLOSE (04/05)**：开合音符配对（映射到轨道 9 的特殊长条）

## 模组 / Hook 相关

- **Hook**：使用 Harmony 拦截游戏方法的补丁代码
- **Prefix/Postfix**：Harmony 补丁位置（调用原方法之前 / 之后）
- **OnPlaySceneStart**：Hook `ManagerPlay` 的主要方法后统一执行的游玩开始处理（注入 / 媒体替换等）

## 文件夹 / 资源

- **`hwa` 文件夹**：位于游戏目录下，用于存放自定义资源（BMS/BGM/BGA/缩略图/文本）的子目录
- **专辑文件夹**：`hwa` 下的第一级子文件夹（用于曲目匹配与资源查找）
