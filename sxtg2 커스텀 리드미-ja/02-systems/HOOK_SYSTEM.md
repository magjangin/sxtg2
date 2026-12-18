[한국어](../../sxtg2%20커스텀%20리드미/02-systems/HOOK_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/HOOK_SYSTEM.md) · [日本語](HOOK_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/HOOK_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# 🎣 Hook システム

**Harmony を使用したランタイムメソッドパッチングシステム**

---

## Harmony パッチング基本

### Prefix Hook

```csharp
[HarmonyPrefix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static bool MethodPrefix(TargetClass __instance, ref ReturnType __result)
{
    // 元メソッド実行前
    // return false: 元メソッドを実行しない
    // return true: 元メソッドを実行する
    return true;
}
```

### Postfix Hook

```csharp
[HarmonyPostfix]
[HarmonyPatch(typeof(TargetClass), "MethodName")]
private static void MethodPostfix(TargetClass __instance, ReturnType __result)
{
    // 元メソッド実行後
    // __result 修正可能
}
```

### Transpiler Hook

メソッド**内部にリテラルとして埋め込まれた定数やロジック自体**を書き換える必要があるときに使います。Prefix/Postfix は元メソッドの外側からしか介入できないため、`Mathf.Min(JudgeScore, 1000000f)` のようなハードコーディング値には手を付けられません。

```csharp
[HarmonyTranspiler]
private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
{
    var codes = new List<CodeInstruction>(instructions);
    foreach (var code in codes)
    {
        if (code.opcode != OpCodes.Ldc_R4 || !(code.operand is float value)) continue;
        // opcode/operand のみ差し替えればラベルと例外ブロックがそのまま保持される
        code.opcode = OpCodes.Call;
        code.operand = AccessTools.Method(typeof(MyHook), nameof(MyHook.GetValue));
    }
    return codes;
}
```

定数を別の定数に焼き込む代わりに **static メソッド呼び出しに置換**すれば（スタック効果が同じで安全）、実行時設定値をそのまま反映でき、パッチ適用タイミングや設定読込順に左右されません。

> 何かの値を変えたいときは、まずデコンパイル原版（`sxtg2/` フォルダ）で**その値がフィールドから読まれているのか、メソッド内にリテラルとして埋め込まれているのか**を確認してください。後者ならリフレクションでのフィールド修正は必ず無効になります。

---

## 主要 Hook 実装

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
        MelonLogger.Msg("SXGTData インスタンス保存");
    }

    public static void ProcessPendingNoteRemovalAndInjection()
    {
        if (_currentSXGTData == null) return;

        // 1. 元ノーツ削除および型抽出
        ClearAllNotes(_currentSXGTData);

        // 2. カスタム譜面注入
        CustomChartInjector.InjectBmsNotesToLaneData(_currentSXGTData);

        // 3. 注入されたノーツ数を基準に終了／スコア判定値を更新
        ApplyNoteCountsToSxgtData(_currentSXGTData);
    }

    private static void ClearAllNotes(object sxgtData)
    {
        var laneDataField = sxgtData.GetType().GetField("laneData");
        var laneData = laneDataField.GetValue(sxgtData);

        for (int lane = 0; lane <= 9; lane++)
        {
            var noteList = laneData[lane];
            
            // 型抽出（最初のノーツから）
            if (noteList.Count > 0 && _shortNoteType == null)
            {
                var firstNote = noteList[0];
                var noteType = firstNote.GetType();
                
                if (noteType.Name.Contains("ShortNote"))
                    _shortNoteType = noteType;
                else if (noteType.Name.Contains("HoldNote"))
                    _holdNoteType = noteType;
            }

            // すべてのノーツ削除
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

現在の `OnPlaySceneStart(...)` は長い処理フローを直接抱えず、`CustomPlayStartupFlow.Run(...)` に委譲しています。このクラスがカスタムトラック確定、プレイ直前 BMS ロード、BGA/BGM 差し替え、スコア制限解除、ノーツ削除／注入順を管理します。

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
        
        // ストリーミングモード
        var handler = (DownloadHandlerAudioClip)www.downloadHandler;
        handler.streamAudio = true;

        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            source.clip = handler.audioClip;
            source.Play();
            MelonLogger.Msg($"BGM 差し替え完了: {path}");
        }
    }
}
```

BGA も同じ方針で分割されています。`BgaFileResolver` が mp4 を選び、`BgaVideoPlayerFinder` が対象 `VideoPlayer` を探し、`BGAPlayerHook` は実際の URL 差し替えと状態管理に集中します。

### `NoteSpriteHook`

`InventoryPopup` MOD（`H:\source\repos\InventoryPopup`）から移植した、ノーツの**視覚的スキン**のみを差し替えるフックです。ノーツデータ自体を扱う `SXGTDataHook`/`CustomChartInjector` とは別個です。

```csharp
public class NoteSpriteHook
{
    public static void Initialize()
    {
        var noteGeneratorType = TypeFinderHelper.FindType("RhythmGame.NoteGenerator");
        var generateMethod = noteGeneratorType.GetMethod("Generate", BindingFlags.Public | BindingFlags.Instance);
        harmony.Patch(generateMethod, postfix: new HarmonyMethod(...GeneratePostfix...));
    }

    // __result: RhythmGame.NoteGenerator.Generate が返した RG_NoteObject
    private static void GeneratePostfix(object __result)
    {
        var noteObject = ReflectionHelper.GetFirstMemberValueSafe(__result, "gameObject") as GameObject;
        // shortNote/tailNote/holdTexture フィールドに CustomNotes フォルダのスプライトを適用
        // その後 NoteRendererRecovery で UI 強制更新
    }
}
```

詳細は `02-systems/NOTE_SYSTEM.md` の「ノーツスキン（カスタムスプライト）」節を参照。

### `JudgeScoreMaxHook`

`SaveCustomKey/config.txt` の `MaxScore` 値でスコア上限を変更する Transpiler フックです（`Hooks/GameplayHooks.cs`）。

```csharp
[HarmonyPatch]
public static class JudgeScoreMaxHook
{
    // 既定値ならパッチ自体を当てない。EnsureInitialized で設定読込順の問題も解消。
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

詳細は `02-systems/SCORE_SYSTEM.md` の「スコア上限設定」節を参照。

---

## Hook 初期化

```csharp
public class Main : MelonMod
{
    public override void OnInitializeMelon()
    {
        // Hook 初期化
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

## 型抽出パターン

```csharp
// 実行時に型を探索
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

// ジェネリック型抽出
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

## リフレクション活用

```csharp
// フィールドアクセス
var field = type.GetField("fieldName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var value = field.GetValue(instance);
field.SetValue(instance, newValue);

// メソッド呼び出し
var method = type.GetMethod("methodName", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var result = method.Invoke(instance, new object[] { param1, param2 });

// コンストラクタ呼び出し
var constructor = type.GetConstructor(new Type[] { typeof(float), typeof(int) });
var instance = constructor.Invoke(new object[] { 1.0f, 5 });
```
