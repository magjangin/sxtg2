# 레인별 추출(laneData) 상세 - sxtg2 기준 (Part 3)

> [메인 문서로 돌아가기](LANE_EXTRACTION.md) | [LANE_EXTRACTION_PART2.md](LANE_EXTRACTION_PART2.md)

## 7) 디버깅 체크리스트

레인별 추출/제거가 제대로 작동하는지 확인하기 위한 단계별 점검 사항입니다.

### 7.1) 레인 접근 확인

**확인 항목**:
- [ ] `laneData` 필드를 찾았는가?
- [ ] `laneData`가 null이 아닌가?
- [ ] Dictionary의 `Item` 프로퍼티를 획득했는가?

**확인 방법**:
```csharp
Logger.Debug($"laneData 타입: {laneData?.GetType().FullName ?? "null"}");
Logger.Debug($"laneData Keys 개수: {GetDictionaryKeyCount(laneData)}");
```

**예상 로그**:
```
[DEBUG] laneData 타입: System.Collections.Generic.Dictionary`2[System.Int32,System.Collections.Generic.List`1[NoteData]]
[DEBUG] laneData Keys 개수: 10
```

### 7.2) 타입 추출 확인

**확인 항목**:
- [ ] `_actualNoteType`이 캐시되었는가?
- [ ] `_shortNoteType` / `_holdNoteType`이 캐시되었는가?
- [ ] 생성자들이 모두 캐시되었는가?

**확인 방법**:
```csharp
Logger.Info($"[타입 캐시 상태]");
Logger.Info($"  actualNoteType: {_actualNoteType?.FullName ?? "없음"}");
Logger.Info($"  shortNoteType: {_shortNoteType?.FullName ?? "없음"}");
Logger.Info($"  holdNoteType: {_holdNoteType?.FullName ?? "없음"}");
Logger.Info($"  shortConstructor: {_shortNoteConstructor != null}");
Logger.Info($"  holdDurationConstructor: {_holdNoteDurationConstructor != null}");
```

**예상 로그**:
```
[INFO] [타입 캐시 상태]
[INFO]   actualNoteType: Game.NoteData
[INFO]   shortNoteType: Game.ShortNote
[INFO]   holdNoteType: Game.HoldNote
[INFO]   shortConstructor: True
[INFO]   holdDurationConstructor: True
```

### 7.3) 노트 제거 확인

**확인 항목**:
- [ ] 모든 레인의 노트 개수가 0이 되었는가?
- [ ] "레인별 노트 개수" 로그가 찍히는가?
- [ ] RemoveAt 폴백이 실행되었는가?

**확인 방법**:
```csharp
// 제거 전
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[제거 전] 레인 {lane}: {count}개");
}

// 제거 수행
ClearAllNotes(sxgtData);

// 제거 후
for (int lane = 0; lane <= 9; lane++)
{
    int count = GetLaneNoteCount(sxgtData, lane);
    Logger.Info($"[제거 후] 레인 {lane}: {count}개");
}
```

**예상 로그**:
```
[INFO] [제거 전] 레인 0: 45개
[INFO] [제거 전] 레인 1: 38개
...
[INFO] [SXGTDataHook] 원본 노트 제거 시작
[INFO] [제거 후] 레인 0: 0개
[INFO] [제거 후] 레인 1: 0개
...
```

### 7.4) NoteDataExtractor 동작 확인

**확인 항목**:
- [ ] 추출된 노트 개수가 원본과 일치하는가?
- [ ] `timing` 값이 0이 아닌 실제 값인가?
- [ ] `nType` / `nColor`가 유효한 값인가?

**확인 방법**:
```csharp
var notes = NoteDataExtractor.ExtractNoteData(sxgtData, _actualNoteType);

Logger.Info($"총 추출된 노트: {notes.Count}개");
Logger.Info($"평균 timing: {notes.Average(n => n.Timing)}ms");
Logger.Info($"Short 노트: {notes.Count(n => n.Type == 0)}개");
Logger.Info($"Hold 노트: {notes.Count(n => n.Type == 1)}개");
```

**예상 로그**:
```
[INFO] 총 추출된 노트: 384개
[INFO] 평균 timing: 125430.5ms
[INFO] Short 노트: 312개
[INFO] Hold 노트: 72개
```

### 7.5) 문제 진단 플로우차트

```
노트가 제대로 추출되지 않음
  ↓
timing이 모두 0인가?
  ├─ Yes → noteDataType 불일치
  │         → note.GetType()으로 실제 타입 확인
  └─ No  → 노트 개수가 0인가?
            ├─ Yes → laneData 접근 실패
            │         → laneData null 체크
            │         → Dictionary Item 프로퍼티 확인
            └─ No  → 일부 레인만 실패?
                      ├─ Yes → 해당 레인 예외 로그 확인
                      └─ No  → 정상 동작
```

### 7.6) 자주 발생하는 오류와 해결

| 오류 메시지 | 원인 | 해결 |
|-------------|------|------|
| `NullReferenceException at laneData` | laneData 필드를 찾지 못함 | 필드명 확인, 게임 버전 체크 |
| `TargetInvocationException` | 잘못된 파라미터로 생성자 호출 | 생성자 시그니처 재확인 |
| `ArgumentOutOfRangeException` | 존재하지 않는 레인 접근 | Dictionary ContainsKey 체크 |
| `InvalidCastException` | 타입 변환 실패 | 실제 타입 확인, 캐스트 제거 |

---

## 8) 성능 최적화 팁

### 8.1) 불필요한 리플렉션 호출 줄이기

```csharp
// ❌ 매번 리플렉션
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = note.GetType().GetField("timing").GetValue(note);  // 매번 GetField!
}

// ✅ 필드 정보 캐싱
var timingField = noteType.GetField("timing");
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });
    var timing = timingField.GetValue(note);  // 캐시된 FieldInfo 사용
}
```

### 8.2) 빈 레인 스킵

```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = GetNoteListForLane(sxgtData, lane);
    int count = GetCount(noteList);
    
    if (count == 0)
    {
        continue;  // 빈 레인은 처리 안 함
    }
    
    // 실제 처리
}
```

### 8.3) 병렬 처리 (주의해서 사용)

```csharp
// 읽기 전용 작업만 병렬화 가능
Parallel.For(0, 10, lane =>
{
    try
    {
        var notes = ExtractNotesFromLane(sxgtData, lane);
        ProcessNotes(notes);
    }
    catch (Exception ex)
    {
        Logger.Error($"레인 {lane} 처리 오류: {ex}");
    }
});

// ⚠️ 주의: laneData 수정 작업은 병렬화하면 안 됨!
```

### 8.4) 메모리 효율

```csharp
// ❌ 매번 새 배열 생성
for (int i = 0; i < count; i++)
{
    var note = noteItemProp.GetValue(noteList, new object[] { i });  // 새 배열!
}

// ✅ 배열 재사용
object[] indexArgs = new object[1];
for (int i = 0; i < count; i++)
{
    indexArgs[0] = i;
    var note = noteItemProp.GetValue(noteList, indexArgs);
}
```

---

## 9) 요약

### 작업별 비교표

| 작업 | 담당 클래스 | 핵심 메서드 | laneData 수정 여부 | 주요 목적 |
|------|------------|-------------|-------------------|----------|
| **타입 정보 수집** | `SXGTDataHook` | `ClearAllNotes` | ❌ (읽기 전) | 런타임 타입 캐싱 |
| **노트 제거** | `SXGTDataHook` | `ClearAllNotes` | ✅ (수정) | 원본 노트 삭제 |
| **노트 분석/추출** | `NoteDataExtractor` | `ExtractNoteData` | ❌ (읽기만) | 통계/분석 |
| **커스텀 노트 주입** | `CustomChartInjector` | `InjectNotes` | ✅ (추가) | BMS 노트 추가 |

### 핵심 원칙

1. **리플렉션 패턴**
   - 모든 레인 접근은 리플렉션 + indexer 패턴 사용
   - 난독화 대응을 위해 런타임 타입 정보 활용

2. **타입 추출**
   - 타입 정보는 런타임에 실제 객체에서 추출
   - 버전 변경/난독화에 자동 대응

3. **안전 제거**
   - 노트 제거는 2단계 안전 제거 (Clear → RemoveAt 폴백)
   - 역순 제거로 인덱스 오류 방지

4. **고정 레인 범위**
   - 레인 범위는 0~9 고정 (필요시 동적 확장 가능)
   - BMS 채널 `#xxx11`~`#xxx1A`에 대응

5. **오류 격리**
   - 개별 레인 오류는 격리 처리 (다른 레인에 영향 없음)
   - try-catch로 각 레인 독립 처리

### 전체 처리 흐름

```
1. 곡 선택/로딩
   ↓
2. SXGTData 객체 생성 (게임 내부)
   ↓
3. laneData 접근 (리플렉션)
   ↓
4. 타입 정보 수집 (첫 노트에서)
   ├─ _shortNoteType 캐시
   ├─ _holdNoteType 캐시
   └─ 생성자 캐시
   ↓
5. 원본 노트 제거 (Clear/RemoveAt)
   ├─ 레인 0: Clear
   ├─ 레인 1: Clear
   └─ ...
   ↓
6. 커스텀 노트 주입 (BMS 파싱 결과)
   ├─ ShortNote 생성 → 레인에 추가
   └─ HoldNote 생성 → 레인에 추가
   ↓
7. 게임 플레이 시작
```

### 개선 방향 제안

1. **동적 레인 범위**: 게임이 10개 이상의 레인을 사용할 경우를 대비한 동적 범위 설정
2. **타입 검증**: 캐시된 타입 정보의 유효성 검사 강화
3. **성능 프로파일링**: 병목 구간 식별 및 최적화
4. **오류 복구**: 제거 실패 시 재시도 로직 추가
5. **로깅 개선**: 더 상세한 디버그 정보 제공
