[한국어](LANE_EXTRACTION.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/LANE_EXTRACTION.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/LANE_EXTRACTION.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/LANE_EXTRACTION.md)

# 레인별 추출(laneData) 상세 - sxtg2 기준

이 문서는 `SXGTData.laneData`에서 **레인(0~9)별로 노트를 추출/분석/제거**하는 로직을 "코드 그대로" 이해할 수 있게 정리한 문서입니다.

---

## 목차
1. [laneData는 무엇인가?](#1-lanedata는-무엇인가)
2. [레인별 접근 - 공통 리플렉션 패턴](#2-레인별-접근---공통-리플렉션-패턴)
3. [레인별 "추출" (읽기/분석)](#3-레인별-추출-읽기분석---notedataextractor)
4. [레인별 "타입 추출" (생성자 캐시)](LANE_EXTRACTION_PART2.md#4-레인별-타입-추출-실제-타입생성자-캐시---sxgtdatahook)
5. [레인별 "제거" (Clear/RemoveAt)](LANE_EXTRACTION_PART2.md#5-레인별-제거-clearremoveat---sxgtdatahookclearallnotes)
6. [레인 범위는 왜 0~9인가?](LANE_EXTRACTION_PART2.md#6-레인-범위는-왜-09인가)
7. [디버깅 체크리스트](LANE_EXTRACTION_PART3.md#7-디버깅-체크리스트)
8. [성능 최적화 팁](LANE_EXTRACTION_PART3.md#8-성능-최적화-팁)
9. [요약](LANE_EXTRACTION_PART3.md#9-요약)

---

## 1) laneData는 무엇인가?

### 구조 설명

`SXGTData` 클래스 내부에 있는 `laneData` 필드는 게임의 모든 노트를 **레인별로 분류하여 저장**하는 핵심 데이터 구조입니다.

**타입**: `Dictionary<int, List<NoteType>>`
- **키(int)**: 레인 번호 (0~9, 총 10개 레인)
- **값(List)**: 해당 레인에 배치된 모든 노트 객체의 리스트

### 시각적 표현

```
laneData
├─ [0] → List<Note> { ShortNote(100ms), HoldNote(500ms), ... }
├─ [1] → List<Note> { ShortNote(200ms), ... }
├─ [2] → List<Note> { ... }
├─ ...
└─ [9] → List<Note> { ... }
```

### 중요 포인트

1. **타입 다형성**
   - 리스트의 선언 타입은 base 타입(`Note`)이지만
   - 실제 인스턴스는 `ShortNote`, `HoldNote` 등 **파생 타입**
   - 따라서 런타임에 `note.GetType()`으로 실제 타입을 확인해야 함

2. **레인 번호 의미**
   - 0~9: 게임의 물리적 레인 위치
   - 각 레인은 독립적인 노트 시퀀스를 가짐
   - BMS에서 `#xxx1y`의 `y` 값이 레인 번호에 대응

3. **시간 순서 보장**
   - 각 레인 내의 노트는 일반적으로 `timing` 기준 오름차순 정렬
   - 하지만 보장되지 않을 수 있으므로 필요시 명시적 정렬 필요

---

## 2) 레인별 접근 - 공통 리플렉션 패턴

### 왜 리플렉션이 필요한가?

게임 코드는 난독화되어 있어 타입명/필드명이 정확하지 않습니다. 따라서 **런타임 리플렉션**으로 동적 접근이 필수입니다.

### 공통 접근 패턴 (단계별 분석)

```csharp
// Step 1: laneData 필드 획득
FieldInfo laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

// Step 2: 실제 laneData 객체 가져오기 (Dictionary<int, List<Note>>)
object laneData = laneDataField.GetValue(sxgtDataInstance);

// Step 3: Dictionary의 indexer 프로퍼티 찾기 (Item[int key])
PropertyInfo itemProp = laneData.GetType().GetProperty("Item");

// Step 4: 특정 레인의 노트 리스트 가져오기
object noteList = itemProp.GetValue(laneData, new object[] { laneNumber });
```

### 단계별 설명

| 단계 | 목적 | 주의사항 |
|------|------|----------|
| 1 | `laneData` 필드 메타정보 획득 | 필드명이 난독화될 수 있음 |
| 2 | 인스턴스에서 실제 Dictionary 객체 추출 | `null` 체크 필수 |
| 3 | Dictionary의 `[]` 연산자 접근 | `Item` 프로퍼티는 C# indexer의 내부 구현 |
| 4 | 레인 번호로 List 조회 | 해당 레인이 없으면 예외 발생 가능 |

### 사용 위치

이 패턴은 프로젝트 전반에서 반복 사용됩니다:

| 파일 | 메서드 | 용도 |
|------|--------|------|
| `Helpers/Finders/NoteDataFinder.cs` | `GetLaneNotes(...)` | 특정 레인의 노트 목록 조회 |
| `NoteDataExtractor.cs` | `ExtractNoteData(...)` | 전체 레인 순회하며 노트 정보 추출 |
| `SXGTDataHook.cs` | `ClearAllNotes(...)` | 전체 레인 순회하며 노트 제거 + 타입 캐시 |

### 왜 직접 접근하지 않나?

```csharp
// ❌ 불가능 (난독화된 타입명/컴파일 타임에 알 수 없음)
var laneData = sxgtData.laneData;
var notes = laneData[0];

// ✅ 가능 (런타임 리플렉션)
var noteList = itemProp.GetValue(laneData, new object[] { 0 });
```

---

## 3) 레인별 "추출" (읽기/분석) - NoteDataExtractor

**파일**: `sxtg2-mod/Processors/NoteDataExtractor.cs`

### 목적

원본 `laneData`를 **수정하지 않고**, 모든 레인의 노트를 순회하며 필요한 정보만 추출하여 분석용 데이터로 변환합니다.

### 추출 대상 정보

각 노트에서 다음 필드를 추출합니다:

| 필드명 | 타입 | 의미 |
|--------|------|------|
| `timing` | float/double | 노트 타이밍 (밀리초) |
| `nType` | int/enum | 노트 타입 (Short=0, Hold=1 등) |
| `nColor` | int/enum | 노트 색상/레인 정보 |

### 동작 흐름 (실제 코드 기반)

```csharp
// 실제 파일: sxtg2-mod/Processors/NoteDataExtractor.cs
public static List<NoteInfo> ExtractNoteData(object laneData, Type noteDataType)
{
    var notes = new List<NoteInfo>();
    
    try
    {
        if (laneData == null || noteDataType == null)
            return notes;

        // 1. laneData에서 Item 프로퍼티 획득
        var laneDataType = laneData.GetType();
        var itemProp = laneDataType.GetProperty("Item");

        // 2. 각 레인에서 노트 추출 (0~9)
        for (int lane = 0; lane <= 9; lane++)
        {
            try
            {
                // 3. 레인의 노트 리스트 가져오기
                var noteList = itemProp.GetValue(laneData, new object[] { lane });
                if (noteList != null)
                {
                    // 4. Count 프로퍼티로 노트 개수 확인
                    var countProperty = noteList.GetType().GetProperty("Count");
                    if (countProperty != null)
                    {
                        var count = (int)countProperty.GetValue(noteList);
                        
                        // 5. Item[index]로 각 노트 접근
                        for (int i = 0; i < count; i++)
                        {
                            var itemProperty = noteList.GetType().GetProperty("Item");
                            if (itemProperty != null)
                            {
                                // 6. 개별 노트 객체 가져오기
                                var note = itemProperty.GetValue(noteList, new object[] { i });
                                if (note != null)
                                {
                                    // 7. 노트 필드 값 추출 (ExtractNoteInfo 호출)
                                    var noteInfo = ExtractNoteInfo(note, noteDataType, lane);
                                    if (noteInfo != null)
                                    {
                                        notes.Add(noteInfo);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // 개별 레인 추출 실패는 무시
            }
        }
    }
    catch (Exception ex)
    {
        MelonLogger.Warning($"[NoteDataExtractor] 노트 데이터 추출 실패: {ex.Message}");
    }

    return notes;
}

// 개별 노트 정보 추출 (별도 메서드)
private static NoteInfo ExtractNoteInfo(object note, Type noteDataType, int lane)
{
    try
    {
        // BindingFlags로 public/private 필드 모두 검색
        var timingField = noteDataType.GetField("timing", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nTypeField = noteDataType.GetField("nType", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var nColorField = noteDataType.GetField("nColor", 
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        var timing = timingField != null ? (float)timingField.GetValue(note) : 0f;
        var nType = nTypeField != null ? nTypeField.GetValue(note) : null;
        var nColor = nColorField != null ? nColorField.GetValue(note) : null;

        return new NoteInfo
        {
            Timing = timing,
            Lane = lane,
            NoteType = nType,  // 실제 코드는 NoteType 사용
            NoteColor = nColor // 실제 코드는 NoteColor 사용
        };
    }
    catch
    {
        return null;
    }
}
```

### 주요 특징 (실제 구현 기준)

1. **파라미터 차이**
   - 문서 초안: `ExtractNoteData(object sxgtData, Type noteDataType)`
   - **실제 코드**: `ExtractNoteData(object laneData, Type noteDataType)`
   - ⚠️ 첫 번째 인자가 `sxgtData`가 아니라 **`laneData` 자체**를 받음!

2. **비파괴적 읽기**
   - 원본 `laneData`를 수정하지 않음
   - 게임 로직에 영향 없이 분석 가능

3. **개별 레인 격리**
   - 한 레인의 오류가 다른 레인 처리를 막지 않음
   - `try-catch`로 각 레인 독립 처리 (예외 메시지 없이 조용히 스킵)

4. **타입 불일치 처리**
   - `noteDataType` 파라미터로 필드 조회 타입 지정
   - 잘못된 타입이 전달되면 필드를 찾지 못해 기본값(0 또는 null) 반환

5. **BindingFlags 사용**
   - `Public | NonPublic | Instance`로 private 필드도 접근 가능
   - 난독화된 필드에도 대응

### 실패 케이스와 해결

| 증상 | 원인 | 해결 방법 |
|------|------|----------|
| 모든 `timing`이 0 | `noteDataType` 불일치 | 실제 노트 타입으로 교체 (`note.GetType()`) |
| 특정 레인만 추출 실패 | 해당 레인이 비어있거나 null | 정상 동작 (빈 레인은 스킵) |
| Count는 있는데 Item 접근 실패 | 컬렉션 타입이 List가 아님 | 다른 접근 방식 필요 (GetEnumerator 등) |

### 활용 예시 (실제 호출 방식)

```csharp
// ⚠️ 주의: laneData 객체를 직접 전달해야 함
// sxgtData에서 laneData를 먼저 추출
var laneDataField = sxgtDataType.GetField("laneData", 
    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
var laneData = laneDataField.GetValue(sxgtDataInstance);

// NoteDataExtractor 호출
var extractedNotes = NoteDataExtractor.ExtractNoteData(laneData, actualNoteType);

// 레인별 노트 개수 확인
var laneNoteCounts = extractedNotes.GroupBy(n => n.Lane)
                                   .ToDictionary(g => g.Key, g => g.Count());

// 타이밍 분포 확인
if (extractedNotes.Count > 0)
{
    var timingRange = new {
        Min = extractedNotes.Min(n => n.Timing),
        Max = extractedNotes.Max(n => n.Timing)
    };
    
    // 타입별 분포 (NoteType은 object 타입이므로 ToString() 비교)
    MelonLogger.Msg($"총 추출된 노트: {extractedNotes.Count}개");
    MelonLogger.Msg($"타이밍 범위: {timingRange.Min}ms ~ {timingRange.Max}ms");
}
```

---

---

## 이어지는 내용 (Part 2)

- [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)
- [LANE_EXTRACTION_PART3.md](LANE_EXTRACTION_PART3.md)
