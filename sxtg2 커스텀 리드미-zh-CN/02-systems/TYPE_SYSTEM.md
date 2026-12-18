[한국어](../../sxtg2%20커스텀%20리드미/02-systems/TYPE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/TYPE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/TYPE_SYSTEM.md) · [简体中文](TYPE_SYSTEM.md)

> 本文档为韩语原版的翻译。

# 🔤 类型系统

**运行时类型提取与反射应用**

---

## 游戏类型结构

```csharp
// 音符类型继承体系
RhythmGame.Note (base)
├── RhythmGame.ShortNote
└── RhythmGame.HoldNote

// 枚举类型
RhythmGame.NoteType
├── SHORT
├── HOLD
├── OPEN
└── ...

RhythmGame.NoteColor
├── BLUE
├── RED
└── OPEN
```

---

## 类型提取方法

### 1. 从 `laneData` 提取

```csharp
private static Type _shortNoteType;
private static Type _holdNoteType;

public static void ExtractNoteDataTypeFromLaneData(object sxgtData)
{
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);

    for (int lane = 0; lane <= 9; lane++)
    {
        var noteList = laneData[lane];
        
        if (noteList.Count > 0)
        {
            var firstNote = noteList[0];
            var noteType = firstNote.GetType();
            
            if (noteType.Name.Contains("ShortNote"))
            {
                _shortNoteType = noteType;
                MelonLogger.Msg($"发现 ShortNote 类型: {noteType.FullName}");
            }
            else if (noteType.Name.Contains("HoldNote"))
            {
                _holdNoteType = noteType;
                MelonLogger.Msg($"发现 HoldNote 类型: {noteType.FullName}");
            }
            
            if (_shortNoteType != null && _holdNoteType != null)
                break;
        }
    }
}
```

### 2. 程序集搜索

```csharp
public static Type FindTypeByName(string typeName)
{
    var assemblies = AppDomain.CurrentDomain.GetAssemblies();
    
    foreach (var assembly in assemblies)
    {
        try
        {
            var types = assembly.GetTypes();
            
            foreach (var type in types)
            {
                if (type.Name == typeName || type.FullName == typeName)
                {
                    return type;
                }
            }
        }
        catch (ReflectionTypeLoadException)
        {
            // 部分程序集可能加载失败
            continue;
        }
    }
    
    return null;
}
```

### 3. 泛型类型提取

```csharp
public static Type ExtractGenericType(object list)
{
    var listType = list.GetType();
    
    if (listType.IsGenericType)
    {
        var genericArgs = listType.GetGenericArguments();
        if (genericArgs.Length > 0)
        {
            return genericArgs[0];
        }
    }
    
    return null;
}

// 使用示例
var laneData = sxgtData.laneData;
var lane0 = laneData[0]; // List<Note>
var noteType = ExtractGenericType(lane0); // Note 类型
```

---

## 查找构造函数

```csharp
public static ConstructorInfo FindConstructor(Type type, Type[] paramTypes)
{
    var constructors = type.GetConstructors(
        BindingFlags.Public | 
        BindingFlags.NonPublic | 
        BindingFlags.Instance
    );
    
    foreach (var ctor in constructors)
    {
        var parameters = ctor.GetParameters();
        
        if (parameters.Length == paramTypes.Length)
        {
            bool match = true;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].ParameterType != paramTypes[i])
                {
                    match = false;
                    break;
                }
            }
            
            if (match)
                return ctor;
        }
    }
    
    return null;
}

// 使用示例
var shortNoteConstructor = FindConstructor(
    _shortNoteType,
    new Type[] { typeof(float), typeof(int) }
);

var holdNoteConstructor = FindConstructor(
    _holdNoteType,
    new Type[] { typeof(float), typeof(int), typeof(float) }
);
```

---

## 字段访问

```csharp
public static FieldInfo FindFieldCaseInsensitive(Type type, string fieldName)
{
    var fields = type.GetFields(
        BindingFlags.Public | 
        BindingFlags.NonPublic | 
        BindingFlags.Instance
    );
    
    foreach (var field in fields)
    {
        if (field.Name.Equals(fieldName, StringComparison.OrdinalIgnoreCase))
        {
            return field;
        }
    }
    
    return null;
}

// 设置字段
public static void SetNoteField(object note, string fieldName, object value)
{
    var field = FindFieldCaseInsensitive(note.GetType(), fieldName);
    
    if (field != null)
    {
        try
        {
            field.SetValue(note, value);
        }
        catch (Exception ex)
        {
            MelonLogger.Error($"字段设置失败: {fieldName} = {value}");
            MelonLogger.Error(ex.Message);
        }
    }
}
```

---

## 枚举处理

```csharp
public static object GetEnumValue(string enumTypeName, string valueName)
{
    // 1. 查找 Enum 类型
    var enumType = FindTypeByName(enumTypeName);
    if (enumType == null || !enumType.IsEnum)
    {
        MelonLogger.Error($"未找到 Enum 类型: {enumTypeName}");
        return null;
    }
    
    // 2. 获取 Enum 值
    try
    {
        return Enum.Parse(enumType, valueName);
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"Enum 值解析失败: {enumTypeName}.{valueName}");
        return null;
    }
}

// 使用示例
var noteType = GetEnumValue("NoteType", "SHORT");
var noteColor = GetEnumValue("NoteColor", "BLUE");

SetNoteField(note, "nType", noteType);
SetNoteField(note, "nColor", noteColor);
```

---

## 类型缓存

```csharp
public class TypeCache
{
    // 音符类型
    private static Type _shortNoteType;
    private static Type _holdNoteType;
    
    // 枚举类型
    private static Type _noteTypeEnum;
    private static Type _noteColorEnum;
    
    // 构造函数
    private static ConstructorInfo _shortNoteConstructor;
    private static ConstructorInfo _holdNoteConstructor;
    
    public static Type ShortNoteType
    {
        get
        {
            if (_shortNoteType == null)
                ExtractTypes();
            return _shortNoteType;
        }
    }
    
    public static Type HoldNoteType
    {
        get
        {
            if (_holdNoteType == null)
                ExtractTypes();
            return _holdNoteType;
        }
    }
    
    private static void ExtractTypes()
    {
        // 从 laneData 提取
        // ...
    }
    
    public static void Clear()
    {
        _shortNoteType = null;
        _holdNoteType = null;
        _noteTypeEnum = null;
        _noteColorEnum = null;
        _shortNoteConstructor = null;
        _holdNoteConstructor = null;
    }
}
```

---

## 动态对象创建

```csharp
public static object CreateShortNote(float timing, int lane)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    var note = constructor.Invoke(new object[] { timing, lane });
    
    // 设置字段
    SetNoteField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetNoteField(note, "nColor", GetNoteColor(lane));
    SetNoteField(note, "targetLane", lane);
    
    return note;
}

public static object CreateHoldNote(float timing, int lane, float duration)
{
    var type = TypeCache.HoldNoteType;
    var constructor = type.GetConstructor(new[] { 
        typeof(float), typeof(int), typeof(float) 
    });
    
    var note = constructor.Invoke(new object[] { timing, lane, duration });
    
    // 设置字段
    SetNoteField(note, "nType", GetEnumValue("NoteType", "HOLD"));
    SetNoteField(note, "nColor", GetNoteColor(lane));
    SetNoteField(note, "targetLane", lane);
    SetNoteField(note, "duration", duration);
    
    // 生成 tickTime
    var tickTime = GenerateTickTimeArray(timing, duration);
    SetNoteField(note, "tickTime", tickTime);
    SetNoteField(note, "tickLength", tickTime.Length);
    
    return note;
}
```

---

## 类型兼容性检查

```csharp
public static bool IsCompatibleType(Type sourceType, Type targetType)
{
    // 1. 相同类型
    if (sourceType == targetType)
        return true;
    
    // 2. 继承关系
    if (targetType.IsAssignableFrom(sourceType))
        return true;
    
    // 3. 接口实现
    if (targetType.IsInterface && sourceType.GetInterfaces().Contains(targetType))
        return true;
    
    return false;
}

// 使用示例
var noteType = note.GetType();
var listType = noteList.GetType().GetGenericArguments()[0];

if (IsCompatibleType(noteType, listType))
{
    noteList.Add(note); // 安全
}
```

---

## 反射优化

```csharp
// 委托缓存
private static Func<object, object> _getTimingDelegate;

public static float GetNoteTiming(object note)
{
    if (_getTimingDelegate == null)
    {
        var field = note.GetType().GetField("timing");
        _getTimingDelegate = (obj) => field.GetValue(obj);
    }
    
    return (float)_getTimingDelegate(note);
}

// 使用表达式树
public static Func<object, T> CreateGetter<T>(Type type, string fieldName)
{
    var field = type.GetField(fieldName);
    var param = Expression.Parameter(typeof(object), "obj");
    var cast = Expression.Convert(param, type);
    var access = Expression.Field(cast, field);
    var convert = Expression.Convert(access, typeof(T));
    
    return Expression.Lambda<Func<object, T>>(convert, param).Compile();
}
```

---

## 类型信息日志输出

```csharp
public static void LogTypeInfo(Type type)
{
    MelonLogger.Msg($"=== Type: {type.FullName} ===");
    
    // 字段
    MelonLogger.Msg("Fields:");
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        MelonLogger.Msg($"  {field.FieldType.Name} {field.Name}");
    }
    
    // 属性
    MelonLogger.Msg("Properties:");
    foreach (var prop in type.GetProperties())
    {
        MelonLogger.Msg($"  {prop.PropertyType.Name} {prop.Name}");
    }
    
    // 方法
    MelonLogger.Msg("Methods:");
    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
    {
        var parameters = string.Join(", ", method.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
        MelonLogger.Msg($"  {method.ReturnType.Name} {method.Name}({parameters})");
    }
}
```
