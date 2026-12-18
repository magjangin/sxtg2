[한국어](CURRENT_STATUS.md) · [English](../sxtg2%20커스텀%20리드미-en/CURRENT_STATUS.md) · [日本語](../sxtg2%20커스텀%20리드미-ja/CURRENT_STATUS.md) · [简体中文](../sxtg2%20커스텀%20리드미-zh-CN/CURRENT_STATUS.md)

# 현재 상태

기준일: 2026-12-17 (v1.6.2)

> **저장소 구분 안내:** 이 저장소(`magjangin/sxtg2`)는 **레거시 Mono 빌드(Unity `2020.3.9f1`)** 전용입니다.  
> 2026-11-06 게임의 IL2CPP 전환 이후 대응하는 현행 저장소는 **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**입니다.

## 2026-12-17: v1.6.2 풀코스 5회 감사·안정화

- 1회차: BGM 로드 코루틴 `_isLoading` 고착 방지, 프리뷰 실패 시 메뉴 BGM 복구, 앨범 폴더별 예외 격리, 판정바·올퍼펙트 패치 대상 중복 제거, 시작 시 Unity 버전 가드.
- 2회차: `.gitattributes`(배치 파일 CRLF 체크아웃), `build.bat`/`build-release.bat` 스크립트 위치 기반 경로, 판정 등급 이름 기반 해석(`BLUESTAR` 등), 마라톤 자동 진행 예외 가드, BMS 캐시 키에 파일 크기 추가.
- 3회차: BMS 파일 I/O 예외 격리 및 캐시 상한(64개), `AtomicFile` 실패 시 `.tmp` 정리, 스프라이트 재초기화 파괴·자켓 mipmap 비활성화, `CustomChartInjector` null 가드, 로직 테스트 3건 추가(총 26개).
- 4회차: 커스텀 BGM `AudioClip` 네이티브 누수 방지, `UpdatePlaySceneState` 예외 격리 및 씬 이탈 시 미디어 플래그 정리, `GameplayHooks`·`LaneCoverHook`·`NoteVisualHooks` null/0-나눗셈/OnGUI 가드.
- 5회차: 곡 선택 프리뷰 `AudioClip` 네이티브 누수 방지 및 스트리밍, BMS 탐색 결정론 정렬, 마라톤/커스텀 스킨/판정바 방어 가드, `v1.6.2` 버전·문서 동기화.
- 모두 Release x64 빌드 경고 0·로직 테스트 26개 통과까지만 확인했습니다. **게임 실행 확인은 하지 않았습니다.**

## 2026-12-17: v1.6.1 설정·오디오·마라톤 안전성

- 설정 값 `NaN`/`Infinity` 차단, 쉼표 RGBA 색 파싱 `TryParse`화, 미리듣기 null 가드, 마라톤 결과 참조 정리, BMS/트랙 정보 UTF-8 명시. 로직 테스트 23개 통과.

## 2026-12-17: v1.6.0 STOP·3자리 BPM 지원과 파서 결함 2건 수정

- 3글자 STOP/BPM 키의 데이터 분할 오류와 헤더 줄이 노트로 읽히던 문제를 수정했습니다(`BmsParser`).
- 로직 테스트 23개 통과, Release x64 빌드 확인. 게임 실행 확인은 하지 않았습니다.

## 현재 결론

레거시 Mono용 v1.6.2(풀코스 5회 감사·안정화·리소스 누수 방지·로직 테스트 26개)까지 릴리스했습니다. 아래 v1.5.0 기록은 당시 결론입니다: 레거시 Mono용 v1.5.0 감사·안정화·릴리스 정리를 완료했습니다. PR #8(패치 격리·커스텀 곡 기록 보호·BMS 변속 지원·병목 정리) 병합 후 코드/성능 수정, 레거시 진단 훅 제거, 회귀 테스트 21종 통과 및 Release x64 빌드를 확인했습니다.

## 검증된 상태 (v1.5.0)

- `dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release` 21개 통과 (실패 0)
- `MSBuild` `Release|x64` 빌드 성공 (`sxtg2-mod\bin\Release\sxtg2.dll`, 오류 0)
- 불필요 추적 산출물(`list_managed_games.txt`, `clean.bat`, `release/`, `tools/merge_partial_classes.py`) 정리 완료

## 2026-11-30 추가: v1.5.0 패치 격리, BMS 변속/변박, 안정화 및 릴리스 정리

- **PR #8 반영 및 보완**:
  - `SafePatcher`로 패치 클래스별 격리 적용(`[assembly: HarmonyDontPatchAll]`).
  - `CustomPlayState` + `ManagerResult.trackData` 검사로 커스텀 곡 랭킹/기록 저장 이중 차단.
  - `BmsParser.BmsTimeline`: `#mmm02` 변박, `#mmm03`/`#mmm08` BPM 변속 지원, 2-패스 빌드로 `#mmm08` 뒤 `#BPMxx` 정의 지원, `data.Trim()`, 동일 박자 안정 타이브레이크, 최소 BPM `>= 1f` 클램핑, 누적 시간표 + 이진 탐색 `O(log B)`. 미사용 `ParseBmsFile(string)` 제거.
- **게임플레이/오버레이/리소스 수정**:
  - `CustomChartInjector`: 미완성 롱노트(`Length <= 0f`)를 `ShortNote`로 다운그레이드(미완성 `Open` 노트는 건너뜀)해 `CheckHoldTick` `NullReferenceException` 방지.
  - `Main`: `IsPlayScene`에서 `PlayLoading` 제외, `ManagerPlay.Instance.isOnPause` 중 판정바/키뷰어 숨김, 씬 전환 시 `JudgmentBar.Reset()` 호출.
  - `JudgmentBarFeature`: `TargetMethods`에 `BindingFlags.DeclaredOnly` 추가(중복 등록 제거), 텍스처 캐시 정리 시 `Destroy`, `RefreshJudgeRange()`를 곡 시작(`FetchBMSToModules`) 및 씬 로드로 이동.
  - `GameplayHooks`: `NoteSwayHook` 감쇠 종료 시 `BaseX` 복원, `LaneCoverHook`의 `ClipResult`/`LaneDistances`를 `readonly struct`로 전환 + `LaneCover` 캐시, `AutoPlayHook`의 `judgeInputEnabled`/`initialized` 일치 및 필드 캐시, `SafeReflect` 지연 바인딩으로 `.cctor` `TypeInitializationException` 방지.
  - `CustomMarathonFeature`: `lastSelectedSongIndex`에 `CUSTOM_<hash>` 기록 제거, `UpcomingAfter` LINQ 할당 제거, 씬 전환 람다 예외/null 가드.
  - `AudioHooks` / `MusicSelectFeature` / `CustomNoteLoaders`: `new Uri(Path.GetFullPath(...)).AbsoluteUri` 사용, `LoadImage` 실패 시 `Texture2D` `Destroy`, 2026-08-03 시이(Shii) 진단 훅 4종(`OpenConfirmWindowPostfix`, `InstantiateOperatorCharacterPostfix`, `OperatorCharacterHook`, `ManagerResultHook`) 제거.
  - `ModHelpers`: `_logLevelEntry`를 `MelonPreferences_Entry<int>`로 변경, `JudgmentBarShape` 범위(`0..2`) 분리 검증, `SetCustomNotesFromInventory` 원자적 저장(`AtomicFile`), `RewriteConfigValues` 존재 가드, 미사용 `ModLog` 데드 코드 제거.
  - 빌드: `sxtg2.csproj` `$(GamePath)` 지원, `build.bat` / `build-release.bat` `/p:Platform=x64` 수정.

## 2026-10-12 추가: 인벤토리 커스텀 노트 스킨, 페이드 인/아웃, 설정 파일 구역화 (v1.4.0)

- **인벤토리 "커스텀 노트" 항목** (`Features/CustomNoteSkinFeature.cs`): `CustomNotes`에 노트 PNG가 있으면 게임 인벤토리
  노트 스킨 목록 끝에 항목이 생기고, 고르면 `CustomNotes=1`, 다른 스킨으로 옮기면 `CustomNotes=0`을 `config.txt`에 씀.
  게임은 노트 프리팹·타격 이펙트를 스킨 ID로 찾으므로 `userData.noteSkin`에는 커스텀 ID를 남기지 않고 바탕 스킨 `Default`를
  넣음(모드를 지워도 세이브가 깨지지 않음). 이름(KR/JP/EN)·썸네일(`Thumbnail.png`)·미리보기 노트·곡 선택 확인창 표시까지
  처리. 자세한 내용: `02-systems/NOTE_SYSTEM.md` "인벤토리 노트 스킨 항목".
- **페이드 인 / 페이드 아웃** (사용자 요청으로 서든/히든과 분리된 독립 항목): `FadeIn`(켜기)·`FadeInStart`(나타나기 시작하는
  위치 %, 기본 100)·`FadeInLength`(투명 → 불투명 길이 %, 기본 20), `FadeOut`·`FadeOutStart`(사라지기 시작하는 위치, 기본 20)·
  `FadeOutLength`(기본 20). 위치는 판정선 0% ~ 화면 끝 100%. 서든/히든과 합치는 규칙은 `Helpers/LaneCoverBand.cs`(같은 쪽이면
  더 많이 가리는 경계가 이김). 같은 `RectMask2D`의 `softness`를 페이드 길이의 2배로 줌(셰이더가 softness/2 안쪽에서 알파 1).
  softness는 위아래 공통이라 노트 머리가 가까운 쪽 경계의 폭을 씀 — 두 경계에 동시에 걸치는 긴 홀드 몸통은 먼 쪽 흐림이
  다를 수 있음. `FadeIn`/`FadeOut`은 `Sudden`/`Hidden`처럼 게임을 켤 때마다 0, 위치·길이는 유지. 보이는 구간이 10% 미만이면
  페이드를 끔. (같은 날 먼저 만든 `SuddenFade`/`HiddenFade` 길이만 있는 방식은 배포 전에 이것으로 대체.)
- **설정 파일 구역화** (사용자 요청 "설정 파일 세분화"): `config.txt`를 `# ===== [플레이] =====` 같은 10개 구역(플레이,
  판정바, 키뷰어, 노트 흔들림, 노트 속도 카오스, 커스텀 노트 스킨, 서든/히든, 페이드 인/아웃, 커스텀 곡 마라톤, 진단)으로
  나눔. 이전 형식 파일은 게임을 켤 때 값을 그대로 옮겨 구역 형식으로 다시 쓰고 원본은 `config.txt.bak`으로 남김. 빠진
  항목이 있어도 같은 방법으로 채움(게임을 켤 때만 — 곡마다 하는 재로드 중에는 에디터가 저장 중인 파일을 덮어쓸 수 있어서
  안 함). 모르는 설정 이름은 경고.
- 리팩토링: 설정마다 따로 관리하던 네 곳(읽기 if-else 체인, 기본 파일 템플릿, 빠진 항목 덧붙이기, 재로드 비교 스냅샷)을
  `SaveCustomKeyConfig.Sections` 표 하나(키·별칭·주석·읽기·쓰기)로 합침. 새 설정은 표에 한 줄만 넣으면 됨. `config.txt`
  한 줄 값 고쳐 쓰기는 `RewriteConfigValues`(시작 시 서든/히든·페이드 끄기와 인벤토리 `CustomNotes` 저장이 같이 씀).
  `NoteSpriteHook.ApplyCustomSkin`을 분리해 플레이·미리보기 노트가 같이 씀.
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 12개 통과(`LaneCoverBand` 5개 추가). 패치 대상 시그니처(필드·인자
  이름)를 설치된 게임 `Assembly-CSharp.dll`에서 ilspycmd로 확인. 빌드된 DLL의 `BuildConfigText`를 사용자 현재 값으로
  돌려 생성될 파일 내용을 확인(값 유지, `JudgmentBarCapsule` → `JudgmentBarShape`).
- **실게임 확인(08:53 실행 로그)**: `config.txt`가 구역 형식으로 바뀌고 `config.txt.bak` 생성, 값 그대로(`.bak`과 비교해 차이는
  `JudgmentBarCapsule` → `JudgmentBarShape`/`JudgmentBarRangeShape`와 새 페이드 항목뿐), 경고·오류 0건. 인벤토리에 "커스텀 노트"
  항목 추가, 커서 이동마다 `CustomNotes=0/1` 저장 로그 확인. **미확인**: 미리보기 노트 모양, 확인창 표시, 페이드 인/아웃 화면.
- 사용자 요청으로 사용자 `config.txt`의 `CustomMarathon`을 0으로 돌림(서든/히든/페이드/마라톤 전부 꺼짐; 코드 기본값도 전부 꺼짐).
- 참고(기존 동작): 시작 로그에 "설정 로드 완료"가 두 번 찍힘. `JudgeScoreMaxHook`이 패치 적용 중 `EnsureInitialized()`로 먼저
  읽고, `Main.OnInitializeMelon`이 `Initialize()`로 한 번 더 읽기 때문. 결과는 같아 그대로 둠.

## 2026-10-11 수정: 커스텀 곡 마라톤 순서를 무작위로 (v1.3.1)

- 사용자 의도: 마라톤은 "정해진 순서가 아니라 무작위이면서 겹치지 않게" 도는 모드. v1.3.0은 곡 목록 순서(고른 곡부터
  순환)였음 → 고른 곡을 1번으로 두고 나머지를 마라톤 시작 때마다 Fisher–Yates로 섞음(`System.Random`). 중복 없음은
  기존과 같이 ID 기준 dedupe + 한 번씩 진행으로 보장. 시작 로그는 `순서(무작위): …`.
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 7개 통과. 실게임에서 순서가 섞이는지 **미확인**.

## 2026-10-11 추가: 서든/히든, 커스텀 곡 마라톤 (v1.3.0)

- **서든/히든** (`Sudden`/`Hidden`, %, 기본 0): 노트 루트마다 `RectMask2D`를 달아 레인 위쪽(서든)이나 판정선 쪽(히든)을
  잘라낸다. 알파 대신 클리핑을 써서 홀드 몸통도 경계에서 반만 가려진다. 경계는 `LaneCoverSoftness`(기본 24px)로 흐림.
  레인 길이는 판정선→화면 끝 기준. 자세한 내용: `02-systems/NOTE_SYSTEM.md` "서든 / 히든" 절.
- **커스텀 곡 마라톤** (`CustomMarathon`, 기본 0): 커스텀 곡을 시작하면 결과창 Enter가 곡 목록 대신 다음 커스텀 곡을
  바로 시작(`ManagerResult.BackToMusicSelect` Prefix → `PlayLoading` 씬을 원본 `MoveToPlayLoadingScene`과 같은
  순서로 직접 연다). 모든 커스텀 곡을 정확히 한 번씩 돌면 목록으로. 결과창 Esc(원본 미사용 키)로 중단, 일시정지에서
  목록으로 나가도 중단. `CustomMarathonAutoNext`초로 자동 진행 가능. 원본 흐름이 보내는 서버 재생 횟수 요청
  (`IncreaseTrackPlayCount`)은 마라톤에서 보내지 않음. 새 파일: `Features/CustomMarathonFeature.cs`.
- 사용자 게임 폴더 `config.txt`에 두 기능 항목을 추가해 둠(`CustomMarathon=1`, `Sudden=0`, `Hidden=0`).
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 7개 통과, 게임 `Mods/`에 배포 완료(Debug 빌드).
  실게임 확인 **미완료** — 확인할 것: (1) `Sudden=30`일 때 레인 위 30%에서 노트가 나타나는지, 홀드 몸통이 경계에서
  잘리는지, 첫 노트 때 `[LaneCover]` 로그 (2) 커스텀 곡 결과창 Enter → 다음 커스텀 곡 로딩, 마지막 곡 "완주" 후 목록 복귀,
  Esc 중단.
- **1차 실게임 피드백 반영**: "다음 곡 이름대로 안 가고 무작위 같다"는 제보 → 로그상 순서는 정상
  (`il vento d'oro` → `Lovely`, 다음 `MARENOIA`, 각 곡의 music.ogg/video.mp4 로드 확인). 순서가 화면에 안 보여 생긴
  혼동으로 판단해 (1) 결과창에 다음 곡 뒤로 2곡까지 표시, (2) 로딩 화면 위에 "마라톤 n/N · 곡명" 배너, (3) 시작 시 전체
  순서를 로그에 남김. "서든/히든 안 됨"은 config가 `Sudden=0`/`Hidden=0`(꺼짐)이었던 것 — 테스트용으로 30/20 설정.
- **2차 피드백**: 30/20으로 켜자 노트가 통째로 안 보임("블라인드"). 로그상 셰이더(UI/Default)는 클립 지원, 띠 계산 시점의
  판정선이 실제보다 한참 아래(레인 열림 애니메이션 중 생성) → 패딩을 생성 시 1회가 아니라 매 프레임 재계산, 판정선은
  shortNote 부모 공간 기준, 계산 실패 시 가리지 않음, 판정선 이동 로그 추가. 실게임 재확인 **미완료**.
- **3차 피드백**: 그대로 블라인드. 로그상 판정선이 움직이지 않음(애니메이션 가설 기각). UnityEngine.UI를 디컴파일해
  진짜 원인 확인: `RectMask2D.PerformClipping`이 클립 띠와 마스크 자신의 사각형이 안 겹치면 자식 전부 컬링 →
  노트 루트 사각형(레인 바닥의 점)과 띠가 안 겹쳐 전부 사라짐. 수정: 루트 사각형을 세로로 늘리고 피벗 보정(자식 위치 불변),
  판정선은 그림 중심 - 남은 낙하 거리, 마스크가 실제 쓰는 캔버스(리플렉션)·`mask.canvasRect` 사용, `LaneCoverDebug`
  오버레이 + 계층 진단 로그. → **실게임 확인 완료**(사용자: "이제야 잘된다", 디버그 선이 실제 판정선과 일치).
- **4차 보정**: 진단 로그상 기어가 원근 카메라 캔버스에서 z = 1256 깊이에 있어, 캔버스 좌표로 잰 "100%"가 화면 끝이 아니라
  화면 y 약 206px이었다(서든 30% = 화면 레인의 약 57%). 비율을 카메라로 투영한 실제 화면 픽셀 기준으로 바꿈.
  계층 진단 로그는 `LaneCoverDebug=1`일 때만. → 실게임 로그로 확인: 판정선 y 484, 서든 경계 y 145, 히든 경계 y 387
  (예측과 일치), 실패 경고 0건.
- **서든/히든 시작 시 초기화**(사용자 요청): 모드 로드 때 `Sudden`/`Hidden`을 0으로 되돌리고 `config.txt`의 두 줄도
  0으로 고쳐 씀(설정이 곡 진입마다 다시 읽히므로 파일까지 고쳐야 유지됨). 게임을 켠 뒤 올리면 그 세션 동안 적용.
  사용자 config는 `LaneCoverDebug=0`, `Sudden=0`, `Hidden=0`으로 정리.
- **마라톤 실게임 확인 현황**: 1 → 2 → 3 연속 전환 확인(23:26 세션: 미소의 세상 너에게만 → 하얀 그리움 → blue, 목록 끝에서
  처음으로 넘어가는 순환 포함, 곡마다 차트·BGM·BGA 정상 로드). Esc 중단, 완주 화면, 자동 진행, 일시정지 중단은 **미확인**.
- **열린 이슈**: 사용자 제보 "채보가 살짝 이상함"(구체 증상 미확인). 15개 차트 모두 변박(02)·변속(03/08)·STOP(09)을 쓰지
  않으므로 파서의 변속 미지원은 원인이 아님.

## 2026-10-11 추가: 커스텀 노트 스킨 켜기/끄기 (`CustomNotes`) (v1.2.0)

- **추가한 것**: `config.txt`의 `CustomNotes`(별칭 `EnableCustomNotes`, 기본값 1)로 노트 스킨 적용 여부를 고름.
  0이면 `NoteSpriteHook.GeneratePostfix`가 바로 빠져나가서 스프라이트 교체와 렌더러 복구(`SetNativeSize`)를
  둘 다 하지 않음(원본과 동일). 다른 설정처럼 플레이 씬 진입 때 다시 읽으므로 게임을 켠 채로 다음 곡부터 반영됨.
- 기존 `config.txt`에 항목이 없으면 `AppendSectionsMissingFrom`이 파일 끝에 자동으로 덧붙임. 사용자 게임 폴더의
  `config.txt`에는 직접 `CustomNotes=1` 항목을 추가해 둠.
- 같이 고친 문서: `INSTALL_AND_LAYOUT.md` 6절의 "설정은 게임 시작 시 1회 로드" 설명이 v1.1.0(플레이 씬
  진입 시 재로드) 이후 틀린 내용이라 수정.
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 7개 통과, 게임 `Mods/`에 배포 완료.
  실게임 확인 **미완료** — `CustomNotes=0`으로 바꾼 뒤 곡에 들어가면 기본 노트로 돌아와야 정상.

## 2026-10-11 수정: 노트 스킨(CustomNotes)이 아무 노트에도 적용되지 않던 문제 (v1.2.0)

- **증상**: 2026-07-18에 InventoryPopup에서 이식한 노트 스킨 기능이 게임에서 보이지 않음. 시작 로그에는
  `CustomNotes`의 PNG가 정상 로드됐다고 찍히지만(`blue`, `red`), 실제 노트는 전부 기본 스프라이트 그대로였음.
- **원인**: 이식 직후(14fe077)에는 InventoryPopup과 같은 규칙이었는데, v0.1.3 커밋(12348f5)에서 파일을
  `Loaders/CustomNoteLoaders.cs`로 합치면서 매칭 규칙이 바뀌어 회귀함.
  - `ExtractNoteType`이 "노트 이름에 `_blue`가 들어 있는가"가 아니라 "첫 번째 밑줄 뒤부터 두 번째 밑줄까지"를
    잘라내는 방식으로 바뀜. 실제 노트 이름은 `_Blue(Clone)` 형태라 `Blue(Clone)`이 추출되고, 어떤 PNG
    이름과도 맞지 않아 `shortNote`가 항상 null이었음.
  - 끝노트/홀드 몸통도 문서 규칙(`BlueTail`/`TailBlue`/`Tail`/`TailNote`, `BlueHold`/…)이 아니라
    `blue_tail`/`tailNote`를 찾았고, 없으면 메인 노트 스프라이트로 폴백(원래는 폴백 없음)하게 바뀌어 있었음.
  - Gate → Blue 폴백도 빠져 있었음.
- **수정**: `CustomNoteSpriteLoader`의 매칭 규칙을 InventoryPopup 원본과 문서(`INSTALL_AND_LAYOUT.md` 5절)
  규칙으로 되돌림. 노트 타입은 `_blue`/`_red`/`_gate` 포함 여부(대소문자 무시)로 판별하고, 끝노트/홀드는
  `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 공용 이름 순서로 찾되 없으면 원본을 유지함.
  `NoteSpriteHook`은 이미 뽑아 둔 노트 타입을 넘기도록 정리함. 문서의 구현 파일 경로도 합쳐진 파일 기준으로 갱신.
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 7개 통과, 게임 `Mods/`에 배포 완료.
  실게임 확인 **완료**(사용자 확인) — 현재 `CustomNotes`에는 `blue.png`/`red.png`만 있으므로 LL/RR(파랑)·게이트(파랑
  폴백)·LT/RT(빨강) 노트가 바뀌고, L/R(흰색) 노트와 홀드 끝/몸통은 기본 그대로여야 정상.

## 2026-08-03 추가: MusicSelect 확인창 Enter 흐름 및 시이(Shii) 캐릭터 조사

- **조사한 것**: 뮤직 셀렉트 화면에서 Enter(`SixtarInput.A`, 키보드 `KeyCode.Return`)를 눌렀을 때 실제로
  호출되는 메서드 체인을, 진단용 Harmony 훅으로 실게임에서 추적함.
- **확인된 호출 체인**:
  ```text
  InputListenerForPC.Update()
   -> ManagerMusicSelect.<GetKeyMap>b__77_6() (키맵 델리게이트)
   -> ManagerMusicSelect.OpenConfirmWindow(bool willFetchKey = true)
   -> ConfirmWindow.ActiveCharacterLayer(willFetchKey)
   -> characterLayer.SetActive(willFetchKey)
  ```
  `OpenConfirmWindow`의 `willFetchKey` 파라미터 하나가 `FetchKeyMap()` 호출 여부, `Startable`,
  `ActiveCharacterLayer` 세 곳에 동시에 영향을 준다(튜토리얼 흐름에서 `false`로 호출되면 시이가 꺼진 채
  확인창만 뜸 — `ManagerMusicSelect.cs:209`).
- **시이(Shii) 캐릭터 확인**: `confirmWindow.characterLayer`("Operator Layer" 오브젝트) 하위에
  `SHII_MODEL_211103`이라는 Live2D Cubism 모델이 항상 자식으로 존재함(에디터에서 미리 배치된 오브젝트이지,
  런타임에 `Instantiate`되는 게 아님). `ActiveCharacterLayer`는 이 오브젝트를 `SetActive`로 껐다 켤
  뿐이고, 켜진 뒤의 눈 깜빡임/물리 흔들림 등은 Live2D SDK의 `CubismUpdateController`가 `LateUpdate()`에서
  `ICubismUpdatable` 컴포넌트(`CubismEyeBlinkController`, `CubismPhysicsController`,
  `CubismExpressionController` 등)를 모아 자체적으로 구동함 — 게임 로직과는 무관.
- **에셋 실제 위치**: AssetBundle이 아니라 Unity `Resources` 시스템에 있음.
  `Assets/Resources/L2DCharacter/SHII_MODEL_211103/` 폴더에 `.moc3`/`.model3n`/텍스처와
  `IDLE`/`CLEAR_1`/`CLEAR_1_JP_0~2`/`CLEAR_2_FC`/`CLEAR_2_PB`/`CLEAR_IDLE`/`FAILED`/`FAILED_IDLE`
  모션 파일이 들어있음. 빌드 파일 기준으로 `resources.assets`에 컴파일되어 있고, `level8`(MusicSelect
  씬)과 `level12`(Result 씬) 양쪽에 인스턴스가 있음 — 확인창뿐 아니라 결과 화면에서도 같은 모델로
  클리어/실패 리액션을 보여주는 구조로 보임.
  (참고: `ManagerMusicSelect.instantiateOperatorCharacter(opCharID, opCharLayer)`는
  `Resources.Load<GameObject>("Rhythm Game Part/Operators/" + opCharID)` 경로를 쓰는데, 이는 시이의
  실제 경로(`L2DCharacter/...`)와 다른 별개 로더로 보이며, 이번 조사에서 호출 로그가 한 번도 안 찍힘 —
  시이는 이 경로를 타지 않음.)
- **진단용으로 추가했던 훅 (v1.5.0에서 제거 완료)**: `Features/MusicSelectFeature.cs`의
  `ManagerMusicSelectHook.OpenConfirmWindowPostfix`(+`LogCharacterLayer`/`LogHierarchy`),
  `InstantiateOperatorCharacterPostfix`, `OperatorCharacterHook`(`SetUp`/`ShowDialogue`),
  `ManagerResultHook`은 v1.5.0에서 제거되었습니다.
- **검증**: `dotnet build` 성공(경고 0개), 게임 `Mods/`에 배포 완료, 실게임 로그로 위 내용 전부 확인.

## 계획 중: 커스텀 시이(Shii) Live2D 모델 교체

- 확인창/결과 화면에 나오는 시이(`SHII_MODEL_211103`, `Assets/Resources/L2DCharacter/SHII_MODEL_211103/`)를
  다른 Live2D 모델로 교체하는 걸 계획 중.
- 이 모델은 코드에서 `Resources.Load`로 동적 로드되는 게 아니라 `ConfirmWindow.characterLayer`
  필드에 씬 단계에서 미리 배치되어 있으므로, 교체하려면 (a) 같은 폴더 구조/파일명으로 리소스 파일
  자체를 치환하거나 (b) `ConfirmWindow.characterLayer`가 가리키는 오브젝트를 후킹으로 다른 프리팹으로
  바꿔치기하는 방식 중 하나가 필요함. `.moc3`/텍스처/모션 파일 세트를 그대로 유지한 채 내용만 바꾸는
  (a) 쪽이 코드 수정 없이 되는 가장 간단한 경로로 보임.
- 아직 실제 착수 전 — 조사만 완료된 상태.

## 2026-08-03 추가: 판정바 삼각(Triangle) 모양 옵션 추가 및 등급별 범위 박스 커스텀 확장

- **추가한 것**:
  - `JudgmentBarShape` (0 = 사각 바, 1 = 알약 캡슐, 2 = 삼각/다이아몬드 바, 기본값 0) — 기존 `JudgmentBarCapsule=1`과 100% 하위 호환 유지.
  - 삼각(Triangle) 모양은 중앙(0ms 기준선)에서 너비가 가장 넓고 양끝(±MaxMs) 오차 한계선으로 갈수록 뾰족해지는 다이아몬드/이등변삼각형 마스크 텍스처(`GetTriangleTexture`)를 생성하여 픽셀 안티에일리어싱 렌더링.
  - `JudgmentBarRangeShape` (-1 = 배경 트랙 모양 추종, 0 = 사각, 1 = 알약, 2 = 삼각, 기본값 -1) — 배경 트랙뿐만 아니라 내부 판정 범위 박스(BLUESTAR/WHITESTAR/YELLOWSTAR)에도 지정한 모양이 적용되도록 통일/분리 커스텀 구현.
  - `JudgmentBarSide` (`Left`/`Right`/`Center`, 기본값 `Center`) — 판정바를 화면 왼쪽/오른쪽 가장자리(여백 60px)에 붙이거나, 기존 기본 위치(세로=왼쪽 고정, 가로=정중앙)를 그대로 씀.
  - **키뷰어 색상 커스터마이징 (`KeyViewerPressedColor`, `KeyViewerNormalColor`, `KeyViewerGatePressedColor`)**: 키뷰어 입력 배경/미입력 배경/중앙 GATE 키 전용 눌림 색상을 설정 가능하게 추가. `#RRGGBB`, `#RRGGBBAA`, `R,G,B,A` 수치뿐 아니라 **한글 색상명**(`시안`, `마젠타`, `노랑`, `빨강`, `파랑`, `초록`, `흰색`, `검정`, `주황`, `보라`, `분홍`, `하늘색`, `민트` 등) 파싱을 완벽 지원(`ParseColorSetting`).
  - **결과 씬 오퍼레이터 레이어 로깅 (`ManagerResultHook`)**: 결과 화면(`RhythmGame.Result.ManagerResult`) 진입 시 오퍼레이터 관련 필드, 씬 내 `Operator Layer` / `characterLayer`, Live2D 모델(`SHII_MODEL_211103`) 및 `OperatorCharacter` 계층 구조(`LogHierarchy`)를 상세 진단 로깅.
- **검증**: `dotnet build` 성공 (경고 0개), `sxtg2.LogicTests` 6개 통과, `Mods/sxtg2.dll` 배포 완료.
    화면 밖으로 잘리지 않음(`labelOnLeftOfBar` 분기).
- 캡슐 모양은 `JudgmentBarFeature.cs`의 `GetCapsuleTexture(w, h)`가 크기별 알파 마스크
  텍스처를 생성해 캐시하는 방식으로 구현(스타디움 형태, 반지름 = `min(가로,세로)/2`,
  픽셀 중심점과 선분 사이 거리로 1px 안티에일리어싱). 중앙선과 히트 틱은 항상 얇은 직선 그대로 둠.
- **버그 수정**: 기존 설치본의 `config.txt`에는 `JudgmentBarCapsule`/`JudgmentBarSide` 키가
  없는데도 모드가 파일에 자동으로 추가해주지 않는 문제가 있었음(`AppendSectionsMissingFrom`에
  이 두 키가 등록돼 있지 않았음 — `MaxScore`/`NoteSway`/`NoteSpeedChaos`만 자동 추가 대상이었음).
  두 키를 `AppendSectionsMissingFrom` 목록에 추가해서, 다음 게임 실행부터는 기존 `config.txt`
  파일 끝에 두 항목이 자동으로 덧붙여지도록 고침.
- **검증**: `dotnet build` 성공(경고 0개), `sxtg2.LogicTests` 6개 통과, `Mods/sxtg2.dll`에
  배포 완료. 실게임 확인 **미완료** — 캡슐 모양/좌우 배치가 의도한 대로 보이는지, 기존
  `config.txt`에 두 항목이 실제로 자동 추가되는지 플레이해보고 확인 필요.
- 자세한 내용: `02-systems/PLAY_OVERLAY.md`, `01-user-guide/INSTALL_AND_LAYOUT.md`

## 계획 중: 등급별 누적 판정 카운터 (BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR)

- 판정바(`JudgmentBar`)처럼 플레이 중 실시간으로 4개 등급 누적 개수를 보여주는 위젯을 추가할 예정.
- 데이터는 원본 게임의 `RG_PS_Judgement.JudgeCount`(`JudgeCounter`, `int[4]`)에 이미 다 쌓이고
  있고, 원본에는 REDSTAR(미스)만 실시간으로 보여주는 `RedStarCounter` 위젯이 있음 — 이걸
  4개 등급 전부로 확장하는 개념.
- 자세한 내용(코드 위치, 구현 방향): `02-systems/PLAY_OVERLAY.md`의 "향후 계획: 등급별 누적
  판정 카운터" 절 참고.

## 2026-07-27 추가: 노트 속도 카오스 (NoteSpeedChaos)

- **추가한 것**: 노트마다 낙하 속도 배율을 다르게 주는 챌린지 기능(`NoteSpeedChaosHook`).
  `NoteSpeedChaosPerLane`으로 "노트마다"(완전 카오스)와 "레인마다"(같은 레인 안에서는 순서 유지)를
  고를 수 있다. 기본은 꺼짐.
- 노트끼리 서로 추월하는 것은 **의도된 동작**이다. 정상적인 SV(누적 거리 함수 기반)와는 다르며,
  커스텀 곡에서 BPM 변화를 쓰지 않으므로 SV는 구현하지 않았다.
- 홀드는 헤드와 길이에 같은 배율을 걸고 꼬리를 `헤드 + 길이`로 다시 잡아 몸통이 배율만큼
  늘어난다. 마스크를 옮겼으므로 `holdTexture` 상쇄도 다시 건다.
- `NoteGenerator`가 속도와 무관하게 고정 3초 전에 노트를 만들기 때문에, 배율이 1보다 작은 노트는
  그대로 두면 화면 안쪽에서 튀어나온다. `NoteGenerator.Start` Postfix에서 `notePreGenerateTime`을
  `3 / 최저배율`로 늘려 해결했다(`private readonly`지만 인스턴스 필드라 리플렉션으로 써진다).
- **검증**: `dotnet build` 성공(경고 0개), 로직 테스트 6개 통과, 게임 `Mods/`에 배포 완료.
  실게임 확인 **미완료** — 기본 배율 범위(0.6~1.8)가 적절한지 플레이해보고 조정 필요.
- 자세한 내용: `02-systems/NOTE_SYSTEM.md`("노트 속도 카오스" 절),
  `01-user-guide/INSTALL_AND_LAYOUT.md`(6절)

## 2026-07-27 추가: 노트 흔들림 연출 (NoteSway)

- **추가한 것**: 노트가 눈송이처럼 좌우로 흔들리며 내려오는 시각 효과.
  `Hooks/GameplayHooks.cs`의 `NoteSwayHook`이 `RG_NoteObject.CalculatePosition` Postfix에서
  **루트 RectTransform**의 x를 밀어준다. config의 `NoteSway`로 켜며 기본은 꺼짐.
- 자식(`shortNote`/`holdMask`/`tailNote`)이 아니라 루트를 미는 이유: 홀드 몸통이 단일
  RectTransform이라 S자로 휠 수 없고, `holdMask`만 옮기면 `holdTexture`가 상대적으로 밀려
  무늬만 반대로 미끄러져 보인다. 루트를 밀면 헤드·몸통·꼬리가 한 덩어리로 움직인다
  (최신 게임 버전의 연출도 뻣뻣한 막대가 통째로 움직이는 형태라고 사용자가 확인해줌).
- 흔들림은 곡 진행 시간 기준 사인파이고, 위상은 `Timing`을 시드로 흩뿌려 노트마다 다르다
  (결정론적 — 리트라이해도 궤적 동일). 감쇠를 켜면 판정선 근처에서 진폭이 0으로 수렴한다.
- 판정은 `Note.timing`과 시간만 비교하므로 이 연출은 정확도에 영향이 없다.
- **검증**: `dotnet build` 성공(경고 0개), 로직 테스트 6개 통과, 게임 `Mods/`에 배포 완료.
  실게임 확인 **미완료** — `Lane` 프리팹에 `RectMask2D`가 있으면 진폭이 클 때 노트가 잘릴 수
  있는데 이는 코드로 확인이 불가능하므로 실제 화면을 보며 진폭을 조정해야 한다.
- 자세한 내용: `02-systems/NOTE_SYSTEM.md`("노트 흔들림 연출" 절),
  `01-user-guide/INSTALL_AND_LAYOUT.md`(6절)

## 2026-07-27 추가: 설정 파일로 점수 상한 지정

- **추가한 것**: `SaveCustomKey/config.txt`의 `MaxScore` 항목으로 만점 기준값을 지정할 수 있게 함.
  새 훅 `JudgeScoreMaxHook`(`Hooks/GameplayHooks.cs`, Harmony Transpiler)이
  `RG_PS_Judgement.Update()` / `CalculateJudgeScore(float)`에 리터럴로 박힌 `1000000f`를 교체.
- 상수를 새 값으로 굽지 않고 `GetMaxScore()` 호출로 바꿔서, 설정 로드와 패치 적용 순서에
  관계없이 항상 최신 설정값을 읽도록 함. `MaxScore`가 기본값이면 `Prepare()`가 `false`를 반환해
  패치를 아예 붙이지 않음.
- 이전 버전에서 만들어진 `config.txt`에는 `MaxScore` 항목이 없으므로, 없으면 파일 끝에 기본값 줄을
  자동으로 덧붙임.
- **검증**: `dotnet build` 성공(경고 0개), 로직 테스트 6개 통과, 게임 `Mods/`에 배포 완료.
  실게임에서 점수 상한이 실제로 바뀌는지는 **미확인** — 값을 바꿔 플레이 확인 필요.
- 자세한 내용: `02-systems/SCORE_SYSTEM.md`("점수 상한 설정" 절),
  `01-user-guide/INSTALL_AND_LAYOUT.md`(6절)

## 2026-07-26 추가: 플레이 씬 키뷰어 (v0.1.4)

- **추가한 것**: 플레이 씬 하단 중앙에 7개 레인(LT LL L GATE R RR RT)의 실시간 입력 상태를 표시하는
  오버레이. 새 파일 `Features/KeyViewerFeature.cs`, `Main.OnUpdate()/OnGUI()`에서 호출.
- 키 라벨은 `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()`에서 읽으므로 게임에서
  키를 리매핑하면 그대로 반영됩니다. 입력 감지는 `Input.GetKey()` 직접 폴링 — 게임의
  `ManagerPlay.LaneTouchStates`는 일시정지/게이트 미개방 상태에서 갱신되지 않아 키뷰어 용도로는 부정확함.
- `config.txt`의 `EnableKeyViewer` 항목은 이전부터 파싱만 되고 소비하는 코드가 없는 죽은 플래그였는데,
  이번에 실제로 동작하게 됨.
- **검증**: `dotnet build` 성공(경고 0개), 실게임에서 표시 확인 완료.
- 자세한 내용: `02-systems/PLAY_OVERLAY.md`, `01-user-guide/INSTALL_AND_LAYOUT.md`(6절)

## 2026-07-26 수정: 판정바가 실제 게임 판정과 어긋나던 문제 (v0.1.4)

- **증상**: 표시되는 ms 값 자체는 맞았지만, 색과 라벨이 실제 판정 등급과 일치하지 않았음.
- **원인**: 판정바가 `±30ms = Perfect`, `±70ms = Great`로 **하드코딩**되어 있었음. 실제 판정 범위는
  `ManagerPlay.Set()`이 난이도별 `JudgeBalancer.BalanceList[(int)lv]`를 주입하는 구조라
  Comet 72ms / Nova 54ms / SuperNova·Quasar 36ms(BLUESTAR 기준)로 전부 다름. 즉 어떤 난이도에서도
  하드코딩 값과 맞지 않았고, Comet에서 50ms로 친 BLUESTAR가 판정바에서는 FAST/SLOW로 표시됨.
- **수정**:
  - 틱 색을 오차 크기로 추정하지 않고, `OnGetJudge`가 넘겨주는 `EJudges` 값을 그대로 사용
    (BLUESTAR 파랑 / WHITESTAR 흰색 / YELLOWSTAR 노랑 / REDSTAR 빨강).
  - `JudgmentBar.RefreshJudgeRange()`가 `RG_PS_Judgement.JudgeRange`를 런타임에 읽어 배경 박스와
    바 전체 스케일을 난이도에 자동으로 맞춤.
  - 오차 텍스트를 소수점 1자리 + 판정 등급명으로 변경(`+32.4 ms · BLUESTAR (FAST)`). 기존 `F0` 반올림
    표시가 게임 화면 숫자(`Mathf.Floor`)와 1ms 어긋나 보이던 문제도 해소.
- **미해결로 남긴 것**: `OnGetJudge`는 `WidgeInvoke`로 모든 `PlayWidget`에 브로드캐스트되고
  `JudgeTextViewer`가 2-인자 버전을 오버라이드하지 않아, 히트 1회가 중복 등록될 수 있음. 판정바 표시에는
  영향이 없지만(같은 값이 겹쳐 그려짐) 결과 화면 통계로 집계할 계획이라면
  `RG_PS_Judgement.TryJudgeShortNote`(노트당 1회) 후킹으로 옮겨야 함.
- **검증**: `dotnet build` 성공(경고 0개), 실게임에서 판정 등급별 색이 정상 표시되는 것 확인 완료.
- 자세한 내용: `02-systems/PLAY_OVERLAY.md`

## 2026-07-18 추가: InventoryPopup 모드의 노트 스킨 기능 이식

- **배경**: 별도 저장소 `H:\source\repos\InventoryPopup`에 있던 커스텀 노트 스프라이트(스킨) 교체
  기능을 sxtg2-mod로 통합해달라는 요청.
- **가져온 것**: `RhythmGame.NoteGenerator.Generate` 후킹 → 생성된 `RG_NoteObject`의
  `shortNote`/`tailNote`/`holdTexture` 필드에 `CustomNotes` 폴더의 PNG 스프라이트를 적용 → UI 렌더러
  강제 갱신. 새 파일: `Loaders/CustomNoteSpriteLoader.cs`, `Hooks/Note/NoteSpriteHook.cs`,
  `Helpers/UI/NoteRendererRecovery.cs`.
- **가져오지 않은 것**: `InventoryPopup`에 있던 진단용 코드(모든 public 메서드를 무차별 후킹해서 로깅,
  `NoteAnalyzer`/`SceneAnalyzer`/`UIRendererAnalyzer`, `Setter_NoteSpeed` 후킹 등)는 실제 기능이 아니라
  분석 도구였으므로 이식하지 않음. 하드코딩된 게임 경로(`H:\Sixtar Gate STARTRAIL custom mode`)도
  sxtg2 관례대로 `Application.dataPath` 기반 동적 경로로 교체.
- **검증**: `dotnet build` 성공(경고 0개). 실게임 동작 확인은 아직 안 됨 — `CustomNotes` 폴더에 PNG를
  넣고 플레이해서 확인 필요.
- 자세한 내용: `02-systems/NOTE_SYSTEM.md`("노트 스킨" 절), `02-systems/HOOK_SYSTEM.md`(NoteSpriteHook),
  `01-user-guide/INSTALL_AND_LAYOUT.md`(5절, CustomNotes 폴더 규칙)

## 2026-07-18 추가: SaveCustomKey 폴더 생성 로직

- `{게임 설치 폴더}\SaveCustomKey\` 폴더를 모드 초기화 시 자동 생성하는 로직만 추가함
  (`Helpers/SaveCustomKeyFolderHelper.cs`). 아직 이 폴더를 실제로 읽고 쓰는 기능은 없음 — 향후
  커스텀 키 프리셋 파일 저장/불러오기 기능을 위한 준비 단계.
- 자세한 내용: `01-user-guide/INSTALL_AND_LAYOUT.md`(6절)

## 2026-07-18 수정: 게임 종료 시 "씬 감지 모드 정리 중 오류" 에러

- **증상**: 게임을 종료할 때마다 `MelonLoader\Latest.log`에 빨간 ERROR 줄로
  `씬 감지 모드 정리 중 오류 발생: Operation is not valid due to the current state of the object.`가 찍힘.
- **근본 원인**: 스택 트레이스를 추가해 확인한 결과, `System.MulticastDelegate.RemoveImpl` →
  `SceneManager.remove_sceneLoaded`에서 발생하는 `InvalidOperationException`. Unity가 사용하는 구형
  Mono 런타임에서 `OnApplicationQuit` 시점에 정적 이벤트 구독을 해제하려 할 때 나타나는 런타임 레벨
  특성으로, 모드 로직 버그가 아님.
- **판단**: `SceneDetector.Cleanup()`은 `Main.OnApplicationQuit()` 단 한 곳에서만 호출되고 있었고,
  프로세스가 종료되는 시점에 이벤트 구독을 해제하는 것 자체가 아무 효과가 없음(그 이후 `sceneLoaded`가
  다시 발화할 일이 없음). 즉 이 호출은 아무 이득 없이 Mono의 취약한 내부 경로만 건드리고 있었음.
- **수정**: 로그 레벨을 낮추거나 예외를 조용히 삼키는 방식 대신, 애초에 의미 없던
  `Main.OnApplicationQuit()`과 `SceneDetector.Cleanup()`을 완전히 제거함.

## 2026-07-18 수정: 커스텀 차트 스코어/클리어 사운드 타이밍 버그

- **증상**: 커스텀 차트 플레이 중 곡이 다 끝나기도 전에(또는 이상한 시점에) `Clear_FullCombo`/
  `Clear_Normal` 사운드가 재생됨.
- **근본 원인**: `SXGTData.totalNotes`/`totalNoteWithTicks`가 도너(복제 원본) 트랙의 노트 개수로 남아있었고,
  `CustomChartInjector`는 `laneData`(노트 리스트)만 갈아끼울 뿐 이 개수 필드는 갱신하지 않았음. 게임의
  스코어 계산(`JudgeScore`)과 곡 종료 판정(`elapsedNote >= totalNoteWithTicks`)이 전부 이 값을 기준으로
  동작하기 때문에, 실제 커스텀 차트와 도너 트랙의 노트 수가 다르면 판정이 어긋남.
- **기존에 있던(효과 없던) 시도**: `maxScore`/`MaxScore` 필드를 -1로 바꾸는 보정이 있었지만, 애초에
  스코어 계산식이 그 필드를 참조하지 않아 무의미했고, 클리어 사운드를 `KeyBlue_Tam`으로 바꾸는 임시 후킹도
  증상만 가리고 있었음.
- **수정**: `CustomChartInjector`가 노트를 레인에 실제로 주입하면서 성공한 노트 수를 직접 세어(레인 9/10
  제외, 홀드 노트는 `tickLength`만큼 가산) 주입 완료 직후 `SXGTData.totalNotes`/`totalNoteWithTicks`를
  덮어쓰도록 함. 실게임 테스트로 확인 완료.
- **후속**: 근본 원인이 고쳐지면서 `Clear_FullCombo`/`Clear_Normal`을 `KeyBlue_Tam`으로 가리던 임시방편이
  불필요해짐을 실게임에서 확인. `SoundObject.Play`/`PlayAndDestroy`를 후킹하던 클리어 사운드 교체 코드를
  삭제하고, 부트 초반 Resources 전체 스캔도 제거함.
- 자세한 내용: `02-systems/SCORE_SYSTEM.md`, `01-user-guide/TROUBLESHOOTING.md` (5번 항목)

## 최근 정리 내역

- 미사용/비활성 C# 파일 제거
  - `NumberInterpolatorHook`
  - `CustomAlbumManager`
  - `DictionaryHelper`, `InitReport`, `ResourceManagerHelper`
  - `NoteGroupProcessor`, `NoteMatcher`, `NoteDataExtractor`
  - `Models/*`, `Manipulators/*`
- 진단성 후킹 제거
  - `SXGTReaderHook.*`
  - `MusicSelectAnalyzer.Diagnostics`
  - `SXGTDataHook.Diagnostics`
- 초기 진단 스캔 제거
  - `InitialMediaFileScanner`
- 중복 책임 정리
  - `BmsFileResolver` 추가
  - BMS 파일 확장자와 파일 선택 규칙 통합
- 불필요한 경고 제거
  - `ManagerPlay.targetBestScore` 보정 제거
- 2026-07-18 불필요 코드 정리
  - `HighscoreMeterHook` 및 `SoundObjectClipAccessor` 삭제
  - `SXGTDataHook.Score`의 무효한 `maxScore` 보정 삭제
  - ESC 강제 일시정지 호출/탐색 코드 삭제
  - 원본 `PauseGame` 이후 커스텀 자켓 적용만 유지

## 현재 핵심 흐름

```text
MusicSelect
  -> TrackDataAnalyzer가 커스텀 TrackData 주입
  -> ManagerMusicSelectHook이 선택 트랙/썸네일/프리뷰 처리

PlayLoading / PlayStart
  -> TextHook 또는 CustomPlayStartupFlow가 BMS 로드
  -> BmsFileResolver가 BMS 파일 선택
  -> BmsParser가 파싱
  -> CustomChartInjector가 노트 생성 준비

SXGTData / ManagerPlay
  -> SXGTDataHook가 원본 노트 제거
  -> CustomChartInjector가 laneData에 커스텀 노트 주입
  -> BGAPlayerHook/BGMPlayerHook이 미디어 교체
  -> BGABGMSyncHook이 BGA/BGM 동기화
```

## 남은 주의점

- `TextHook` 기반 `"커스텀 차트"` 텍스트 감지는 아직 넓은 후킹입니다.
- `MusicSelectAnalyzer`는 여전히 씬 전체 탐색을 일부 수행합니다.
- `FindObjectsOfType` 기반 탐색은 모딩 특성상 남아 있지만, 자주 호출되는 경로인지 계속 확인해야 합니다.
- `02-systems/`의 일부 상세 문서는 과거 코드 설명이 남아 있을 수 있습니다.
