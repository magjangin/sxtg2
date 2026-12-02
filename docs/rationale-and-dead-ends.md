# sxtg2 설계 의도(Rationale) 및 실패 기록(Dead Ends)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의·실패·크래시·금지 문장을 원문 위치(`파일:줄`)와 함께 보존한다.

## 1. 설계 의도와 우회 사유 (Rationale)

### 빌드·아키텍처 문서
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:16` — 반드시 다음 정보를 프로젝트에서 확인한 뒤 배치 변수에 반영한다.
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:61` — Minimal Template (핵심만)
- `sxtg2 커스텀 리드미\00-overview\ARCHITECTURE.md:44` — `BmsParser`: BMS 파일을 `ParsedNote`로 변환
- `sxtg2 커스텀 리드미\00-overview\ARCHITECTURE.md:51` — `CustomChartInjector`: `ParsedNote`를 `ShortNote`/`HoldNote` 계열 게임 노트로 변환하고 `laneData`에 추가
- `sxtg2 커스텀 리드미\00-overview\ARCHITECTURE.md:87` — `NoteDataExtractor`, `NoteGroupProcessor`, `NoteMatcher`
- `sxtg2 커스텀 리드미\00-overview\DOCUMENTATION.md:75` — `SXGTReaderHook` 기반 진단 후킹은 제거되었습니다. 현재 핵심 주입 경로는 `SXGTDataHook`와 `ManagerPlayHook`입니다.
- `sxtg2 커스텀 리드미\00-overview\DOCUMENTATION.md:91` — 별도의 `MaxScore` 보정 훅은 제거되었습니다. 원본 판정식은 `bms.totalNotes`와
- `sxtg2 커스텀 리드미\00-overview\DOCUMENTATION.md:92` — `bms.totalNoteWithTicks`를 사용합니다.

### 커스텀 노트 스킨 (`CustomNoteSkinFeature.cs`)
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:16` — CustomNotes 폴더의 PNG를 게임 인벤토리의 노트 스킨 목록에 "커스텀 노트" 항목으로 끼워 넣는다.
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:19` — 게임은 노트 프리팹(Util.GetNoteSkinDir)과 타격 이펙트(Lane.PlayShortEffect의 애니메이터 상태 이름)를
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:20` — 스킨 ID로 찾는다. "커스텀"이라는 진짜 스킨은 없으므로 userData.noteSkin에는 이 항목의 ID를 절대 남기지 않고
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:21` — 바탕 스킨(Default)의 ID를 넣어 둔다. 커스텀을 골랐는지는 config.txt의 CustomNotes가 기억한다.
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:44` — Setter_NoteSkin이 열리면서 원래 스킨 위치로 커서를 맞추는 중이면 CustomNotes를 건드리지 않는다.
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:46` — Setter_NoteSkin.ChangeCursorDelta 안에서 미리보기를 새로 만드는 중인지.
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:80` — 원본은 userData.noteSkin 위치로 커서를 맞춘다. 커스텀이 장착돼 있으면 userData에는 바탕 스킨이 들어 있으므로
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:122` — 원본은 고른 항목의 ID를 userData.noteSkin에 그대로 넣는다. 커스텀 ID가 남으면 플레이에서 노트 프리팹을 못 찾으므로
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:123` — 바탕 스킨 ID로 바꾸고, 커스텀을 골랐는지는 CustomNotes(config.txt)에 기록한다.
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:152` — 인벤토리를 열 때(인자 없는 RefreshNoteGenerate → userData.noteSkin)는 커스텀이 장착돼 있으면 커스텀으로 보여 준다.

## 2. 시도했다가 실패한 것들 (Dead Ends)

같은 방법을 다시 시도하기 전에 반드시 해당 위치를 읽을 것.

### 빌드·설치·경로 제약
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:11` — Builds the mod project with MSBuild (Debug 기본, 필요 시 Release 옵션 제공)
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:32` — `SOURCE_DLL` = `%SOURCE_ROOT%\%PROJECT_DIR%\bin\Debug\%DLL_NAME%` (또는 Release)
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:38` — 없으면 오류 메시지 출력 후 `exit /b 1`
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:43` — `Restore` 후 `Build`, Configuration=Debug(또는 Release), Platform="Any CPU" 또는 x64 등 csproj와 일치
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:44` — `if errorlevel 1`로 실패 시 pause 후 종료
- `.cursor\skills\build-deploy-mod-bat\SKILL.md:53` — 실패 시 `pause`로 창 유지 후 `exit /b 1`
- `sxtg2 커스텀 리드미\01-user-guide\INSTALL_AND_LAYOUT.md:7` — 빌드 결과: `sxtg2-mod\bin\Debug\sxtg2.dll`
- `sxtg2 커스텀 리드미\01-user-guide\TROUBLESHOOTING.md:10` — `{게임 설치 폴더}\hwa\`가 없으면 BMS/미디어 탐색이 실패합니다.

### 런타임 안전장치·실게임 버그 회피
- `sxtg2-mod\Features\CustomNoteSkinFeature.cs:124` — 원본에서 예외가 나도 커스텀 ID가 남지 않도록 Finalizer에서 처리한다.
- `sxtg2-mod\Features\JudgmentBarFeature.cs:288` — 판정 범위가 자잘하게 바뀔 때마다 캐시가 무한정 쌓이는 걸 막는 안전장치
- `sxtg2-mod\Helpers\ModHelpers.cs:652` — 씬 전환 콜백에서 불리므로 여기서 예외가 새어나가면 다른 구독자까지 끊긴다.
- `sxtg2-mod\Helpers\ModHelpers.cs:742` — 읽기 실패 시점에 먼저 리셋해버리면 설정이 날아간다.
- `sxtg2-mod\Hooks\GameplayHooks.cs:218` — 플레이 중 프레임 예외 방지
- `sxtg2-mod\Hooks\GameplayHooks.cs:252` — 노트가 통째로 안 보였다(2026-10-11 실게임). 경계는 매 프레임 다시 계산하고, 계산에 실패하면 가리지 않는다.
- `sxtg2-mod\Hooks\GameplayHooks.cs:294` — 디버그 오버레이용: 마지막으로 계산한 판정선/경계의 월드 좌표와 그 캔버스.
- `sxtg2-mod\Hooks\GameplayHooks.cs:653` — LaneCoverDebug=1이면 계산한 판정선(빨강)·옛 앵커 기준 판정선(노랑)·가림 경계(하늘색)·서서히 구간 끝(연두)을
- `sxtg2-mod\Hooks\GameplayHooks.cs:722` — 첫 노트의 shortNote부터 루트 캔버스까지 배치 정보를 한 번 남긴다(좌표 문제 진단용).
- `sxtg2-mod\Hooks\GameplayHooks.cs:850` — 플레이 중 프레임 예외 방지
