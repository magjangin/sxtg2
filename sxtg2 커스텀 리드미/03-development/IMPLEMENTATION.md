[한국어](IMPLEMENTATION.md) · [English](../../sxtg2%20커스텀%20리드미-en/03-development/IMPLEMENTATION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/03-development/IMPLEMENTATION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/03-development/IMPLEMENTATION.md)

# 구현 상세

이 문서는 **`sxtg2` 모드(현재 솔루션/빌드 대상)**의 구현 상세와 후킹 과정을 설명합니다.

## 목차

1. [후킹 전략](#후킹-전략)
2. [타입 추출 구현](#타입-추출-구현)
3. [노트 주입 구현](#노트-주입-구현)
4. [생성자 호출 구현](#생성자-호출-구현)
5. [필드 설정 구현](#필드-설정-구현)
6. [BGA/BGM 교체 구현](IMPLEMENTATION_PART2.md#bgabgm-교체-구현)

---

## 후킹 전략

### Harmony 패치 사용

모드는 Harmony 라이브러리를 사용하여 게임 메서드를 후킹합니다.

**초기화 패턴:**
```csharp
public static void Initialize()
{
    if (_isInitialized) return;
    
    var harmony = new Harmony("sxtg2.HookName");
    var targetType = TypeFinderHelper.FindType("TargetType");
    var targetMethod = targetType.GetMethod("TargetMethod");
    var postfix = new HarmonyMethod(typeof(HookClass).GetMethod("PostfixMethod"));
    
    harmony.Patch(targetMethod, postfix: postfix);
    _isInitialized = true;
}
```

### 주요 후킹 포인트

1. **SXGTData 생성자**
   - 목적: SXGTData 인스턴스 저장
   - 위치: `SXGTDataHook.SXGTDataConstructorPostfix`
   - 동작: 인스턴스만 저장, 실제 처리는 나중에

2. **ManagerPlay 메서드들**
   - `set_bms`: 차트 데이터 설정 시점
   - `FetchBMSToModules`: BMS 파일 로드 시점
   - `GetPatternFromDir`: 패턴 로드 시점
   - 위치: `ManagerPlayHook`
   - 동작: 원본 노트 제거 및 커스텀 차트 주입 트리거

3. **텍스트 설정 (UnityEngine.UI.Text, TMPro.TextMeshProUGUI)**
   - 목적: "커스텀 차트" 텍스트 감지 및 BMS 자동 주입
   - 위치: `TextHook.TextSetterPrefix`
   - 동작: 플레이 로딩 씬에서 "커스텀 차트" 텍스트 감지 시 BMS 파일 자동 로드 및 주입

4. **ManagerMusicSelect 메서드들**
   - `ChangeTrackCursor`: 트랙 선택 변경 시점
   - `ChangeLevelCursor`: 난이도 선택 변경 시점
   - 위치: `ManagerMusicSelectHook`
   - 동작: 커스텀 트랙 선택 시 썸네일 및 demo.ogg 주입

5. **씬 로드 이벤트**
   - 목적: 씬 변경 감지 및 자동 분석
   - 위치: `SceneDetector.OnSceneLoaded`
   - 동작: MusicSelect 씬 로드 시 TrackData 자동 분석 및 주입

---

## 타입 추출 구현

### laneData에서 실제 타입 추출

**위치:** `SXGTDataHook.ClearAllNotes()`

**과정:**

1. **laneData 접근**
   ```csharp
   var laneDataField = sxgtDataType.GetField("laneData", ...);
   var laneData = laneDataField.GetValue(sxgtDataInstance);
   ```

2. **각 레인의 노트 확인**
   ```csharp
   for (int lane = 0; lane <= 9; lane++)
   {
       var noteList = itemProp.GetValue(laneData, new object[] { lane });
       var itemProperty = noteList.GetType().GetProperty("Item");
       
       for (int i = 0; i < beforeCount; i++)
       {
           var note = itemProperty.GetValue(noteList, new object[] { i });
           var actualType = note.GetType();  // 실제 타입 추출
           
           // 타입별로 저장
           if (actualType.Name.Contains("ShortNote"))
           {
               _shortNoteType = actualType;
           }
           else if (actualType.Name.Contains("HoldNote"))
           {
               _holdNoteType = actualType;
           }
       }
   }
   ```

3. **타입 저장**
   ```csharp
   private static Type _shortNoteType = null;
   private static Type _holdNoteType = null;
   ```

4. **타입 반환 메서드**
   ```csharp
   public static Type GetShortNoteType()
   {
       return _shortNoteType ?? _actualNoteType;
   }
   
   public static Type GetHoldNoteType()
   {
       return _holdNoteType ?? _actualNoteType;
   }
   ```

---

## 노트 주입 구현

### 주입 과정

**위치:** `CustomChartInjector.InjectBmsNotesToLaneData()`

**1단계: 실제 노트 타입 확인**
```csharp
// laneData에서 추출한 실제 노트 타입 사용
var actualNoteType = Hooks.SXGT.SXGTDataHook.GetActualNoteType();
if (actualNoteType != null)
{
    noteDataType = actualNoteType;
}

// **최적화 (2025.12)**: 
// 반복적인 Reflection(`Assembly.GetTypes`)을 피하기 위해 `NoteFactory`에서 Enum 타입과 값(SHORT, HOLD, RED 등)을 캐싱합니다.
CustomChartInjector.CacheEnums(actualNoteType);
```

**2단계: laneData의 실제 제네릭 타입 확인**
```csharp
var noteList = itemProp.GetValue(laneData, new object[] { lane });
var noteListType = noteList.GetType();
Type actualListElementType = null;

if (noteListType.IsGenericType)
{
    var genericArgs = noteListType.GetGenericArguments();
    if (genericArgs.Length > 0)
    {
        actualListElementType = genericArgs[0];  // List<T>의 T
    }
}
```

**3단계: 노트 생성 및 추가**
```csharp
foreach (var parsedNote in notes)
{
    // 노트 타입에 따라 적절한 타입으로 생성
    var gameNote = CreateGameNote(parsedNote, noteDataType);
    
    // laneData에 추가 (자동 캐스팅됨)
    addMethod.Invoke(noteList, new object[] { gameNote });
}
```

---

## 생성자 호출 구현

### 타입별 생성자 찾기

**위치:** `CustomChartInjector.CreateGameNote()`

**1단계: 노트 타입 확인**
```csharp
bool isHoldNote = parsedNote.NoteType == BmsParser.NoteType.Long || 
                 parsedNote.NoteType == BmsParser.NoteType.Open;
```

**2단계: 적절한 타입 선택**
```csharp
Type actualNoteType = noteDataType;
if (isHoldNote)
{
    var holdNoteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
    if (holdNoteType != null)
    {
        actualNoteType = holdNoteType;
    }
}
else
{
    var shortNoteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
    if (shortNoteType != null)
    {
        actualNoteType = shortNoteType;
    }
}
```

**3단계: 홀드 노트 생성자 우선 찾기**
```csharp
if (isHoldNote && parsedNote.Length > 0f)
{
    var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
    
    // duration 또는 tickTime을 받는 생성자 찾기
    var holdCtor = constructors.FirstOrDefault(c =>
    {
        var parameters = c.GetParameters();
        if (parameters.Length >= 5)
        {
            var lastParam = parameters[parameters.Length - 1];
            return lastParam.ParameterType == typeof(float) || 
                   lastParam.ParameterType == typeof(float[]);
        }
        return false;
    });
    
    if (holdCtor != null)
    {
        // 생성자에 duration 또는 tickTime 전달
        var parameters = holdCtor.GetParameters();
        var paramValues = new List<object> { parsedNote.Time, nTypeValue, nColorValue, parsedNote.Lane };
        
        var lastParam = parameters[parameters.Length - 1];
        if (lastParam.ParameterType == typeof(float))
        {
            paramValues.Add(parsedNote.Length);  // duration 전달
        }
        else if (lastParam.ParameterType == typeof(float[]))
        {
            paramValues.Add(tickTimeArray);  // tickTime 전달
        }
        
        noteInstance = holdCtor.Invoke(paramValues.ToArray());
    }
}
```

**4단계: 기본 생성자 시도**
```csharp
// 홀드 노트 생성자가 없으면 기본 생성자 사용
if (noteInstance == null)
{
    var ctor2 = constructors.FirstOrDefault(c => c.GetParameters().Length == 2);
    if (ctor2 != null)
    {
        noteInstance = ctor2.Invoke(new object[] { parsedNote.Time, parsedNote.Lane });
    }
}
```

---

## 필드 설정 구현

### 대소문자 무시 필드 찾기

**위치:** `CustomChartInjector.FindFieldCaseInsensitive()`

```csharp
private static FieldInfo FindFieldCaseInsensitive(Type type, string fieldName)
{
    if (type == null || string.IsNullOrEmpty(fieldName))
        return null;

    // 먼저 정확한 이름으로 찾기
    var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    if (field != null)
        return field;

    // 대소문자 무시하고 찾기
    var allFields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    return allFields.FirstOrDefault(f => 
        string.Equals(f.Name, fieldName, StringComparison.OrdinalIgnoreCase));
}
```

### 필드 설정

**위치:** `CustomChartInjector.SetNoteField()`

```csharp
private static void SetNoteField(object instance, Type type, string fieldName, object value)
{
    try
    {
        if (instance == null || type == null || value == null)
            return;

        // 대소문자 무시하고 필드 찾기
        var field = FindFieldCaseInsensitive(type, fieldName);
        if (field != null)
        {
            field.SetValue(instance, value);
        }
    }
    catch
    {
        // 필드 설정 실패는 무시
    }
}
```

### 홀드 노트 필드 설정

```csharp
// duration
SetNoteField(noteInstance, actualNoteType, "duration", parsedNote.Length);

// tickTime 배열
var tickTimeArray = GenerateTickTimeArray(parsedNote.Time, parsedNote.Length);
SetNoteField(noteInstance, actualNoteType, "tickTime", tickTimeArray);
SetNoteField(noteInstance, actualNoteType, "tickLength", tickTimeArray.Length);

// tickJudge 배열
var tickJudgeArray = new bool[tickTimeArray.Length];
SetNoteField(noteInstance, actualNoteType, "tickJudge", tickJudgeArray);

// 상태 필드
SetNoteField(noteInstance, actualNoteType, "isFinished", false);
SetNoteField(noteInstance, actualNoteType, "isHeadJudged", false);
SetNoteField(noteInstance, actualNoteType, "elapsedTick", 0);
```

### TrackData 난이도 필드 수정 (✅ 구현 완료)

**위치:** `TrackDataAnalyzer.SetDifficultyFields()`

**목적:** 
- `track_info.txt`에서 파싱한 커스텀 난이도를 게임의 TrackData 객체에 반영
- 곡 선택 화면에서 올바른 난이도 표시 보장

**과정:**

**1단계: 난이도 정보 파싱**
```csharp
// TrackInfoParser.cs에서 track_info.txt 파싱
// 예: "난이도: 7, 9, 11, 13" → List<int> { 7, 9, 11, 13 }
private static List<int> ParseDifficulties(string value)
{
    var difficulties = new List<int>();
    var parts = value.Split(new[] { ',', '/' }, StringSplitOptions.RemoveEmptyEntries);
    
    foreach (var part in parts)
    {
        string trimmed = part.Trim();
        if (int.TryParse(trimmed, out int difficulty))
        {
            difficulties.Add(difficulty);
        }
    }
    
    return difficulties;
}
```

**2단계: TrackData 필드 탐색**
```csharp
// 리플렉션으로 TrackData의 난이도 관련 필드 찾기
// 주요 타겟 필드: Level, Level_LITE
string[] targetFieldNames = { "Level", "Level_LITE" };

foreach (var fieldName in targetFieldNames)
{
    FieldInfo field = trackDataType.GetField(fieldName, 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    
    if (field != null)
    {
        // 필드 타입에 따라 처리
    }
}
```

**3단계: 배열 타입 변환 및 할당**

난이도 필드는 다양한 타입을 가질 수 있습니다:

```csharp
// A. String 배열인 경우 (게임의 일반적인 형식)
if (elementType == typeof(string))
{
    // 2자리 패딩 형식으로 변환: 7 → "07", 11 → "11"
    string[] difficultyArray = new string[parsedDifficulties.Count];
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray[i] = parsedDifficulties[i].ToString("D2");
    }
    
    // TrackData 객체에 할당
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  난이도 배열 설정: {field.Name} (String[]) = [{string.Join(", ", difficultyArray)}]");
}

// B. 숫자 배열인 경우 (int[], byte[], short[] 등)
else if (elementType == typeof(int) || elementType == typeof(byte) || elementType == typeof(short))
{
    // 적절한 숫자 타입의 배열 생성
    Array difficultyArray = Array.CreateInstance(elementType, parsedDifficulties.Count);
    for (int i = 0; i < parsedDifficulties.Count; i++)
    {
        difficultyArray.SetValue(Convert.ChangeType(parsedDifficulties[i], elementType), i);
    }
    
    field.SetValue(trackData, difficultyArray);
    MelonLogger.Msg($"  난이도 배열 설정: {field.Name} ({elementType.Name}[]) = [{string.Join(", ", parsedDifficulties)}]");
}
```

**4단계: 추가 난이도 필드 처리**
```csharp
// Level, Level_LITE 외에도 다른 난이도 관련 필드가 있을 수 있음
foreach (var field in fields)
{
    string fieldName = field.Name.ToLower();
    
    // "level" 또는 "difficulty"를 포함하는 필드 찾기
    if ((fieldName.Contains("level") || fieldName.Contains("difficulty")) && 
        !targetFieldNames.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
    {
        // 위와 동일한 변환 로직 적용
    }
}
```

**실행 타이밍:**
```csharp
// MusicSelect 씬 로드 시 자동 실행
// SceneDetector → MusicSelectAnalyzer → TrackDataAnalyzer
// 1. CloneAndModifyTrackData()에서 원본 TrackData 복제
// 2. SetDifficultyFields()로 난이도 수정
// 3. 수정된 TrackData를 TrackList에 다시 설정
```

**로그 예시:**
```
[SetDifficultyFields] 난이도 배열 할당 시작: [7, 9, 11, 13]
  난이도 배열 설정: Level (String[]) = [07, 09, 11, 13]
  난이도 배열 설정: Level_LITE (String[]) = [07, 09, 11, 13]
```

**주의사항:**
- ⚠️ **참조 타입 특성**: TrackData는 참조 타입이므로, 복제된 객체의 필드를 수정하면 TrackList에 반영됨
- ⚠️ **배열 길이**: 난이도 배열의 길이는 원본과 달라질 수 있음 (4개 → 5개 등)
- ⚠️ **타입 안전성**: `Convert.ChangeType()`으로 다양한 숫자 타입 지원
- ✅ **2자리 패딩**: String 배열은 "07", "09" 형식으로 게임 UI와 호환

---

---

## 이어지는 내용 (Part 2)

- [IMPLEMENTATION_PART2.md](IMPLEMENTATION_PART2.md)
