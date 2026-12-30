[한국어](rationale-and-dead-ends.md) · [English](../docs-en/rationale-and-dead-ends.md) · [日本語](../docs-ja/rationale-and-dead-ends.md) · [简体中文](../docs-zh-CN/rationale-and-dead-ends.md)

# sxtg2 설계 의도(Rationale) 및 실패 기록(Dead Ends)

> 갱신일 2026-12-17. 코드 주석에 남긴 의도·주의·실패·크래시 기록을 현재 위치(`파일:줄`)와 함께 모은다.
> 줄 번호는 이 갱신 시점 기준이다. 코드를 크게 고친 뒤에는 `grep`으로 다시 찾을 것.
> (이전 판의 `.cursor\skills\...` 인용과 분할 전 `GameplayHooks.cs`·`ModHelpers.cs` 줄 번호는 더 이상 존재하지 않아 정리했다.)

## 1. 설계 의도와 우회 사유 (Rationale)

### 패치 등록·설정 재로드
- `sxtg2-mod\Main\Main.cs:15` — `[assembly: HarmonyDontPatchAll]` + `SafePatcher`: 클래스마다 따로 패치해 한 클래스 실패가 나머지를 막지 않게 한다. 이 줄을 지우면 모든 훅이 두 번 걸린다.
- `sxtg2-mod\Main\SafePatcher.cs:49` — Harmony는 실제 원인을 `InnerException` 안쪽에 감싸 던지므로 풀어서 로그에 남긴다.
- `sxtg2-mod\Main\Main.cs:65` — 시작 시 `Application.unityVersion`이 `2020.3.9f1`이 아니면 경고만 남긴다(버전 가드, 막지는 않음). IL2CPP 정식판은 후속 저장소 대상.
- `sxtg2-mod\Main\Main.cs:127` — 설정은 플레이 씬 진입마다 다시 읽는다. 리트라이는 같은 이름의 Play 씬을 다시 로드하므로 rising edge 비교로는 놓친다.
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:267` — 만점 상수 `1000000f`는 필드가 아니라 IL 리터럴이라 Transpiler로만 바꿀 수 있다. 재로드 반영을 위해 기본값이어도 항상 패치한다(`:282`).

### 커스텀 노트 스킨 (`CustomNoteSkinFeature.cs`)
- `:20` — "커스텀"이라는 진짜 스킨은 없으므로 `userData.noteSkin`에는 커스텀 ID를 절대 남기지 않고 바탕 스킨(`Default`) ID를 넣는다. 커스텀 선택 여부는 `config.txt`의 `CustomNotes`가 기억한다.
- `:133` — 원본에서 예외가 나도 커스텀 ID가 남지 않도록 Finalizer에서 처리한다.
- `:264` — 마지막 안전장치: `SaveUserData` 직전에 커스텀 ID를 바탕 스킨으로 되돌린다.

### 차트·오디오
- `sxtg2-mod\Processors\CustomChartInjector.cs:107` — 짝이 맞지 않는 롱노트(`Length <= 0f`)는 일반 노트로 바꾼다. 미완성 `HoldNote`는 `RG_PS_Judgement.CheckHoldTick`에서 `NullReferenceException`을 반복한다.
- `sxtg2-mod\Loaders\BmsParser.cs` (`FindBaseBpm`) — 최소 BPM `1`로 클램프. 0에 가까운 BPM은 `FinishHoldNote`에서 틱 수가 폭증해 OOM을 낸다.
- `BmsControlFlow.cs`(분기 `#RANDOM`/`#IF`·`#SWITCH` 풀기)는 리듬게임 모드 여덟 곳이 namespace만 다른 같은 파일이다. 한 곳만 고치지 말고, 고치면 GRC2의 `AuditRound26Tests`·`AuditRound35Tests`로 먼저 확인할 것.
- `sxtg2-mod\Hooks\AudioHooks.cs:389` — BGM 요청 생성 실패 시 즉시 `_isLoading`을 푼다. 남으면 `CheckBGMStart`가 영원히 BGM 시작을 막는다.
- `sxtg2-mod\Hooks\AudioHooks.cs:296` — `VideoPlayer.url`에는 `Uri.AbsoluteUri` 대신 `Path.GetFullPath(bgaFilePath)` 원본 경로를 넘긴다. Unity `2020.3.9f1`의 `WindowsMediaFoundation`은 `%20`·UTF-8 퍼센트 인코딩을 디코딩하지 않고 문자 그대로 열어 `received empty file`과 검은 화면을 낸다(2026-12-19 실게임 확인). `Prepare()` 전 `activeSelf`를 켜고 `BGABGMSyncHook`에서 `isPrepared`를 확인한다. (`UnityWebRequest`용 BGM/프리뷰는 `AbsoluteUri`를 유지.) 같은 증상은 다른 Unity 버전에서 다르다: `2022.3.62f2`(PUMP IT UP RISE·DEFLATE)는 퍼센트 인코딩 URI도 디코딩해 재생된다(2026-12-18 PIU 로그 `VideoPlayer 준비 완료`). 원본 경로는 2020.3·2022.3·Unity 6 모두에서 재생이 확인된 형태다.
- `sxtg2-mod\Hooks\AudioHooks.cs:145` — `BGABGMSyncHook`은 루프가 아닌 영상이 BGM보다 짧아 이미 끝났으면(`BgaSyncMath.IsPastEnd`) 손대지 않는다. 끝난 영상은 `isPlaying=false`라 예전 코드는 곡 끝까지 매 프레임 `time = BGM`·`Play()`를 다시 불렀다. 루프 영상은 BGM 시간을 길이로 나눈 나머지와 비교한다(v1.6.6, 뮤즈대시2 이식본 `BgaSyncRules`에서 되가져옴).

### 게임 Mono에는 한국어·일본어 코드 페이지가 없다 (v1.10.5)
- `Encoding.GetEncoding(949)`·`(932)`는 게임 안에서 `NotSupportedException`이다. 게임 폴더에 `I18N.CJK.dll`이 없다. .NET 8로 도는 `sxtg2.LogicTests`에서는 되기 때문에 시험만으로는 드러나지 않는다.
- 그래서 `LegacyTextDecoder`가 kernel32 `MultiByteToWideChar`를 부른다. 게임을 켜지 않고 확인하려면 GRC2 레포의 `tools/GameMonoHost`로 게임 폴더의 Mono에 시험 DLL을 올린다.
- CP949와 Shift-JIS는 서로의 바이트를 오류 없이 읽으므로 "먼저 되는 쪽"을 고르면 안 된다. 그 언어에 거의 안 나오는 글자의 비율이 낮은 쪽을 고른다.

### BMS 해석: 줄 순서가 뜻을 바꾸면 안 된다 (v1.10.4)
- 게이트(`04`/`05`)는 채널을 가리지 않고 레인 9 하나로 모인다. 시각으로만 정렬하면 같은 시각의 시작과 끝은 파일 줄 순서대로 남아, 앞 게이트가 닫히는 순간 다른 채널에서 다음 게이트를 열면 길이가 0이 됐다(`Loaders/BmsParser.cs`의 `MoveSameTimeEndFirst`).
- "끝을 항상 시작보다 앞에" 정렬하면 안 된다. 앞에 열린 게이트가 없을 때는 끝이 짝 없는 표시가 되고, 시작과 끝이 같은 시각인 게이트의 결과도 바뀐다. **열린 게이트가 있을 때만** 끝을 앞으로 옮긴다.
- 확인 방법: 같은 채보를 줄 섞기·줄바꿈 종류·주석·빈 줄·값 폭으로 바꿔 쓰고 결과가 같은지 본다.

## 2. 시도했다가 실패한 것들 (Dead Ends)

같은 방법을 다시 시도하기 전에 반드시 해당 위치를 읽을 것.

### 레인 가림(서든/히든/페이드)
- `sxtg2-mod\Hooks\LaneCoverHook.cs:31~33` — 판정선을 프리팹 앵커 기준점으로 계산하면 실제보다 아래(캔버스 y -435, 실제 약 -180)로 잡혀 노트가 통째로 안 보였다(2026-10-11 실게임). "노트 그림 위치 − 남은 낙하 거리"로 재고, 경계는 매 프레임 다시 계산하며 실패하면 가리지 않는다.
- `sxtg2-mod\Hooks\LaneCoverHook.cs:392~393` — 노트 루트 사각형이 작은 점이라 그대로 `RectMask2D`를 달면 Unity가 자식을 전부 컬링한다("블라인드"). 루트 사각형을 늘리고 피벗을 함께 옮긴다.
- 알파로 노트를 통째로 숨기는 방식은 홀드 몸통이 경계에 걸쳤을 때 반만 가릴 수 없어 버렸다(`LaneCoverHook.cs:27~28`).

### 설정 파일
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:139` — 씬 전환 콜백에서 불리므로 예외가 새어나가면 다른 구독자까지 끊긴다.
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:220~229` — 읽기 실패 시점에 먼저 기본값으로 리셋하면 설정이 통째로 날아간다(에디터 저장 중 잠금). 읽기 성공 뒤에만 리셋한다.
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:267` — 곡마다 하는 재로드 중 파일 전체를 다시 쓰면 반쯤 저장된 파일을 덮어쓸 수 있어 시작 시에만 정리한다.

### BMS 파싱
- `sxtg2-mod\Loaders\BmsParser.Notes.cs` (`ParseNoteData`) — 데이터 줄을 `#mmmcc:` 꼴로 제한하지 않으면 `#TITLE Vol.11: 0101` 같은 헤더 끝 두 글자가 채널로 읽혀 유령 노트가 생긴다(v1.6.0 수정).
- 3글자 STOP/BPM 키를 2글자로 잘라 정지·변속이 사라지던 문제 — `BmsTimeline.DefinitionTokenWidth`가 정의와 맞는 토큰 수로 폭을 고른다(v1.6.0 수정).

### 패치 대상 수집
- `sxtg2-mod\Features\JudgmentBarFeature.cs`의 `JudgmentBar_TryJudgeShortNote_Patch` — `FastSlowMeter.OnGetJudge`만 훅하면 위젯이 꺼지거나 미장착일 때 판정바 ms와 틱이 전혀 움직이지 않는다(2026-12-19 실게임 확인). `RG_PS_Judgement.TryJudgeShortNote(float, Note)` Postfix로 직접 받는다.
- `sxtg2-mod\Features\JudgmentBarFeature.cs`의 `JudgmentBar_TryJudgeShortNote_Patch` — 원본 `TryJudgeShortNote`는 첫 줄에서 인자 자체를 바꾼다(`judgeTime -= adjustSync / 1000f`). Harmony Postfix의 `judgeTime`은 그 **바뀐 값**이라(HarmonyX 2.10 실험: Prefix 1.0 → Postfix 0.97), Postfix에서 보정값을 또 빼면 `adjustSync`가 0이 아닐 때 판정바가 그만큼 밀린다(v1.6.5까지). Prefix가 원래 값을 `__state`로 넘긴다(v1.6.6).
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:159` — `AllPerfectJudgeHook.targetTypes`에서 `FastSlowMeter`를 제외해야 `AllPerfect=1`에서도 게임 기본 Fast/Slow(ms) 위젯이 `judge > BLUESTAR` 조건을 통과한다.
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:175` — 상속받은 `PlayWidget.OnGetJudge`가 하위 타입마다 다시 잡히므로 같은 메서드는 한 번만 돌려준다.

### 자켓 캐시
- `sxtg2-mod\Helpers\ModHelpers.cs` `ThumbnailLoader` — 자켓을 읽는 도중 "캐시가 찼으니 비운다"를 넣지 말 것. 곡 목록은 자켓을 한 장씩 차례로 요청하므로 65번째에서 화면에 보이는 자켓이 모두 파괴된다(v1.10.1에서 발생, v1.10.2에서 `TrimCache`로 옮김).

### 빌드·설치·경로 제약
- 구형 csproj라 `dotnet build`가 아닌 VS MSBuild + `/p:Platform=x64`가 필요하다. Git Bash에서 MSBuild를 부르면 `/p:` 인자가 경로로 바뀌어 `MSB1008`이 나므로 PowerShell에서 부른다.
- `{게임 설치 폴더}\hwa\`가 없으면 BMS/미디어 탐색이 실패한다(`Main.OnInitializeMelon`이 시작 시 만든다).
