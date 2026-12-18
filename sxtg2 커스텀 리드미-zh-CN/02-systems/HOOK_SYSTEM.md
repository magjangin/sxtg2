[한국어](../../sxtg2%20커스텀%20리드미/02-systems/HOOK_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/HOOK_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/HOOK_SYSTEM.md) · [简体中文](HOOK_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🎣 Hook 系统

**使用 Harmony 的运行时方法补丁系统**

---

## Harmony 补丁基础

### Prefix Hook

```csharp
[HarmonyPrefix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static bool MethodPrefix(TargetClass __instance, ref ReturnType __result)
{
    // 原方法执行前
    // return false: 不执行原方法
    // return true: 执行原方法
    return true;
}
```

### Postfix Hook

```csharp
[HarmonyPostfix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static void MethodPostfix(TargetClass __instance, ReturnType __result)
{
    // 原方法执行后
    // 可修改 __result
}
```

### Transpiler Hook

当需要修改**方法内部作为字面量写死的常量或逻辑本身**时使用。Prefix/Postfix 只能从原方法外部介入，因此无法触及诸如 `Mathf.Min(JudgeScore, 1000000f)` 之类的硬编码值。

```csharp
[HarmonyTranspiler]
private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
{
    var codes = new List<CodeInstruction>(instructions);
    foreach (var code in codes)
    {
        if (code.opcode != OpCodes.Ldc_R4 || !(code.operand is float value)) continue;
        // 仅替换 opcode/operand 可完整保留标签与异常块
        code.opcode = OpCodes.Call;
        code.operand = AccessTools.Method(typeof(MyHook), nameof(MyHook.GetValue));
    }
    return codes;
}
```

不将常量烘焙为另一个常量，而是**替换为 static 方法调用**（堆栈效果相同，十分安全），即可直接反映运行时配置值，且不受补丁应用时机与配置加载顺序影响。

> 想要修改某个值时，请先在反编译源码（`sxtg2/` 文件夹）中确认**该值是从字段读取的，还是作为字面量写死在方法内的**。若是后者，用反射改字段一定无效。

---

## 核心 Hook 实现

### `SXGTDataHook`

```csharp
public class SXGTDataHook
{
    private static object _currentSXGTData;
    private static Type _shortNoteType;
    private static Type _holdNoteType;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SXGTData), MethodType.Constructor)]
    private static void SXGTDataConstructorPostfix(ref object __instance)
    {
        _currentSXGTData = __instance;
        MelonLogger.Msg("已保存 SXGTData 实例");
    }

    public static void ProcessPendingNoteRemovalAndInjection()
    {
        if (_currentSXGTData == null) return;

        // 1. 移除原版音符并提取类型
        ClearAllNotes(_currentSXGTData);

        // 2. 注入自定义谱面
        CustomChartInjector.InjectBmsNotesToLaneData(_currentSXGTData);

        // 3. 根据注入音符数更新结束/分数判定值
        ApplyNoteCountsToSxgtData(_currentSXGTData);
    }

    private static void ClearAllNotes(object sxgtData)
    {
        var laneDataField = sxgtData.GetType().GetField("laneData");
        var laneData = laneDataField.GetValue(sxgtData);

        for (int lane = 0; lane <= 9; lane++)
        {
            var noteList = laneData[lane];
            
            // 提取类型（从第一颗音符）
            if (noteList.Count > 0 && _shortNoteType == null)
            {
                var firstNote = noteList[0];
                var noteType = firstNote.GetType();
                
                if (noteType.Name.Contains("ShortNote"))
                    _shortNoteType = noteType;
                else if (noteType.Name.Contains("HoldNote"))
                    _holdNoteType = noteType;
            }

            // 移除所有音符
            noteList.Clear();
        }
    }
}
```

### `ManagerPlayHook`

```csharp
public class ManagerPlayHook
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ManagerPlay), "set_bms")]
    private static void SetBmsPostfix(object __instance)
    {
        OnPlaySceneStart(__instance, "set_bms");
    }
}
```

当前的 `OnPlaySceneStart(...)` 不再直接持有冗长的处理流程，而是委托给 `CustomPlayStartupFlow.Run(...)`。该类负责管理自制曲目确认、游玩前 BMS 加载、BGA/BGM 替换、分数上限解除以及音符移除/注入顺序。

### `BGMPlayerHook`

```csharp
public class BGMPlayerHook
{
    private static bool _bgmReplaced = false;

    public static void ReplacePlaySceneBGM(string customAlbumFolder)
    {
        if (_bgmReplaced) return;

        var bgmPath = BgmFileResolver.FindForAlbum(customAlbumFolder, allowRootFallback: false);
        var source = BgmAudioSourceFinder.Find(_managerPlayBGM);

        if (bgmPath != null && source != null)
        {
            GetOrCreateCoroutineRunner().StartCoroutine(LoadAndReplaceBGM(source, bgmPath));
        }
    }

    private static IEnumerator LoadAndReplaceBGM(AudioSource source, string path)
    {
        var uri = "file://" + path;
        var www = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.OGGVORBIS);
        
        // 流式模式
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        handler.streamAudio = true;

        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            source.clip = handler.audioClip;
            source.Play();
            MelonLogger.Msg($"BGM 替换完成: {path}");
        }
    }
}
```

BGA 也按相同方式拆分：`BgaFileResolver` 选择 mp4，`BgaVideoPlayerFinder` 查找目标 `VideoPlayer`，`BGAPlayerHook` 专注于实际 URL 替换与状态管理。

### `NoteSpriteHook`

从 `InventoryPopup` 模组（`H:\source\repos\InventoryPopup`）移植而来的 Hook，仅替换音符的**视觉皮肤**，与负责音符数据本身的 `SXGTDataHook`/`CustomChartInjector` 无关。

```csharp
public class NoteSpriteHook
{
    public static void Initialize()
    {
        var noteGeneratorType = TypeFinderHelper.FindType("RhythmGame.NoteGenerator");
        var generateMethod = noteGeneratorType.GetMethod("Generate", BindingFlags.Public | BindingFlags.Instance);
        harmony.Patch(generateMethod, postfix: new HarmonyMethod(...GeneratePostfix...));
    }

    // __result: RhythmGame.NoteGenerator.Generate 返回的 RG_NoteObject
    private static void GeneratePostfix(object __result)
    {
        var noteObject = ReflectionHelper.GetFirstMemberValueSafe(__result, "gameObject") as GameObject;
        // 将 CustomNotes 文件夹的精灵应用到 shortNote/tailNote/holdTexture 字段
        // 随后通过 NoteRendererRecovery 强制刷新 UI
    }
}
```

详情请见 `02-systems/NOTE_SYSTEM.md` 的“音符皮肤（自定义精灵）”一节。

### `JudgeScoreMaxHook`

根据 `SaveCustomKey/config.txt` 的 `MaxScore` 值修改分数上限的 Transpiler Hook（`Hooks/GameplayHooks.cs`）。

```csharp
[HarmonyPatch]
public static class JudgeScoreMaxHook
{
    // 若为默认值则根本不挂载补丁。通过 EnsureInitialized 一并解决配置加载顺序问题。
    private static bool Prepare()
    {
        SaveCustomKeyConfig.EnsureInitialized();
        return SaveCustomKeyConfig.IsMaxScoreCustom;
    }

    // RG_PS_Judgement.Update() / CalculateJudgeScore(float)
    private static IEnumerable<MethodBase> TargetMethods() { ... }

    public static float GetMaxScore() => SaveCustomKeyConfig.MaxScore;
}
```

详情请见 `02-systems/SCORE_SYSTEM.md` 的“分数上限设置”一节。

---

## Hook 初始化

```csharp
public class Main : MelonMod
{
    public override void OnInitializeMelon()
    {
        // Hook 初始化
        SXGTDataHook.Initialize();
        ManagerPlayHook.Initialize();
        BGMPlayerHook.Initialize();
        BGAPlayerHook.Initialize();
        TextHook.Initialize();
        NoteSpriteHook.Initialize();
    }
}
```

---

## 类型提取模式

```csharp
// 在运行时查找类型
private static Type FindNoteType(string typeName)
{
    var assemblies = AppDomain.CurrentDomain.GetAssemblies();
    
    foreach (var assembly in assemblies)
    {
        var types = assembly.GetTypes();
        
        foreach (var type in types)
        {
            if (type.Name == typeName)
                return type;
        }
    }
    
    return null;
}

// 提取泛型类型
private static Type ExtractGenericType(object list)
{
    var listType = list.GetType();
    
    if (listType.IsGenericType)
    {
        var genericArgs = listType.GetGenericArguments();
        return genericArgs[0];
    }
    
    return null;
}
```

---

## 反射使用示例

```csharp
// 字段访问
var field = type.GetField("fieldName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var value = field.GetValue(instance);
field.SetValue(instance, newValue);

// 方法调用
var method = type.GetMethod("methodName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var result = method.Invoke(instance, new object[] { param1, param2 });

// 构造函数调用
var constructor = type.GetConstructor(new Type[] { typeof(float), typeof(int) });
var instance = constructor.Invoke(new object[] { 1.0f, 5 });
```
