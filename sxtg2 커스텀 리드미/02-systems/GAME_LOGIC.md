[한국어](GAME_LOGIC.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/GAME_LOGIC.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/GAME_LOGIC.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/GAME_LOGIC.md)

# 게임 로직 분석

이 문서는 **Sixtar Gate STARTRAIL** 게임의 실제 로직을 분석한 것입니다. 실제 게임 타입 구조, 노트 생성 과정, 타입 추출 방법, 실행 시점 등을 상세히 설명합니다.

## 목차

1. [게임 타입 구조](#게임-타입-구조)
2. [laneData 구조](#lanedata-구조)
3. [노트 생성 과정](#노트-생성-과정)
4. [타입 추출 과정](#타입-추출-과정)
5. [실행 시점](GAME_LOGIC_PART2.md#실행-시점)
6. [주요 메서드 호출 순서](GAME_LOGIC_PART2.md#주요-메서드-호출-순서)

---

## 게임 타입 구조

### Note 타입 계층

게임은 다음과 같은 노트 타입 계층 구조를 사용합니다:

```
RhythmGame.Note (base 클래스)
├── RhythmGame.ShortNote (일반 노트)
└── RhythmGame.HoldNote (홀드 노트)
```

### ShortNote 클래스

**용도**: 일반 노트 (BMS 값 01)

**주요 필드**:
- `timing` (float): 노트 타이밍 (초)
- `nType` (NoteType): SHORT
- `nColor` (NoteColor): BLUE 또는 RED  
  - **코드 기준 규칙**: 레인 4, 5 → `RED`, 그 외 → `BLUE`
- `targetLane` (int): 레인 번호 (0-9)
- `referObject` (GameObject): 참조 게임 오브젝트
- `luckyScore` (int): 행운 점수
- `nAction` (NoteAction): 노트 액션

**생성자**:
- `ShortNote(float timing, int targetLane)`: 기본 생성자
- 생성 후 `nType`, `nColor` 필드를 설정

### HoldNote 클래스

**용도**: 홀드 노트 (BMS 값 02-03, 04-05)

**주요 필드**:
- `timing` (float): 노트 타이밍 (초)
- `nType` (NoteType): HOLD
- `nColor` (NoteColor): BLUE, RED, 또는 OPEN  
  - **코드 기준 규칙**:
    - OPEN/CLOSE(레인 9) → `OPEN`
    - 레인 4, 5 → `RED`
    - 그 외 → `BLUE`
- `targetLane` (int): 레인 번호 (0-9)
- `duration` (float): 홀드 지속 시간 (초) ⭐ **중요**
- `tickTime` (float[]): 틱 시간 배열 ⭐ **중요**
- `tickLength` (int): 틱 개수
- `tickJudge` (bool[]): 틱 판정 배열
- `isFinished` (bool): 완료 여부
- `isHeadJudged` (bool): 헤드 판정 여부
- `elapsedTick` (int): 경과 틱 수
- `referObject` (GameObject): 참조 게임 오브젝트
- `luckyScore` (int): 행운 점수
- `nAction` (NoteAction): 노트 액션

**생성자 옵션**:
1. `HoldNote(float timing, int targetLane)` + 필드 설정
2. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float duration)`
3. `HoldNote(float timing, NoteType nType, NoteColor nColor, int targetLane, float[] tickTime)`

**중요**: 홀드 노트 생성 시 **생성자에 duration 또는 tickTime을 전달**해야 합니다!

---

## laneData 구조

### 타입 정의

```csharp
laneData: Dictionary<int, List<RhythmGame.Note>>
```

- **키**: 레인 번호 (0-9)
- **값**: 해당 레인의 노트 리스트
- **제네릭 타입**: `List<Note>` (base 타입)

### 타입 호환성

**중요**: `List<Note>`에 파생 타입(`ShortNote`, `HoldNote`)을 추가할 수 있습니다!

```csharp
// 가능: 파생 타입을 base 타입으로 자동 캐스팅
List<Note> noteList = ...;
noteList.Add(new ShortNote(...));  // ✅ 가능
noteList.Add(new HoldNote(...));    // ✅ 가능
```

### 실제 타입 확인

laneData에서 실제 노트 타입을 확인하려면:

```csharp
var noteList = laneData[0];  // List<Note>
var firstNote = noteList[0];
var actualType = firstNote.GetType();  // 실제 타입: ShortNote 또는 HoldNote
```

---

## 노트 생성 과정

### ShortNote 생성

**1단계: 생성자 호출**
```csharp
var note = new ShortNote(timing, targetLane);
```

**2단계: 필드 설정**
```csharp
note.nType = NoteType.SHORT;
note.nColor = NoteColor.BLUE;  // 또는 RED
```

**참고(코드 기준 색상 규칙):**
- 레인 4, 5 → `RED`
- 레인 9(OPEN/CLOSE) → `OPEN` (HoldNote)
- 그 외 → `BLUE`

**3단계: laneData에 추가**
```csharp
laneData[lane].Add(note);
```

### HoldNote 생성

**방법 1: 생성자에 duration 전달 (권장)**
```csharp
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, duration);
// tickTime은 생성자 내부에서 자동 생성됨
```

**방법 2: 생성자에 tickTime 전달**
```csharp
var tickTimeArray = GenerateTickTimeArray(timing, duration);
var note = new HoldNote(timing, NoteType.HOLD, NoteColor.BLUE, targetLane, tickTimeArray);
```

**방법 3: 기본 생성자 + 필드 설정**
```csharp
var note = new HoldNote(timing, targetLane);
note.nType = NoteType.HOLD;
note.nColor = NoteColor.BLUE;
note.duration = duration;
note.tickTime = GenerateTickTimeArray(timing, duration);
note.tickLength = note.tickTime.Length;
note.tickJudge = new bool[note.tickLength];
note.isFinished = false;
note.isHeadJudged = false;
note.elapsedTick = 0;
```

### tickTime 배열 생성

**규칙**:
- 첫 틱 시작: `timing + 0.188초`
- 틱 간격: `0.094초`
- 마지막 틱: `timing + duration` 이전

**예시**:
```
timing = 91.500초
duration = 1.500초

첫 틱: 91.688초 (91.500 + 0.188)
틱 간격: 0.094초
틱들: 91.688, 91.782, 91.876, ..., 92.813
마지막 틱: 92.813초 (91.500 + 1.500 = 93.000 이전)
```

---

## 타입 추출 과정

### laneData에서 실제 타입 추출

**1단계: SXGTData 생성자 호출 시점에 접근**
```csharp
// SXGTData 생성자 후킹
private static void SXGTDataConstructorPostfix(ref object __instance)
{
    var laneData = __instance.laneData;
    // 이 시점에 laneData에 원본 노트가 있음
}
```

**2단계: 각 레인의 노트 확인**
```csharp
for (int lane = 0; lane <= 9; lane++)
{
    var noteList = laneData[lane];
    for (int i = 0; i < noteList.Count; i++)
    {
        var note = noteList[i];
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

**3단계: 타입별 생성자 찾기**
```csharp
// ShortNote 생성자
var shortNoteConstructors = _shortNoteType.GetConstructors();

// HoldNote 생성자
var holdNoteConstructors = _holdNoteType.GetConstructors();
```

### 타입별 노트 생성

**일반 노트 (Normal) → ShortNote**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetShortNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

**홀드 노트 (Long, Open) → HoldNote**
```csharp
var noteType = Hooks.SXGT.SXGTDataHook.GetHoldNoteType();
var note = CreateGameNote(parsedNote, noteType);
```

---

---

## 이어지는 내용 (Part 2)

- [GAME_LOGIC_PART2.md](GAME_LOGIC_PART2.md)
