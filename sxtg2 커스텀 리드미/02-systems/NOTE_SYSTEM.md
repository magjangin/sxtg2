[한국어](NOTE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/NOTE_SYSTEM.md) · [日本語](../../sxtg2%20커스텀%20리드미-ja/02-systems/NOTE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/NOTE_SYSTEM.md)

# 🎵 노트 시스템

**노트 생성, 변환 및 주입 시스템**

---

## 노트 타입

```csharp
// ParsedNote (BMS → 중간 형식)
public class ParsedNote
{
    public float Time { get; set; }        // 초 단위
    public int Lane { get; set; }          // 0-9
    public NoteType NoteType { get; set; } // Normal, Long, Open
    public float Length { get; set; }      // 홀드 길이
}

// 게임 노트
RhythmGame.ShortNote  // 일반 노트
RhythmGame.HoldNote   // 홀드 노트
```

---

## 노트 생성

### ShortNote 생성

```csharp
public static object CreateShortNote(ParsedNote parsed)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    // 생성
    var note = constructor.Invoke(new object[] { 
        parsed.Time, 
        parsed.Lane 
    });
    
    // 필드 설정
    SetField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetField(note, "nColor", GetNoteColor(parsed.Lane));
    SetField(note, "targetLane", parsed.Lane);
    SetField(note, "timing", parsed.Time);
    
    return note;
}
```

### HoldNote 생성

```csharp
public static object CreateHoldNote(ParsedNote parsed)
{
    var type = TypeCache.HoldNoteType;
    
    // 생성자 찾기 (duration 받는 버전)
    var constructor = type.GetConstructor(new[] { 
        typeof(float),  // timing
        typeof(object), // nType
        typeof(object), // nColor
        typeof(int),    // targetLane
        typeof(float)   // duration
    });
    
    // 생성
    var note = constructor.Invoke(new object[] { 
        parsed.Time,
        GetEnumValue("NoteType", "HOLD"),
        GetNoteColor(parsed.Lane),
        parsed.Lane,
        parsed.Length
    });
    
    // tickTime 생성
    var tickTime = GenerateTickTimeArray(parsed.Time, parsed.Length);
    SetField(note, "tickTime", tickTime);
    SetField(note, "tickLength", tickTime.Length);
    SetField(note, "tickJudge", new bool[tickTime.Length]);
    SetField(note, "isFinished", false);
    SetField(note, "isHeadJudged", false);
    SetField(note, "elapsedTick", 0);
    
    return note;
}
```

---

## tickTime 생성

```csharp
public static float[] GenerateTickTimeArray(float timing, float duration)
{
    const float FIRST_TICK_OFFSET = 0.188f;
    const float TICK_INTERVAL = 0.094f;
    
    var tickList = new List<float>();
    var endTime = timing + duration;
    var currentTime = timing + FIRST_TICK_OFFSET;
    
    while (currentTime < endTime)
    {
        tickList.Add(currentTime);
        currentTime += TICK_INTERVAL;
    }
    
    return tickList.ToArray();
}

// 예시
// timing = 91.5, duration = 1.5
// tickTime = [91.688, 91.782, 91.876, ..., 92.813]
```

---

## 노트 색상 규칙

```csharp
public static object GetNoteColor(int lane)
{
    // OPEN/CLOSE (레인 9)
    if (lane == 9)
        return GetEnumValue("NoteColor", "OPEN");
    
    // RED (레인 4, 5)
    if (lane == 4 || lane == 5)
        return GetEnumValue("NoteColor", "RED");
    
    // BLUE (나머지)
    return GetEnumValue("NoteColor", "BLUE");
}
```

---

## 노트 주입

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    if (_parsedBmsNotes == null || _parsedBmsNotes.Count == 0)
        return;
    
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);
    
    // 레인별 그룹화
    var notesByLane = _parsedBmsNotes
        .GroupBy(n => n.Lane)
        .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Time).ToList());
    
    // 각 레인에 주입
    foreach (var kvp in notesByLane)
    {
        int lane = kvp.Key;
        var notes = kvp.Value;
        
        var laneList = laneData[lane];
        laneList.Clear();
        
        foreach (var parsed in notes)
        {
            object gameNote;
            
            if (parsed.NoteType == NoteType.Normal)
                gameNote = CreateShortNote(parsed);
            else
                gameNote = CreateHoldNote(parsed);
            
            laneList.Add(gameNote);
        }
        
        MelonLogger.Msg($"레인 {lane}: {notes.Count}개 노트 주입");
    }
}
```

---

## 노트 매칭 (홀드)

```csharp
public static void MatchHoldNotes(List<ParsedNote> notes)
{
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // 홀드 시작 (02)
            if (note.NoteType == NoteType.Long)
            {
                // 다음 HoldEnd (03) 찾기
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var endNote = laneNotes[j];
                    
                    if (endNote.NoteType == NoteType.HoldEnd)
                    {
                        // 길이 계산
                        note.Length = endNote.Time - note.Time;
                        
                        // 끝 노트 제거
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
            
            // OPEN (04)
            else if (note.NoteType == NoteType.Open)
            {
                // 다음 CLOSE (05) 찾기
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var closeNote = laneNotes[j];
                    
                    if (closeNote.NoteType == NoteType.Close)
                    {
                        note.Length = closeNote.Time - note.Time;
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
        }
    }
    
    // HoldEnd, Close 노트 제거
    notes.RemoveAll(n => 
        n.NoteType == NoteType.HoldEnd || 
        n.NoteType == NoteType.Close
    );
}
```

---

## 노트 검증

```csharp
public static bool ValidateNote(ParsedNote note)
{
    // 시간 검증
    if (note.Time < 0)
    {
        MelonLogger.Warning($"잘못된 시간: {note.Time}");
        return false;
    }
    
    // 레인 검증
    if (note.Lane < 0 || note.Lane > 9)
    {
        MelonLogger.Warning($"잘못된 레인: {note.Lane}");
        return false;
    }
    
    // 홀드 길이 검증
    if ((note.NoteType == NoteType.Long || note.NoteType == NoteType.Open) 
        && note.Length <= 0)
    {
        MelonLogger.Warning($"잘못된 홀드 길이: {note.Length}");
        return false;
    }
    
    return true;
}
```

---

## 노트 정렬

```csharp
public static void SortNotes(List<ParsedNote> notes)
{
    // 시간 → 레인 순으로 정렬
    notes.Sort((a, b) =>
    {
        int timeCompare = a.Time.CompareTo(b.Time);
        if (timeCompare != 0)
            return timeCompare;
        
        return a.Lane.CompareTo(b.Lane);
    });
}
```

---

## 노트 통계

```csharp
public static void LogNoteStatistics(List<ParsedNote> notes)
{
    var total = notes.Count;
    var normal = notes.Count(n => n.NoteType == NoteType.Normal);
    var hold = notes.Count(n => n.NoteType == NoteType.Long);
    var open = notes.Count(n => n.NoteType == NoteType.Open);
    
    MelonLogger.Msg($"=== 노트 통계 ===");
    MelonLogger.Msg($"총 노트: {total}");
    MelonLogger.Msg($"일반: {normal}");
    MelonLogger.Msg($"홀드: {hold}");
    MelonLogger.Msg($"오픈: {open}");
    
    // 레인별 통계
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"레인 {group.Key}: {group.Count()}개");
    }
}
```

---

## 노트 디버깅

```csharp
public static void LogNoteDetails(object note)
{
    var type = note.GetType();
    
    MelonLogger.Msg($"=== {type.Name} ===");
    
    // 주요 필드
    var timing = GetField(note, "timing");
    var lane = GetField(note, "targetLane");
    var nType = GetField(note, "nType");
    var nColor = GetField(note, "nColor");
    
    MelonLogger.Msg($"Timing: {timing}");
    MelonLogger.Msg($"Lane: {lane}");
    MelonLogger.Msg($"Type: {nType}");
    MelonLogger.Msg($"Color: {nColor}");
    
    // 홀드 노트 추가 정보
    if (type.Name.Contains("HoldNote"))
    {
        var duration = GetField(note, "duration");
        var tickTime = GetField(note, "tickTime") as float[];
        
        MelonLogger.Msg($"Duration: {duration}");
        MelonLogger.Msg($"TickTime Length: {tickTime?.Length}");
        
        if (tickTime != null && tickTime.Length > 0)
        {
            MelonLogger.Msg($"First Tick: {tickTime[0]}");
            MelonLogger.Msg($"Last Tick: {tickTime[tickTime.Length - 1]}");
        }
    }
}
```

---

## 노트 스킨(커스텀 스프라이트)

위의 내용이 BMS 데이터를 게임 노트 객체로 변환/주입하는 흐름이라면, 이 절은 이미 생성된 노트의
**시각적 스킨**을 교체하는 별도 기능입니다(원래 `InventoryPopup` 모드에서 이식됨, `H:\source\repos\InventoryPopup`).

### 후킹 지점

`RhythmGame.NoteGenerator.Generate(LaneIndex, Note)`의 Postfix에서 반환된 `RG_NoteObject`를 받아
처리합니다. `Assembly-CSharp`를 프로젝트에서 직접 참조하지 않으므로 `object`로 받고 리플렉션으로
`RectTransform` 필드에 접근합니다.

```csharp
// RhythmGame.RG_NoteObject의 실제 필드 (디컴파일 기준)
[SerializeField] private RectTransform shortNote;    // 메인 노트 본체
[SerializeField] private RectTransform holdTexture;   // 홀드 몸통
[SerializeField] private RectTransform tailNote;      // 홀드 끝부분
```

### 처리 순서 (`Hooks/GameplayHooks.cs`의 `NoteSpriteHook`)

`config.txt`의 `CustomNotes=0`이면 아래 과정을 전부 건너뛴다(렌더러 복구의 `SetNativeSize`도 하지 않아
원본과 완전히 같다). 설정은 플레이 씬 진입 때 다시 읽으므로 다음 곡부터 반영된다.

1. `Generate` 반환값(`RG_NoteObject`)에서 `gameObject` 이름(예: `_Blue(Clone)`, `Default_Blue(Clone)`)을 읽어
   노트 타입(`Blue`/`Red`/`Gate`)을 추출한다 (`CustomNoteSpriteLoader.ExtractNoteType`).
   이름 끝에 `(Clone)`이 붙으므로 밑줄 위치로 자르지 않고 `_blue`/`_red`/`_gate` 포함 여부(대소문자 무시)로 판별한다.
2. `shortNote`/`tailNote`/`holdTexture` 필드를 리플렉션으로 가져와 `Image.sprite`를 교체한다.
   - `shortNote`: 폴백 없음(Gate만 Blue로 폴백)
   - `tailNote`/`holdTexture`: `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 공용 이름 순으로 탐색, 없으면 적용하지 않음
3. `NoteRendererRecovery.RecoverNoteRenderer`로 `Image.SetNativeSize()` + `SetAllDirty()`를 호출해
   스프라이트 교체 직후 UI가 갱신되지 않는 문제를 해소한다.

### 스프라이트 소스

`CustomNoteSpriteLoader`가 `{게임 설치 폴더}\CustomNotes\*.png`를 읽어 `Sprite.Create`로 변환하고
파일명 기준(대소문자 무시)으로 캐싱한다. 폴더 규칙은 `01-user-guide/INSTALL_AND_LAYOUT.md`
5절 참고. `Thumbnail.png`는 노트 매칭에서 빼고 인벤토리 목록 칸 그림으로만 쓴다.

샘플 이미지는 [`note-skins/`](note-skins/)에 있다. `blue.png`/`red.png`는 기본 머리 이미지이고,
`눈송이`·`왓카`·`컬러풀`은 완성 스킨 예시(레드/블루 한 쌍)이다.

### 인벤토리 노트 스킨 항목 (`Features/CustomNoteSkinFeature.cs`, 2026-10-12 추가)

게임의 노트 스킨은 `InventoryItem` CSV에서 읽은 `Util.items["NoteSkin"]` 목록이고, 고르면 `userData.noteSkin`에 ID가
들어간다. 플레이에서 그 ID로 노트 프리팹 폴더(`Util.GetNoteSkinDir` → `Rhythm Game Part/PlayScene/NoteSkin/{ID}/`)와
타격 이펙트(`Lane.PlayShortEffect(noteSkinName)` → 애니메이터 상태 이름)를 찾는다. 그래서 진짜 스킨이 아닌 ID가
`userData.noteSkin`에 남으면 프리팹이 null이 되고 이펙트도 안 나온다. 모드를 지운 뒤에도 마찬가지다.

- **항목 추가**: `Setter_NoteSkin.OnInitialize` Prefix에서 노트 PNG가 있으면 목록 끝에 ID `sxtg2Custom` 항목을 붙인다.
  이름/설명은 `CSVParser.GetLocalizedString` Prefix가 `NoteSkin_sxtg2Custom_*` 키에만 답한다(KR/JP/EN).
  썸네일은 `InventoryItemInfo.GetThumbnailSprite` Prefix(`Thumbnail.png`, 없으면 원본의 물음표 아이콘).
- **장착 상태는 config가 기억**: 커서가 커스텀에 오면 원본이 `userData.noteSkin = "sxtg2Custom"`을 넣는데,
  `ChangeCursorDelta` Finalizer가 바로 바탕 스킨 `Default`로 바꾸고 `CustomNotes=1`을 `config.txt`에 쓴다. 다른 스킨으로
  옮기면 `CustomNotes=0`. 그래서 세이브에는 항상 진짜 스킨 ID만 남는다. 안전장치로 `UserAccountModule.SaveUserData`
  Prefix와 `Util.GetNoteSkinDir` Prefix도 커스텀 ID를 `Default`로 바꾼다.
- **다시 열 때**: 원본 `OnInitialize`는 `userData.noteSkin`(= Default) 위치로 커서를 맞춘다. 이때 `ChangeCursorDelta(0)`가
  불려도 `CustomNotes`는 건드리지 않고(초기화 중 플래그), Postfix에서 커스텀이 장착돼 있으면 원본과 같은 순서
  (`SelectIndex` → `ChangeCursorDelta(0)`)로 커서를 커스텀 항목으로 옮긴다.
- **미리보기**: `InventoryPopup.RefreshNoteGenerate(string)` Prefix가 커스텀 ID를 `Default`로 바꿔 프리팹을 읽게 하고,
  그 인벤토리의 `currentGear` 아래에서 `RG_NoteObject.SetTiming`이 불린 노트에만 `NoteSpriteHook.ApplyCustomSkin`을
  적용한다(플레이 노트와 같은 함수). 인벤토리를 열 때(인자 없는 호출)는 커스텀이 장착돼 있으면 커스텀으로 보여 준다.
- **곡 선택 확인창**: `ConfirmWindow.RefreshItemInfo` Postfix가 커스텀 장착 시 노트 칸과 이름을 커스텀으로 바꿔 보여 준다.
- 바탕 스킨이 `Default`라 PNG가 없는 노트(흰 노트 등)와 타격 이펙트는 Default 것이다. 예전처럼 `config.txt`에서
  `CustomNotes=1`만 켜고 다른 스킨을 장착한 상태(인벤토리를 거치지 않은 경우)는 그 스킨 위에 덧씌운다.

---

## 노트 흔들림 연출 (NoteSway, 2026-07-27 추가)

노트가 눈송이처럼 좌우로 흔들리며 내려오는 순수 시각 효과입니다. `SaveCustomKey/config.txt`의
`NoteSway` 항목으로 켭니다(기본 꺼짐). 구현은 `Hooks/GameplayHooks.cs`의 `NoteSwayHook`.

### 왜 루트를 흔드는가

원본 `RG_NoteObject.CalculatePosition(curTime)`은 **x를 항상 0으로 고정**한 채 자식들의 y만 세팅합니다.

```csharp
shortNote.anchoredPosition = new Vector3(0f, num, 0f);
if (Duration != 0f)
{
    holdMask.sizeDelta        = (x, num2 - num);           // 길이 = 꼬리y - 헤드y
    holdMask.anchoredPosition = (0, num + (num2-num)/2);   // 중심
    holdTexture.anchoredPosition = (0, -holdMask.y + 450); // 마스크 이동을 상쇄
    tailNote.anchoredPosition = (0, num2);
}
```

홀드 몸통은 **단일 RectTransform 직사각형**이라 S자로 휘게 만들 수 없습니다. 그래서 자식이 아니라
`RG_NoteObject`의 **루트 RectTransform**을 통째로 미는 방식을 씁니다.

- 헤드·몸통·꼬리가 한 덩어리(뻣뻣한 막대)로 움직입니다. 최신 게임 버전의 연출도 이 형태입니다.
- `holdMask`만 x로 옮기면 그 안의 `holdTexture`가 상대적으로 밀려서 무늬만 반대로 미끄러져 보입니다
  (원본이 y축에 대해 정확히 그 보정을 하고 있음). 루트를 옮기면 마스크와 텍스처가 함께 움직여
  이 문제가 생기지 않습니다.
- 루트의 x는 게임이 건드리지 않습니다. `ForceSetPosition`이 유일하게 루트를 만지는 메서드인데
  현재 빌드에서 **호출하는 곳이 없습니다**. 그래서 최초 관측 시의 x를 기준점(`BaseX`)으로 캡처해도
  안전합니다.

### 흔들림 식

```text
offset = amplitude * sin(curTime * speed * 2π + phase)
```

- `curTime`은 곡 진행 시간(`Time.time`이 아님)이라 일시정지하면 흔들림도 같이 멈춥니다.
- `phase`는 `Mathf.Repeat(Timing * 12.9898f, 2π)` — 노트마다 위상을 흩뿌려 제각각 흔들리게 합니다.
  `Timing` 기반이라 결정론적이고, 리트라이해도 같은 궤적이 나옵니다.
- `NoteSwayDamping`이 켜져 있으면 판정선 도달 `NoteSwayDampingTime`초 전부터 진폭이 0으로 수렴합니다.
  화면 위쪽에서는 나풀거리다가 칠 때는 제자리에 있으므로 정확도에 영향을 주지 않습니다.

### 판정과의 관계

판정은 `RG_PS_Judgement.TryJudgeShortNote`가 `Note.timing`과 시간만 비교하고 화면 위치는 보지
않습니다. 따라서 이 연출은 진폭을 아무리 키워도 **판정에 전혀 영향이 없습니다**.

### 주의

`Lane` 프리팹에 `RectMask2D`가 붙어 있으면 진폭이 클 때 레인 밖으로 나간 노트가 잘립니다.
프리팹 설정이라 코드로는 확인할 수 없으므로, 기본값(12px)에서 시작해 실제 화면을 보며 조정하세요.

상태(`BaseX`/`Phase`)는 노트 인스턴스 ID로 캐싱하며 씬 전환 시 `NoteSwayHook.Reset()`으로 비웁니다.

---

## 노트 속도 카오스 (NoteSpeedChaos, 2026-07-27 추가)

노트마다 낙하 속도 배율을 다르게 주는 **챌린지용** 기능입니다. `SaveCustomKey/config.txt`의
`NoteSpeedChaos`로 켭니다(기본 꺼짐). 구현은 `Hooks/GameplayHooks.cs`의 `NoteSpeedChaosHook`.

### 왜 "챌린지용"인가

원본 위치 식은 모든 노트가 같은 `noteSpeed`를 씁니다.

```csharp
y = Max((Timing - curTime) * noteSpeed * 2.5f, 0f)
```

여기서 배율을 노트별로 다르게 주면 **노트끼리 서로 추월합니다**. 예를 들어 10초 노트에 배율
1.8, 12초 노트에 배율 0.6을 주면 나중에 쳐야 할 노트가 화면상 더 아래에 그려집니다. 읽기
난이도를 올리는 것이 목적인 기능이라 의도된 동작이지만, **정상적인 SV(스크롤 속도 변화)와는
다른 것**이라는 점을 알아둬야 합니다.

제대로 된 SV는 노트별 배율이 아니라 곡 전체에 하나뿐인 누적 거리 함수 `F(t)`를 만들고
`y = (F(Timing) - F(curTime)) * 2.5f`로 계산합니다. `F`가 단조증가라 순서가 절대 뒤집히지
않고, 기울기 0이면 STOP, 음수면 역스크롤이 됩니다. 커스텀 곡에서 BPM 변화를 쓰지 않으므로
현재는 구현하지 않았습니다.

### 홀드 처리

원본이 `holdMask.sizeDelta.y`에 `꼬리y - 헤드y`를 넣어두므로, 헤드와 길이에 같은 배율을 걸고
꼬리를 `헤드 + 길이`로 다시 잡습니다. 빠른 홀드는 길쭉하게, 느린 홀드는 뭉툭하게 보입니다.
마스크를 옮겼으니 `holdTexture` 상쇄(`-holdMask.y + holdTextureYOffset`)도 원본과 같은 식으로
다시 걸어줘야 무늬가 반대로 밀리지 않습니다.

### 노트 선행 생성 시간 조정

`NoteGenerator.CheckNoteGenerate`는 **속도와 무관하게** 고정 시간 기준으로 노트를 만듭니다.

```csharp
private readonly float notePreGenerateTime = 3f;
if (_curTime + notePreGenerateTime >= note.timing) { Generate(...); }
```

배율이 1보다 작은(느린) 노트는 생성 시점에 이미 화면 안쪽에 있어야 해서, 그대로 두면 허공에서
튀어나옵니다. 그래서 `NoteGenerator.Start` Postfix에서 `notePreGenerateTime`을 `3 / 최저배율`로
늘립니다. `private readonly`지만 인스턴스 필드라 리플렉션 `SetValue`가 동작합니다.

### 배율 결정

- `NoteSpeedChaosPerLane=0`: `Timing`을 시드로 노트마다 다른 배율(완전 카오스)
- `NoteSpeedChaosPerLane=1`: 부모 `NoteGroup`(레인)의 인스턴스 ID를 시드로 레인마다 다른 배율.
  같은 레인 안에서는 순서가 유지되므로 읽을 수는 있습니다.

시드 기반이라 결정론적이고, 리트라이해도 같은 패턴이 나옵니다. `Min > Max`로 적어두면 설정
로드 시 두 값을 맞바꿉니다.

### 판정과의 관계

`NoteSway`와 마찬가지로 판정은 `Note.timing`과 시간만 비교하므로 **정확도 자체에는 영향이
없습니다**. 어렵게 느껴지는 것은 순전히 읽기 난이도 때문입니다.

## 서든 / 히든 (LaneCover, 2026-10-11 추가)

`config.txt`의 `Sudden`(위쪽 가림 %)·`Hidden`(판정선 쪽 가림 %)으로 켜는 챌린지 기능이다. 둘 다 0이면 아무것도
하지 않는다. 구현은 `Hooks/GameplayHooks.cs`의 `LaneCoverHook`(`NoteGenerator.Generate` Postfix).

### 왜 알파가 아니라 클리핑인가

노트를 투명도로 통째로 숨기면 홀드 몸통이 가림 경계에 걸쳤을 때 "경계 밖 절반만" 숨길 수 없다. 그래서 생성된
노트 루트마다 `RectMask2D`를 달고 `padding`으로 보이는 띠(가로는 무제한, 세로는 [히든 경계, 서든 경계])만 남긴다.
홀드 몸통의 기존 마스크(`holdMask`)와는 Unity가 교집합으로 처리한다. `softness`(= `LaneCoverSoftness`)로 경계를
흐리게 한다. Unity 2020.3이라 `RectMask2D.padding`/`softness`를 쓸 수 있다.

### 경계 계산

- `CalculatePosition`은 자식 y를 `(Timing - curTime) * noteSpeed * 2.5`로 두므로 노트 루트 로컬 y = 0이 판정선이다.
  정확히는 `shortNote`의 앵커 기준점(`rect.yMin + rect.height * Lerp(anchorMin.y, anchorMax.y, pivot.y)`).
- 비율(%)은 **실제 화면 픽셀**로 잰다: 판정선 ~ 노트가 오는 쪽 화면 끝이 100%. 기어가 `ScreenSpaceCamera` 캔버스
  안에서 카메라 앞 깊숙이(`Gear Layer` z = 1256, `Lane Group` 스케일 2.5) 원근으로 그려져서, 캔버스 좌표로 재면
  100%가 화면 끝이 아니라 화면 y 약 206px에서 끝났다(서든 30%가 실제로는 화면 레인의 약 57%를 가림). 지금은 카메라로
  투영한 화면 y가 목표값이 되는 레인 위 거리를 이분 탐색으로 찾는다(레인마다 프레임당 한 번, `TryGetLaneDistances`).
- `RectMask2D`는 패딩을 루트 캔버스 좌표계에서 적용하므로(`Clipping.FindCullAndClipWorldRect`) 경계도 그
  좌표계로 바꿔 계산한다. 레인이 세로가 아니면(가로 성분이 더 크면) 적용하지 않고 경고를 한 번 남긴다.
- **패딩은 매 프레임 다시 계산한다**(`RG_NoteObject.CalculatePosition` Postfix, 값이 실제로 바뀔 때만 대입).
  처음엔 생성 때 한 번만 계산했는데, 첫 노트는 곡 시작 3초 전 레인이 열리는 애니메이션 도중에 생겨서 판정선이
  최종 위치보다 한참 아래(캔버스 y 약 -435, 실제 약 -180)로 측정됐고, 그 띠가 노트에 고정돼 노트가 통째로 안
  보였다(2026-10-11 실게임). 계산에 실패한 프레임은 "가리지 않음"으로 둔다(안 보이는 것보다 낫다).
- 판정선은 앵커 기준점이 아니라 **"지금 shortNote 그림의 중심 - 아직 남은 낙하 거리(anchoredPosition.y)"**로 잰다.
  이 게임의 노트 프리팹은 앵커 기준점(캔버스 y 약 -435, 레인 바닥)과 실제로 맞는 자리(약 -180)가 다르다.
- **노트 루트 사각형을 세로로 늘린다**(`TryExpandRootRect`). `RectMask2D.PerformClipping`은 클립 띠가 마스크 오브젝트
  자신의 사각형과 겹치지 않으면 자식을 **전부 컬링**한다(UnityEngine.UI 디컴파일로 확인). 노트 루트의 사각형은 레인
  바닥의 작은 점이라 띠와 안 겹쳐서 노트가 통째로 사라졌다("블라인드"의 진짜 원인). 높이를 20000으로 늘리되 피벗을
  `앵커 - (옛 높이/새 높이)×(앵커 - 옛 피벗)`으로 옮겨 자식의 앵커 기준점을 그대로 둔다. 루트·자식 앵커가 세로로
  늘어나 있거나 루트가 직접 그림을 그리면 늘리지 않고 가림도 적용하지 않는다. 그래도 띠와 사각형이 안 겹치는 프레임은
  가리지 않는다.
- 노트를 컨테이너로 옮기는 방식은 쓰지 않는다: 게이트가 열릴 때 게임이 GATE 레인 `NoteGroup`의 직계 자식마다
  `GetComponent<Animator>().Play("Note Appearance")`를 부르기 때문(`RG_PS_Judgement`).
- `LaneCoverDebug=1`이면 계산한 판정선(빨강)·옛 앵커 판정선(노랑)·가림 경계(하늘색)·페이드가 끝나는 곳(연두)을 화면에 선으로 그린다.

### 페이드 인 / 페이드 아웃 (`FadeIn*` / `FadeOut*`, 2026-10-12 추가)

설정은 켜기 + 시작 위치 + 길이(`FadeIn`/`FadeInStart`/`FadeInLength`, `FadeOut`/`FadeOutStart`/`FadeOutLength`)이고,
서든/히든과 합쳐서 레인 위의 위치 네 개로 바꾸는 규칙은 `Helpers/LaneCoverBand.cs`에 따로 있다(유니티 의존이 없어
`sxtg2.LogicTests`에서 검사함). 위치는 판정선 = 0%, 화면 끝 = 100%.

```text
100 ── FarEdge     이 위는 안 보임 (서든 경계 / 페이드 인 시작 중 더 아래)
       FarOpaque   여기까지 내려오며 투명 → 불투명 (FadeInStart - FadeInLength)
       (완전히 보이는 구간)
       NearOpaque  여기부터 불투명 → 투명 (FadeOutStart)
0 ──── NearEdge    이 아래는 안 보임 (히든 경계 / 페이드 아웃 끝 중 더 위)
```

- 같은 쪽에 서든과 페이드 인이 같이 켜지면 더 많이 가리는 쪽이 경계가 되고, 완전히 보이기 시작하는 곳은 페이드
  설정을 따른다(페이드 인이 서든에 가려진 곳에서 시작하면 서든 경계에서 투명하게 나온다). 히든과 페이드 아웃도 같다.
- 페이드는 같은 `RectMask2D`의 `softness`로 만든다. Unity 2020.3 `UI/Default` 셰이더는 클립 경계에서 안쪽으로 거리 d인
  곳의 알파에 `saturate(2d / (softness + 4·픽셀))`을 곱하므로, 경계에서 **softness/2** 안쪽까지 알파가 0 → 1로 오른다.
  그래서 페이드 구간 길이(마스크 캔버스 단위)의 2배를 softness로 준다.
- 페이드 끝 위치도 경계와 같은 방법(화면 픽셀 비율 → 이분 탐색)으로 레인 위 거리를 구한다(`LaneDistances.NearOpaque`/`FarOpaque`).
- `softness`는 위아래 경계에 **같은 값**으로 걸려 경계마다 따로 줄 수 없다. 마스크가 노트마다 있으므로 노트 머리
  (`shortNote` 중심)가 가까운 쪽 경계의 폭을 그 노트에 쓴다. 머리는 한 번에 한 경계 근처에만 있으므로 머리가 드러나고
  사라지는 모습은 정확하다. 두 경계에 동시에 걸칠 만큼 긴 홀드 몸통은 먼 쪽 경계의 흐림 폭이 다를 수 있다(머리가 레인
  중간을 지날 때 그쪽 흐림이 바뀜).
- 페이드가 없는 경계는 예전처럼 `LaneCoverSoftness`. `Apply`는 패딩과 softness를 각각 바뀔 때만 넣는다.
- 원근 때문에 같은 %라도 위쪽(먼 쪽)이 캔버스 단위로 훨씬 길다. softness는 2만으로 상한을 둔다.
- 설정 검사(`SaveCustomKeyConfig.Validate`): 보이는 구간(`FarEdge - NearEdge`)이 10%보다 좁으면 페이드 인/아웃을 끈다.
  `FarOpaque < NearOpaque`(페이드 인이 끝나기 전에 페이드 아웃 시작)는 경고만 한다.

### 판정과의 관계 / 확인 방법

판정은 시간만 보므로 정확도에는 영향이 없다. 첫 노트에 적용될 때 `[LaneCover] 서든 …% / 히든 …% / 페이드 인 … / 페이드 아웃 … 적용:
보이는 구간 …` 로그(판정선, 경계·페이드 끝의 화면 y, 노트 셰이더 포함)가 한 번 찍히고, 판정선이 크게 움직이면 `[LaneCover] 판정선이 움직임` 로그가 씬마다
최대 4줄 찍힌다. 노트 셰이더가 UI 클립을 지원하지 않는 커스텀 셰이더라면 로그는 찍혀도
화면에서 잘리지 않을 수 있다.
