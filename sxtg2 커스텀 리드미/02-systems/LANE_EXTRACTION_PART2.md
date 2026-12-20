# 레인별 추출(laneData) 상세 - sxtg2 기준 (Part 2)

> [메인 문서로 돌아가기](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)

## 4) 레인별 "타입 추출" (실제 타입/생성자 캐시) - SXGTDataHook

**파일**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### 왜 타입 추출이 필요한가?

커스텀 노트를 주입하려면 다음 정보가 필요합니다:

1. **정확한 노트 타입**: `ShortNote`, `HoldNote` 등의 실제 클래스
2. **생성자 시그니처**: 각 타입별 생성자 파라미터 구조
3. **필드 정보**: `timing`, `lane`, `duration` 등의 정확한 필드명

난독화/버전 차이로 이 정보는 컴파일 타임에 알 수 없으므로, **실제 게임 내 노트 객체를 샘플링**하여 런타임에 파악합니다.

### 타입 추출 전략

```
원본 차트의 노트들 
  → 실제 런타임 타입 확인 (note.GetType())
  → 생성자 파라미터 분석 (GetConstructors())
  → 정보를 정적 필드에 캐시
  → 이후 커스텀 노트 생성에 재사용
```

### 동작 흐름 (실제 코드 기반)

```csharp
// 실제 파일: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs의 ClearAllNotes 메서드
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    try
    {
        MelonLogger.Msg("[SXGTDataHook] 원본 노트 제거 시작");

        // 1. laneData 필드 획득
        var laneDataField = sxgtDataType.GetField("laneData", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        if (laneDataField == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData 필드를 찾을 수 없습니다.");
            return;
        }

        var laneData = laneDataField.GetValue(sxgtDataInstance);
        if (laneData == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData가 null입니다.");
            return;
        }

        // 2. Dictionary의 Item 프로퍼티 획득
        var itemProp = laneData.GetType().GetProperty("Item");
        if (itemProp == null)
        {
            MelonLogger.Warning("[SXGTDataHook] laneData Item 프로퍼티를 찾을 수 없습니다.");
            return;
        }

        var stats = new NoteRemovalStats();

        // 3. 레인 0~9 순회
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 4. 특정 레인의 노트 리스트 획득
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList == null) continue;

                // 5. 타입 정보 추출 (제거 전에 수행!)
                ExtractNoteTypesFromLane(noteList, lane, stats);

                // 6. 노트 제거
                RemoveNotesFromLane(noteList, lane, stats);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SXGTDataHook] 레인 {lane} 처리 실패: {ex.Message}");
            }
        }

        // 7. 결과 로깅
        MelonLogger.Msg($"[SXGTDataHook] 노트 제거 완료: {stats.TotalRemoved}개 제거, " +
                       $"{stats.ClearedLanes}개 레인 클리어, " +
                       $"발견된 노트 타입: {string.Join(", ", stats.FoundNoteTypes)}");
    }
    catch (Exception ex)
    {
        MelonLogger.Error($"[SXGTDataHook] 노트 제거 오류: {ex.Message}");
    }
}
```

### 타입 추출 프로세스 (실제 구현)

```csharp
// ExtractNoteTypesFromLane 메서드
private static void ExtractNoteTypesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    var itemProperty = noteList.GetType().GetProperty("Item");
    if (itemProperty == null) return;

    MelonLogger.Msg("[SXGTDataHook] laneData에서 노트 타입 추출 시작");

    for (int i = 0; i < beforeCount; i++)
    {
        // 최적화: 필요한 타입을 모두 찾았으면 중단
        if (_shortNoteType != null && _holdNoteType != null)
        {
            break;
        }

        try
        {
            var note = itemProperty.GetValue(noteList, new object[] { i });
            if (note != null)
            {
                // 실제 노트 타입 확인
                var actualNoteType = note.GetType();
                stats.FoundNoteTypes.Add(actualNoteType.FullName);
                
                // 노트 타입별로 저장 및 생성자 찾기
                StoreNoteTypeAndFindConstructors(actualNoteType);
                
                // 홀드 노트인지 확인
                if (IsHoldNote(note, actualNoteType))
                {
                    stats.HoldNoteCount++;
                }
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] 레인 {lane} 노트 {i} 처리 실패: {ex.Message}");
        }
    }
}

// StoreNoteTypeAndFindConstructors 메서드
private static void StoreNoteTypeAndFindConstructors(Type actualNoteType)
{
    var typeName = actualNoteType.Name;
    
    // ShortNote 타입 판별 (이름 기반)
    if (typeName.Contains("ShortNote") || typeName.Contains("Short"))
    {
        if (_shortNoteType == null)
        {
            _shortNoteType = actualNoteType;
            _actualNoteType = actualNoteType; // 기본 타입으로도 설정
            
            // ShortNote 생성자 찾기 (timing, lane)
            _shortNoteConstructor = FindShortNoteConstructor(actualNoteType);
        }
    }
    // HoldNote 타입 판별
    else if (typeName.Contains("HoldNote") || typeName.Contains("Hold"))
    {
        if (_holdNoteType == null)
        {
            _holdNoteType = actualNoteType;
            
            // HoldNote 생성자들 찾기
            FindHoldNoteConstructors(actualNoteType);
        }
    }
    // 기타 노트 타입
    else
    {
        // 첫 번째로 발견된 노트 타입 저장 (기본 타입으로 사용)
        if (_actualNoteType == null)
        {
            _actualNoteType = actualNoteType;
        }
    }
}
```

### 캐시되는 정보

| 변수명 | 타입 | 설명 | 예시 값 |
|--------|------|------|---------|
| `_actualNoteType` | Type | 기본 노트 타입 | `NoteData` 또는 난독화명 |
| `_shortNoteType` | Type | Short 노트 타입 | `ShortNote` 또는 난독화명 |
| `_holdNoteType` | Type | Hold 노트 타입 | `HoldNote` 또는 난독화명 |
| `_shortNoteConstructor` | ConstructorInfo | Short 생성자 | `ShortNote(float, int)` |
| `_holdNoteBasicConstructor` | ConstructorInfo | Hold 기본 생성자 | `HoldNote(float, int)` |
| `_holdNoteDurationConstructor` | ConstructorInfo | Hold duration 생성자 | `HoldNote(float, int, int, int, float)` |
| `_holdNoteTickTimeConstructor` | ConstructorInfo | Hold tickTime 생성자 | `HoldNote(float, int, int, int, float[])` |

### 생성자 판별 로직

```csharp
private static void CacheHoldNoteConstructors(Type holdType)
{
    var constructors = holdType.GetConstructors();
    
    foreach (var ctor in constructors)
    {
        var parameters = ctor.GetParameters();
        
        // 파라미터 개수와 타입으로 구분
        if (parameters.Length == 5)
        {
            var lastParamType = parameters[4].ParameterType;
            
            if (lastParamType == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, duration)
                _holdNoteDurationConstructor = ctor;
            }
            else if (lastParamType.IsArray && 
                     lastParamType.GetElementType() == typeof(float))
            {
                // HoldNote(timing, nType, nColor, lane, tickTime[])
                _holdNoteTickTimeConstructor = ctor;
            }
        }
        else if (parameters.Length == 2)
        {
            // HoldNote(timing, lane) - 기본 생성자
            _holdNoteBasicConstructor = ctor;
        }
    }
}
```

### 타입 추출의 중요성

1. **버전 호환성**
   - 게임 업데이트로 타입명이 바뀌어도 자동 대응
   - 하드코딩된 타입명 없이 동적 파악

2. **난독화 대응**
   - 난독화된 클래스명도 런타임에 정확히 획득
   - `a`, `b`, `c` 같은 이름이라도 구조로 판별 가능

3. **올바른 인스턴스 생성**
   - 캐시된 생성자로 정확한 타입의 노트 생성
   - 게임 코드가 예상하는 정확한 객체 타입 보장

### 타입 추출 실패 시나리오

| 상황 | 결과 | 해결 방법 |
|------|------|----------|
| 모든 레인이 비어있음 | 타입 캐시 실패 | 게임을 재시작하여 노트가 있는 곡 선택 |
| 특정 타입(Hold)만 없음 | 해당 타입 생성자 캐시 안 됨 | Hold 노트 주입 불가, Short만 가능 |
| 생성자 시그니처 변경 | 파라미터 불일치로 생성 실패 | 생성자 판별 로직 업데이트 필요 |

### 활용 예시 (CustomChartInjector에서)

```csharp
// 캐시된 타입 정보로 Short 노트 생성
if (_shortNoteConstructor != null)
{
    object shortNote = _shortNoteConstructor.Invoke(new object[] { 
        1000f,  // timing
        5       // lane
    });
    
    // laneData[5]에 추가
    AddNoteToLane(sxgtData, 5, shortNote);
}

// 캐시된 타입 정보로 Hold 노트 생성
if (_holdNoteDurationConstructor != null)
{
    object holdNote = _holdNoteDurationConstructor.Invoke(new object[] {
        2000f,  // timing
        1,      // nType (Hold)
        0,      // nColor
        3,      // lane
        500f    // duration
    });
    
    AddNoteToLane(sxgtData, 3, holdNote);
}
```

---

## 5) 레인별 "제거" (Clear/RemoveAt) - SXGTDataHook.ClearAllNotes

**파일**: [`sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs`](../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs)

### 목적

원본 노트를 **완전히 제거**하여 커스텀 노트 주입을 위한 깨끗한 상태를 만듭니다.

### 제거 전략 (실제 구현 - 2단계 안전 제거)

```csharp
// 실제 파일: sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs의 RemoveNotesFromLane 메서드
private static void RemoveNotesFromLane(object noteList, int lane, NoteRemovalStats stats)
{
    var countProp = noteList.GetType().GetProperty("Count");
    if (countProp == null) return;

    int beforeCount = (int)countProp.GetValue(noteList);
    if (beforeCount == 0) return;

    // 1단계: Clear 메서드로 제거 시도
    var clearMethod = noteList.GetType().GetMethod("Clear");
    if (clearMethod != null)
    {
        clearMethod.Invoke(noteList, null);
        
        // 제거 후 확인
        int afterCount = (int)countProp.GetValue(noteList);

        if (afterCount == 0)
        {
            // Clear 성공
            stats.TotalRemoved += beforeCount;
            stats.ClearedLanes++;
        }
        else
        {
            // Clear 실패 - RemoveAt으로 전환
            MelonLogger.Warning($"[SXGTDataHook] 레인 {lane}: Clear 실패 " +
                              $"({beforeCount} -> {afterCount}), RemoveAt으로 강제 제거 시도");
            ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
        }
    }
    else
    {
        // Clear 메서드가 없는 경우 바로 RemoveAt 사용
        ForceRemoveNotesWithRemoveAt(noteList, countProp, beforeCount, stats);
    }
}

// 2단계: RemoveAt을 사용한 강제 제거
private static void ForceRemoveNotesWithRemoveAt(object noteList, 
    PropertyInfo countProp, int beforeCount, NoteRemovalStats stats)
{
    var removeAtMethod = noteList.GetType().GetMethod("RemoveAt");
    if (removeAtMethod != null && countProp != null)
    {
        int currentCount = beforeCount;
        
        // ⚠️ 중요: 인덱스 0을 반복 제거 (뒤에서부터가 아님!)
        while (currentCount > 0)
        {
            removeAtMethod.Invoke(noteList, new object[] { 0 });
            currentCount = (int)countProp.GetValue(noteList);
        }
        
        stats.TotalRemoved += beforeCount;
        stats.ClearedLanes++;
    }
}
```

### 실제 구현의 차이점

문서 초안과 실제 코드의 주요 차이:

| 항목 | 문서 초안 | 실제 코드 |
|------|----------|----------|
| 제거 방향 | 뒤에서부터 (i = count-1; i >= 0) | **앞에서부터 반복 (RemoveAt(0))** |
| 제거 로직 | for 루프 | **while 루프 + Count 재확인** |
| 통계 수집 | 없음 | **NoteRemovalStats 객체 사용** |
| 로깅 | 간단 | **상세한 단계별 로깅** |

### 왜 RemoveAt(0)을 반복하나?

```csharp
// ✅ 실제 코드 방식 - RemoveAt(0) 반복
while (currentCount > 0)
{
    removeAtMethod.Invoke(noteList, new object[] { 0 });  // 항상 첫 번째 제거
    currentCount = (int)countProp.GetValue(noteList);     // 남은 개수 확인
}

// 왜 이 방식이 더 안전한가?
// - 항상 첫 번째 요소를 제거하므로 인덱스 범위 초과 불가능
// - 매번 Count를 확인하여 실제 제거 여부 검증
// - 무한 루프 방지 (Count가 변하지 않으면 자동 종료)
```

### 왜 2단계 제거가 필요한가?

| 단계 | 방법 | 목적 | 실패 가능성 |
|------|------|------|-------------|
| 1 | `Clear()` | 한 번에 모든 요소 제거 (빠름) | 컬렉션이 읽기 전용이거나 커스텀 구현일 때 |
| 2 | `RemoveAt()` | 개별 요소를 역순으로 제거 (안전) | `RemoveAt` 자체가 없거나 예외 발생 시 |

### 제거 순서가 중요한 이유 (업데이트)

```csharp
// ❌ 뒤에서부터 제거 (문서 초안에서 제시했던 방법)
for (int i = count - 1; i >= 0; i--)
{
    list.RemoveAt(i);  // 안전하지만 복잡
}

// ✅ 실제 구현 - 앞에서 반복 제거 (더 간단하고 안전)
while (count > 0)
{
    list.RemoveAt(0);  // 항상 첫 번째 제거
    count = list.Count; // 실제 개수 재확인
}

// 실제 구현이 더 나은 이유:
// 1. 인덱스 계산 불필요 (항상 0)
// 2. 매번 Count 검증으로 제거 실패 감지
// 3. 리플렉션 환경에서 더 안정적
```

### NoteRemovalStats 클래스 (실제 코드)

```csharp
// 노트 제거 통계를 추적하는 클래스
private class NoteRemovalStats
{
    public HashSet<string> FoundNoteTypes { get; set; } = new HashSet<string>();
    public int TotalRemoved { get; set; } = 0;
    public int ClearedLanes { get; set; } = 0;
    public int HoldNoteCount { get; set; } = 0;
}
```

### 전체 레인 제거 흐름 (실제 코드 반영)

```csharp
// ProcessNoteRemovalAndInjection에서 호출
private static void ClearAllNotes(object sxgtDataInstance, Type sxgtDataType)
{
    MelonLogger.Msg("[SXGTDataHook] 원본 노트 제거 시작");

    // laneData 필드 획득
    var laneDataField = sxgtDataType.GetField("laneData", 
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    var laneData = laneDataField.GetValue(sxgtDataInstance);
    var itemProp = laneData.GetType().GetProperty("Item");

    var stats = new NoteRemovalStats();

    // 레인 0~9 순회
    for (int lane = 0; lane <= 9; lane++)
    {
        try
        {
            var noteList = itemProp.GetValue(laneData, new object[] { lane });
            if (noteList == null) continue;

            // 1. 타입 추출 (제거 전!)
            ExtractNoteTypesFromLane(noteList, lane, stats);

            // 2. 노트 제거
            RemoveNotesFromLane(noteList, lane, stats);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"[SXGTDataHook] 레인 {lane} 처리 실패: {ex.Message}");
        }
    }

    // 3. 결과 로깅
    MelonLogger.Msg($"[SXGTDataHook] 노트 제거 완료:");
    MelonLogger.Msg($"  - 총 제거: {stats.TotalRemoved}개");
    MelonLogger.Msg($"  - 클리어한 레인: {stats.ClearedLanes}개");
    MelonLogger.Msg($"  - 발견된 타입: {string.Join(", ", stats.FoundNoteTypes)}");
    MelonLogger.Msg($"  - Hold 노트: {stats.HoldNoteCount}개");
}
```

### 제거 실패 케이스와 해결

| 증상 | 원인 | 해결 방법 |
|------|------|----------|
| Clear 후에도 노트 남음 | 읽기 전용 컬렉션 | RemoveAt 폴백 자동 실행 |
| RemoveAt도 실패 | 컬렉션이 수정 불가능 | 게임 버전 확인, laneData 접근 방식 변경 필요 |
| 일부 레인만 제거 안 됨 | 특정 레인의 컬렉션 타입이 다름 | 레인별 로그 확인 후 해당 레인 처리 로직 추가 |
| 제거 중 예외 발생 | 게임 상태 변경 중 제거 시도 | 적절한 Hook 타이밍으로 변경 (로딩 완료 후) |

### 제거 검증 방법

```csharp
// 제거 후 레인 상태 확인
private static void VerifyAllLanesCleared(object sxgtData)
{
    bool allCleared = true;
    
    for (int lane = 0; lane <= 9; lane++)
    {
        object noteList = GetNoteListForLane(sxgtData, lane);
        int count = GetCount(noteList);
        
        if (count > 0)
        {
            Logger.Warning($"레인 {lane}에 {count}개 노트 잔존");
            allCleared = false;
        }
    }
    
    if (allCleared)
    {
        Logger.Info("✓ 모든 레인이 성공적으로 비워짐");
    }
}
```

---

## 6) 레인 범위는 왜 0~9인가?

### 고정된 레인 범위

현재 코드에서 레인 번호는 **하드코딩된 상수**입니다:

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    // 레인별 처리
}
```

**사용 위치**:
- [`NoteDataExtractor.cs`](../sxtg2-mod/Processors/NoteDataExtractor.cs) - `ExtractNoteData`
- [`SXGTDataHook.cs`](../sxtg2-mod/Hooks/SXGT/SXGTDataHook.cs) - `ClearAllNotes`
- [`CustomChartInjector.cs`](../sxtg2-mod/Processors/CustomChartInjector.cs) - 노트 주입

### 레인 범위 선택 근거

| 이유 | 설명 |
|------|------|
| **게임 사양** | 대부분의 리듬 게임은 5~10개 레인 사용 |
| **BMS 표준** | BMS는 최대 36개 채널이지만 실제 노트는 10개 레인 내 |
| **안전 범위** | 0~9로 고정하면 대부분의 곡을 커버 가능 |
| **성능** | 10개 레인만 순회하므로 오버헤드 최소 |

### 레인 수 확장이 필요한 경우

게임이 10개 이상의 레인을 사용한다면:

```csharp
// 동적 레인 범위 구하기
private static int GetMaxLaneCount(object sxgtData)
{
    var laneData = GetLaneDataDictionary(sxgtData);
    
    // Dictionary의 Keys 프로퍼티로 실제 레인 번호 확인
    var keysProperty = laneData.GetType().GetProperty("Keys");
    var keys = keysProperty.GetValue(laneData);
    
    // 최대 키 값 찾기
    int maxLane = 0;
    foreach (object key in (IEnumerable)keys)
    {
        int lane = (int)key;
        if (lane > maxLane) maxLane = lane;
    }
    
    return maxLane;
}

// 사용
int maxLane = GetMaxLaneCount(sxgtData);
for (int lane = 0; lane <= maxLane; lane++)
{
    // ...
}
```

### BMS와 레인 매핑

| BMS 채널 | 의미 | laneData 레인 |
|----------|------|---------------|
| `#xxx11` | Player 1, Lane 1 | 0 |
| `#xxx12` | Player 1, Lane 2 | 1 |
| `#xxx13` | Player 1, Lane 3 | 2 |
| `#xxx14` | Player 1, Lane 4 | 3 |
| `#xxx15` | Player 1, Lane 5 | 4 |
| `#xxx16` | Player 1, Lane 6 | 5 |
| `#xxx17` | Player 1, Lane 7 | 6 |
| `#xxx18` | Player 1, Lane 8 | 7 |
| `#xxx19` | Player 1, Lane 9 | 8 |
| `#xxx1A` | Player 1, Lane A (10번째) | 9 |

---

