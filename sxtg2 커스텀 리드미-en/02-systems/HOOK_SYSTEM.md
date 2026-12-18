[한국어](../../sxtg2%20커스텀%20리드미/02-systems/HOOK_SYSTEM.md) · [English](HOOK_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/HOOK_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/HOOK_SYSTEM.md)

> This is a translation of the Korean document.

# 🎣 Hook System

**Runtime method patching system using Harmony**

---

## Harmony Patching Basics

### Prefix Hook

```csharp
[HarmonyPrefix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static bool MethodPrefix(TargetClass __instance, ref ReturnType __result)
{
    // Before original method runs
    // return false: skip original method
    // return true: run original method
    return true;
}
```

### Postfix Hook

```csharp
[HarmonyPostfix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static void MethodPostfix(TargetClass __instance, ReturnType __result)
{
    // After original method runs
    // __result can be modified
}
```

### Transpiler Hook

Used when you must change **constants embedded as literals or logic itself inside a method**. Prefix/Postfix can only intervene outside the original method, so hardcoded values like `Mathf.Min(JudgeScore, 1000000f)` cannot be touched from outside.

```csharp
[HarmonyTranspiler]
private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
{
    var codes = new List<CodeInstruction>(instructions);
    foreach (var code in codes)
    {
        if (code.opcode != OpCodes.Ldc_R4 || !(code.operand is float value)) continue;
        // Swapping only opcode/operand preserves labels and exception blocks
        code.opcode = OpCodes.Call;
        code.operand = AccessTools.Method(typeof(MyHook), nameof(MyHook.GetValue));
    }
    return codes;
}
```

Replacing a constant with a **static method call** instead of baking another constant (safe because stack effect is identical) lets runtime config values take effect directly, independent of patch timing and config load order.

> Whenever you want to change a value, first check the decompiled source (`sxtg2/` folder) to see **whether it is read from a field or embedded as a literal inside a method**. If it is a literal, Reflection field modification is guaranteed to have no effect.

---

## Key Hook Implementations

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
        MelonLogger.Msg("SXGTData instance saved");
    }

    public static void ProcessPendingNoteRemovalAndInjection()
    {
        if (_currentSXGTData == null) return;

        // 1. Remove original notes and extract types
        ClearAllNotes(_currentSXGTData);

        // 2. Inject custom chart
        CustomChartInjector.InjectBmsNotesToLaneData(_currentSXGTData);

        // 3. Update end/score judgment counts from injected note count
        ApplyNoteCountsToSxgtData(_currentSXGTData);
    }

    private static void ClearAllNotes(object sxgtData)
    {
        var laneDataField = sxgtData.GetType().GetField("laneData");
        var laneData = laneDataField.GetValue(sxgtData);

        for (int lane = 0; lane <= 9; lane++)
        {
            var noteList = laneData[lane];
            
            // Extract type (from first note)
            if (noteList.Count > 0 && _shortNoteType == null)
            {
                var firstNote = noteList[0];
                var noteType = firstNote.GetType();
                
                if (noteType.Name.Contains("ShortNote"))
                    _shortNoteType = noteType;
                else if (noteType.Name.Contains("HoldNote"))
                    _holdNoteType = noteType;
            }

            // Clear all notes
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

Currently `OnPlaySceneStart(...)` no longer holds the long processing sequence directly, delegating to `CustomPlayStartupFlow.Run(...)`. That class coordinates custom track resolution, pre-play BMS loading, BGA/BGM replacement, score cap adjustment, and note removal/injection order.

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
        
        // Streaming mode
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        handler.streamAudio = true;

        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            source.clip = handler.audioClip;
            source.Play();
            MelonLogger.Msg($"BGM replacement complete: {path}");
        }
    }
}
```

BGA is separated along the same pattern: `BgaFileResolver` selects the `.mp4`, `BgaVideoPlayerFinder` locates the target `VideoPlayer`, and `BGAPlayerHook` focuses on URL replacement and state management.

### `NoteSpriteHook`

A hook ported from the `InventoryPopup` mod (`H:\source\repos\InventoryPopup`) that replaces only the **visual skin** of notes. It is independent from `SXGTDataHook`/`CustomChartInjector`, which handle note data itself.

```csharp
public class NoteSpriteHook
{
    public static void Initialize()
    {
        var noteGeneratorType = TypeFinderHelper.FindType("RhythmGame.NoteGenerator");
        var generateMethod = noteGeneratorType.GetMethod("Generate", BindingFlags.Public | BindingFlags.Instance);
        harmony.Patch(generateMethod, postfix: new HarmonyMethod(...GeneratePostfix...));
    }

    // __result: RG_NoteObject returned by RhythmGame.NoteGenerator.Generate
    private static void GeneratePostfix(object __result)
    {
        var noteObject = ReflectionHelper.GetFirstMemberValueSafe(__result, "gameObject") as GameObject;
        // Apply CustomNotes sprites to shortNote/tailNote/holdTexture fields
        // Then force UI refresh via NoteRendererRecovery
    }
}
```

See "Note Skins (Custom Sprites)" in `02-systems/NOTE_SYSTEM.md` for details.

### `JudgeScoreMaxHook`

A Transpiler hook (`Hooks/GameplayHooks.cs`) that updates the score cap using `MaxScore` from `SaveCustomKey/config.txt`.

```csharp
[HarmonyPatch]
public static class JudgeScoreMaxHook
{
    // Do not attach patch if default value. EnsureInitialized also resolves config load order.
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

See "Score Cap Configuration" in `02-systems/SCORE_SYSTEM.md` for details.

---

## Hook Initialization

```csharp
public class Main : MelonMod
{
    public override void OnInitializeMelon()
    {
        // Initialize hooks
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

## Type Extraction Patterns

```csharp
// Find type at runtime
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

// Extract generic type argument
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

## Using Reflection

```csharp
// Field access
var field = type.GetField("fieldName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var value = field.GetValue(instance);
field.SetValue(instance, newValue);

// Method invocation
var method = type.GetMethod("methodName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var result = method.Invoke(instance, new object[] { param1, param2 });

// Constructor invocation
var constructor = type.GetConstructor(new Type[] { typeof(float), typeof(int) });
var instance = constructor.Invoke(new object[] { 1.0f, 5 });
```
