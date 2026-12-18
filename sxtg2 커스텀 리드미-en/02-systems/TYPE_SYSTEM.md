[한국어](../../sxtg2%20커스텀%20리드미/02-systems/TYPE_SYSTEM.md) · [English](TYPE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/TYPE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/TYPE_SYSTEM.md)

> This is a translation of the Korean document.

# 🔤 Type System

**Runtime type extraction and Reflection usage**

---

## Game Type Hierarchy

```csharp
// Note type hierarchy
RhythmGame.Note (base)
├── RhythmGame.ShortNote
└── RhythmGame.HoldNote

// Enum types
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

## Type Extraction Methods

### 1. Extracting from `laneData`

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
                MelonLogger.Msg($"ShortNote type found: {noteType.FullName}");
            }
            else if (noteType.Name.Contains("HoldNote"))
            {
                _holdNoteType = noteType;
                MelonLogger.Msg($"HoldNote type found: {noteType.FullName}");
            }
            
            if (_shortNoteType != null && _holdNoteType != null)
                break;
        }
    }
}
```

### 2. Assembly Search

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
            // Some assemblies may fail to load types
            continue;
        }
    }
    
    return null;
}
```

### 3. Generic Type Extraction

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

// Usage example
var laneData = sxgtData.laneData;
var lane0 = laneData[0]; // List<Note>
var noteType = ExtractGenericType(lane0); // Note type
```

---

## Finding Constructors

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

// Usage example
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

## Field Access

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

// Set field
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
            MelonLogger.Error($"Failed to set field: {fieldName} = {value}");
            MelonLogger.Error(ex.Message);
        }
    }
}
```

---

## Enum Handling

```csharp
public static object GetEnumValue(string enumTypeName, string valueName)
{
    // 1. Find Enum type
    var enumType = FindTypeByName(enumTypeName);
    if (enumType == null || !enumType.IsEnum)
    {
        MelonLogger.Error($"Enum type not found: {enumTypeName}");
        return null;
    }
    
    // 2. Get Enum value
    try
    {
        return Enum.Parse(enumType, valueName);
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"Failed to parse Enum value: {enumTypeName}.{valueName}");
        return null;
    }
}

// Usage example
var noteType = GetEnumValue("NoteType", "SHORT");
var noteColor = GetEnumValue("NoteColor", "BLUE");

SetNoteField(note, "nType", noteType);
SetNoteField(note, "nColor", noteColor);
```

---

## Type Caching

```csharp
public class TypeCache
{
    // Note types
    private static Type _shortNoteType;
    private static Type _holdNoteType;
    
    // Enum types
    private static Type _noteTypeEnum;
    private static Type _noteColorEnum;
    
    // Constructors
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
        // Extract from laneData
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

## Dynamic Object Creation

```csharp
public static object CreateShortNote(float timing, int lane)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    var note = constructor.Invoke(new object[] { timing, lane });
    
    // Set fields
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
    
    // Set fields
    SetNoteField(note, "nType", GetEnumValue("NoteType", "HOLD"));
    SetNoteField(note, "nColor", GetNoteColor(lane));
    SetNoteField(note, "targetLane", lane);
    SetNoteField(note, "duration", duration);
    
    // Generate tickTime
    var tickTime = GenerateTickTimeArray(timing, duration);
    SetNoteField(note, "tickTime", tickTime);
    SetNoteField(note, "tickLength", tickTime.Length);
    
    return note;
}
```

---

## Type Compatibility Check

```csharp
public static bool IsCompatibleType(Type sourceType, Type targetType)
{
    // 1. Same type
    if (sourceType == targetType)
        return true;
    
    // 2. Inheritance
    if (targetType.IsAssignableFrom(sourceType))
        return true;
    
    // 3. Interface implementation
    if (targetType.IsInterface && sourceType.GetInterfaces().Contains(targetType))
        return true;
    
    return false;
}

// Usage example
var noteType = note.GetType();
var listType = noteList.GetType().GetGenericArguments()[0];

if (IsCompatibleType(noteType, listType))
{
    noteList.Add(note); // Safe
}
```

---

## Reflection Optimization

```csharp
// Delegate caching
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

// Using Expression Trees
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

## Type Info Logging

```csharp
public static void LogTypeInfo(Type type)
{
    MelonLogger.Msg($"=== Type: {type.FullName} ===");
    
    // Fields
    MelonLogger.Msg("Fields:");
    foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
    {
        MelonLogger.Msg($"  {field.FieldType.Name} {field.Name}");
    }
    
    // Properties
    MelonLogger.Msg("Properties:");
    foreach (var prop in type.GetProperties())
    {
        MelonLogger.Msg($"  {prop.PropertyType.Name} {prop.Name}");
    }
    
    // Methods
    MelonLogger.Msg("Methods:");
    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
    {
        var parameters = string.Join(", ", method.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
        MelonLogger.Msg($"  {method.ReturnType.Name} {method.Name}({parameters})");
    }
}
```
