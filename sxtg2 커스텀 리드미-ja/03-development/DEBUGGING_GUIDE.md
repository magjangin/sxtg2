[한국어](../../sxtg2%20커스텀%20리드미/03-development/DEBUGGING_GUIDE.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/DEBUGGING_GUIDE.md) · [日本語](DEBUGGING_GUIDE.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/DEBUGGING_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# 🐛 デバッグガイド

**`sxtg2` MOD のデバッグ方法およびツール**

---

## MelonLoader ログ

### ログ場所

```text
ゲームフォルダ/MelonLoader/Latest.log
```

### ログレベル

```csharp
MelonLogger.Msg("通常メッセージ");
MelonLogger.Warning("警告メッセージ");
MelonLogger.Error("エラーメッセージ");
```

### ログフィルタリング

```bash
# Windows PowerShell
Get-Content "MelonLoader/Latest.log" | Select-String "sxtg2"

# CMD
findstr "sxtg2" MelonLoader\Latest.log
```

---

## Visual Studio デバッガ

### 1. プロジェクト設定

```xml
<!-- sxtg2.csproj -->
<PropertyGroup>
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
</PropertyGroup>
```

### 2. デバッガ接続

```text
1. Visual Studio を開く
2. デバッグ -> プロセスにアタッチ
3. "Sixtar Gate STARTRAIL.exe" を選択
4. アタッチ
```

### 3. ブレークポイント設定

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    // ここにブレークポイント設定
    if (_parsedBmsNotes == null)
        return;
    
    // デバッガがここで停止
    var laneData = GetLaneData(sxgtData);
}
```

---

## 一般的な問題のデバッグ

### MOD がロードされない

```csharp
// Main.cs にログ追加
public override void OnInitializeMelon()
{
    MelonLogger.Msg("=== sxtg2 初期化開始 ===");
    
    try
    {
        // 初期化コード
        MelonLogger.Msg("初期化完了");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"初期化失敗: {ex.Message}");
        MelonLogger.Error(ex.StackTrace);
    }
}
```

### BMS ファイルが認識されない

```csharp
public static void ScanAndParseBmsFiles()
{
    var hwaPath = Path.Combine(Application.dataPath, "..", "hwa");
    
    MelonLogger.Msg($"hwa フォルダパス: {hwaPath}");
    MelonLogger.Msg($"フォルダ存在: {Directory.Exists(hwaPath)}");
    
    if (!Directory.Exists(hwaPath))
    {
        MelonLogger.Warning("hwa フォルダがありません");
        return;
    }
    
    var bmsFiles = Directory.GetFiles(hwaPath, "*.bms", SearchOption.AllDirectories);
    MelonLogger.Msg($"発見された BMS ファイル: {bmsFiles.Length} 個");
    
    foreach (var file in bmsFiles)
    {
        MelonLogger.Msg($"  - {Path.GetFileName(file)}");
    }
}
```

### ノーツが注入されない

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    MelonLogger.Msg("=== ノーツ注入開始 ===");
    
    if (_parsedBmsNotes == null)
    {
        MelonLogger.Error("パース済みノーツ無し");
        return;
    }
    
    MelonLogger.Msg($"注入するノーツ: {_parsedBmsNotes.Count} 個");
    
    var laneData = GetLaneData(sxgtData);
    if (laneData == null)
    {
        MelonLogger.Error("laneData が見つかりません");
        return;
    }
    
    MelonLogger.Msg("laneData アクセス成功");
    
    // レーン別注入
    foreach (var kvp in notesByLane)
    {
        MelonLogger.Msg($"レーン {kvp.Key}: {kvp.Value.Count} 個のノーツを注入");
    }
    
    MelonLogger.Msg("=== ノーツ注入完了 ===");
}
```

---

## 型デバッグ

```csharp
public static void DebugTypeInfo(object obj)
{
    var type = obj.GetType();
    
    MelonLogger.Msg($"=== Type: {type.FullName} ===");
    
    // フィールド
    MelonLogger.Msg("Fields:");
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        var value = field.GetValue(obj);
        MelonLogger.Msg($"  {field.Name} = {value}");
    }
    
    // プロパティ
    MelonLogger.Msg("Properties:");
    foreach (var prop in type.GetProperties())
    {
        try
        {
            var value = prop.GetValue(obj);
            MelonLogger.Msg($"  {prop.Name} = {value}");
        }
        catch
        {
            MelonLogger.Msg($"  {prop.Name} = (アクセス不可)");
        }
    }
}
```

---

## パフォーマンスプロファイリング

```csharp
public class Profiler
{
    private static Dictionary<string, Stopwatch> _timers = new Dictionary<string, Stopwatch>();
    
    public static void Start(string name)
    {
        if (!_timers.ContainsKey(name))
            _timers[name] = new Stopwatch();
        
        _timers[name].Restart();
    }
    
    public static void Stop(string name)
    {
        if (_timers.ContainsKey(name))
        {
            _timers[name].Stop();
            MelonLogger.Msg($"[Profiler] {name}: {_timers[name].ElapsedMilliseconds}ms");
        }
    }
}

// 使用例
Profiler.Start("BMS パース");
var notes = BmsParser.ParseBmsFile(path);
Profiler.Stop("BMS パース");
```

---

## メモリデバッグ

```csharp
public static void LogMemoryUsage()
{
    var totalMemory = GC.GetTotalMemory(false);
    var mb = totalMemory / (1024.0 * 1024.0);
    
    MelonLogger.Msg($"メモリ使用量: {mb:F2} MB");
}
```

---

## Unity オブジェクトデバッグ

```csharp
public static void DebugGameObject(GameObject obj)
{
    MelonLogger.Msg($"=== GameObject: {obj.name} ===");
    MelonLogger.Msg($"Active: {obj.activeSelf}");
    MelonLogger.Msg($"Layer: {obj.layer}");
    MelonLogger.Msg($"Tag: {obj.tag}");
    
    // コンポーネント
    MelonLogger.Msg("Components:");
    foreach (var component in obj.GetComponents<Component>())
    {
        MelonLogger.Msg($"  - {component.GetType().Name}");
    }
    
    // 子オブジェクト
    MelonLogger.Msg($"Children: {obj.transform.childCount}");
    for (int i = 0; i < obj.transform.childCount; i++)
    {
        var child = obj.transform.GetChild(i);
        MelonLogger.Msg($"  - {child.name}");
    }
}
```

---

## シーンデバッグ

```csharp
public static void DebugCurrentScene()
{
    var scene = SceneManager.GetActiveScene();
    
    MelonLogger.Msg($"=== Scene: {scene.name} ===");
    MelonLogger.Msg($"Path: {scene.path}");
    MelonLogger.Msg($"BuildIndex: {scene.buildIndex}");
    MelonLogger.Msg($"IsLoaded: {scene.isLoaded}");
    
    // ルートオブジェクト
    var rootObjects = scene.GetRootGameObjects();
    MelonLogger.Msg($"Root Objects: {rootObjects.Length}");
    
    foreach (var obj in rootObjects)
    {
        MelonLogger.Msg($"  - {obj.name}");
    }
}
```

---

## 条件付きロギング

```csharp
#if DEBUG
    MelonLogger.Msg("デバッグモード時のみ出力");
#endif

// または
private const bool VERBOSE_LOGGING = true;

if (VERBOSE_LOGGING)
{
    MelonLogger.Msg("詳細ログ");
}
```

---

## スタックトレース

```csharp
public static void LogStackTrace()
{
    var stackTrace = new StackTrace(true);
    
    MelonLogger.Msg("=== Stack Trace ===");
    for (int i = 0; i < stackTrace.FrameCount; i++)
    {
        var frame = stackTrace.GetFrame(i);
        var method = frame.GetMethod();
        var fileName = frame.GetFileName();
        var lineNumber = frame.GetFileLineNumber();
        
        MelonLogger.Msg($"{i}: {method.DeclaringType}.{method.Name}");
        if (fileName != null)
            MelonLogger.Msg($"   at {fileName}:{lineNumber}");
    }
}
```

---

## dnSpy 使用

### 1. dnSpy ダウンロード
```text
https://github.com/dnSpy/dnSpy/releases
```

### 2. ゲームアセンブリを開く
```text
ファイル -> 開く -> Assembly-CSharp.dll
(ゲームフォルダ/Sixtar Gate STARTRAIL_Data/Managed/)
```

### 3. 型検索
```text
Ctrl+Shift+K -> 型名入力
例: "SXGTData", "ManagerPlay"
```

### 4. デコンパイル済みコード確認
```csharp
// ゲームの実際のコードを確認可能
public class SXGTData
{
    public Dictionary<int, List<Note>> laneData;
    // ...
}
```

---

## よくあるエラーパターン

### `NullReferenceException`
```csharp
// 悪い例
var note = notes[0];
note.Time = 1.0f; // notes が null ならエラー

// 良い例
if (notes != null && notes.Count > 0)
{
    var note = notes[0];
    note.Time = 1.0f;
}
```

### `InvalidCastException`
```csharp
// 悪い例
var shortNote = (ShortNote)note; // note が HoldNote ならエラー

// 良い例
if (note is ShortNote shortNote)
{
    // shortNote 使用
}
```

### `ReflectionTypeLoadException`
```csharp
// 安全な型ロード
try
{
    var types = assembly.GetTypes();
}
catch (ReflectionTypeLoadException ex)
{
    MelonLogger.Warning($"一部型のロード失敗: {ex.LoaderExceptions.Length} 個");
    var loadedTypes = ex.Types.Where(t => t != null);
    // loadedTypes 使用
}
```
