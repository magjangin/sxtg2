# Changelog

이 저장소(`sxtg2`)는 **Sixtar Gate STARTRAIL 레거시 Mono 빌드(Unity 2020.3.9f1)** 전용입니다.  
2026-11-06 게임의 IL2CPP 전환 이후 버전은 후속 저장소 [magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)에서 이어집니다.

## [1.11.3] - 2027-01-02

6차 10회차 풀코스 리팩토링·안전성·성능·도구 감사(오프라인 빌드·단위 테스트 검증, 실기 게임 실행 점검은 미실시)입니다.

### 리팩토링
- **대형 유틸 파일 역할별 분리 (r1, r4):** `ConfigValueParser.cs`에서 `ConfigFileText.cs`·`SharedFile.cs`·`AtomicFile.cs`를, `ModHelpers.cs`에서 `ModLog.cs`·`ThumbnailLoader.cs`를 별도 파일로 분리했습니다(C# 39 → 46개).
- **순수 로직 분리 및 단위 테스트 확충 (r2, r3):** `KeyLabelFormatter.cs`(키뷰어 라벨 포맷)와 `CustomNoteRules.cs`(커스텀 노트 타입 판별·스프라이트 탐색 우선순위)를 Unity 비의존 순수 모듈로 분리하고 단위 테스트 2건을 추가했습니다(99 → 101개).
- **긴 메서드 단계별 분리 (r5, r6, r7, r8):** `CustomNoteSkinFeature.cs`, `LaneCoverHook.cs`(`AttachCoverState`, `TryBuildClipResult`), `AudioHooks.cs`(`ApplySyncCorrection`, `ConfigureAndPrepareVideoPlayer`), `SaveCustomKeyConfig.IO.cs`(`ApplyLoadedConfigLines`), `BmsParser.cs`(`TryGetCachedResult`, `StoreCachedResult`), `Main.cs`(`InitializeCoreServices`, `ApplyPatches`, `RegisterSceneTracking`), `JudgeAndScoreHooks.cs`(`CollectMatchingMethods`)를 분리해 `sxtg2-mod` 내 40줄 이상 메서드를 0개로 줄였습니다.
- **도구 정리 (r10):** `tools/CsOutlineGenerator/Program.cs`의 접근자 제거 중복 로직을 `CreateExpressionGetter`/`StripAccessorList`로 통합했습니다.

### 수정·성능
- **예외·화면 크기·비유한 값 방어 (r8):** `KeyViewer.Draw`·`JudgmentBar.DrawJudgmentBar`의 화면 크기 `<= 0` 가드, `CustomNoteSpriteLoader.Initialize` 폴더 생성 예외 격리, `NoteSpeedChaosHook.ApplyHoldMultiplier`의 `maskCenterY`/`tailY` 비유한 값 가드를 보강했습니다.
- **할당·정렬 최적화 (r9):** `BmsParser.FindBaseBpm`의 `Split` 할당을 `IndexOfAny` 기반으로 제거하고, `CustomChartInjector.ClearLaneData`의 빈 `unfinished` 리스트 할당과 `PairHoldNotes`의 단건 정렬을 생략했습니다.
- **스캔 도구 버그 수정 (r10):** `tools/method_length_scan.py`의 `strip_line_comment`가 이스케이프 따옴표(`\"`, `\'`)·축자 문자열(`@"..."`)과 문자열 내부 중괄호를 올바르게 처리하도록 수정했습니다.

### 확인
- 오프라인 빌드·단위 테스트 검증(이번 회차 실기 게임 실행 점검은 미실시): Release x64(`/p:TreatWarningsAsErrors=true`) 경고 0·오류 0, `CsOutlineGenerator` 경고 0·오류 0, `sxtg2.LogicTests` 101개 전체 통과(실패 0).

## [1.11.2] - 2027-01-02

5차 10회차 풀코스 리팩토링·안전성·성능 감사(오프라인 빌드·단위 테스트 검증, 실기 게임 실행 점검은 미실시)입니다.

### 리팩토링
- **순수 로직 분리 및 단위 테스트 확충 (r1, r2, r7):** `BgaSyncMath.ComputeTargetPlaybackSpeed`, `CustomTrackRules`(안정 ID·난이도 배열·앨범 폴더 필터, OS 독립 구분자 처리), `ColorParser`(키워드·쉼표 RGBA 파서)를 순수 모듈로 분리하고 단위 테스트 3건을 추가했습니다(96 → 99개).
- **대형 파일·긴 메서드 분리 (r2, r3, r4, r5, r6, r9, r10):**
  - `JudgmentBarFeature.cs` → `JudgmentBarFeature.Rendering.cs` (`partial class JudgmentBar`, 텍스처 생성 예외 시 `Destroy` 누수 방지 포함)
  - `CustomMarathonFeature.cs` → `CustomMarathonFeature.Overlay.cs` (`partial class CustomMarathon`, `UpcomingAfter` null 가드 포함) + `Prepare` 헬퍼 분리
  - `AudioHooks.cs` → `AudioFileResolvers.cs` (`BgaFileResolver`, `BgmFileResolver`)
  - `MusicSelectFeature.cs` 프리뷰 메서드(`PlayPreviewPrefix`, `LoadAndPlayPreview`), `GameplayHooks.cs`(`FetchBMSToModulesPrefix`), `TrackInfoParser.cs`(`FindTrackInfoFile`, `ParseDifficulties`), `SaveCustomKeyConfig.cs`(`ResetToDefaults`), `BmsParser.Timeline.Build.cs`(`Build`)를 단계별 헬퍼로 분리했습니다.

### 수정·성능
- **null·범위 방어 보강 (r8):** `SmokeTest.cs`의 `RG_SceneManager`·`laneData`·빈 레인 방어, `NoteVisualHooks.cs`(`NoteSpeedChaosHook.GetMultiplier`)의 `transform` null 가드, `CustomMarathonFeature.cs`(`StartTrack`)의 `_run == null` 경고 문구 정합성을 보강했습니다.
- **노트 짝짓기 할당 최적화 (r9):** `BmsParser.Notes.cs`(`PairHoldNotes`)의 LINQ `GroupBy`/`OrderBy`를 안정 순서 보존 딕셔너리 그룹핑·인덱스 정렬로 전환했습니다.

### 확인
- 오프라인 빌드·단위 테스트 검증(이번 회차 실기 게임 실행 점검은 미실시): Release x64(`/p:TreatWarningsAsErrors=true`) 경고 0·오류 0, `sxtg2.LogicTests` 99개 전체 통과(실패 0).

## [1.11.1] - 2027-01-02

### 수정
- BMS 머리줄의 이름과 값 사이가 전각 공백(　)이나 줄바꿈 없는 공백이면 그 줄을 못 읽던 것을 고쳤습니다.

### 내부
- 레인 커버의 가림 경계 계산을 정리했습니다(가려지는 자리는 그대로).

### 확인
- 이 버전으로 게임을 켜서 확인했습니다. 시험 곡의 노트 183개를 모두 쳤고 시각 오차는 최대 0.003ms입니다. 로직 시험 96개 통과. 손으로 직접 친 판정은 확인하지 않았습니다.

## [1.11.0] - 2027-01-02

### 추가
- 무인 점검(스모크 테스트)을 모드 안에 합쳤습니다. `SaveCustomKey/config.txt`에서 `SmokeTest=1`로 두고 게임을 켜면 소리 없이 커스텀 곡 하나를 스스로 플레이해 결과 화면까지 가 보고, 로그에 `[SmokeTest] PASS` 또는 `FAIL`을 남깁니다. 기본은 꺼짐이고, 꺼져 있으면 훅도 붙지 않습니다. 켜져 있는 동안 저장 데이터와 서버에는 아무것도 쓰지 않습니다.
- 점검할 때 `Mods`에 잠깐 넣던 도우미 모드(`zz_playtest.dll`)는 없앴습니다.

### 변경
- 처음 켤 때 설정 파일에 `SmokeTest` 항목이 더해집니다. 쓰던 값은 그대로이고 이전 파일은 `config.txt.bak`으로 남습니다.

### 확인
- 이 버전으로 게임을 켜서 확인했습니다. 시험 곡은 노트 183개를 모두 쳤고 시각 오차는 최대 0.003ms, 시험 곡 없이 켰을 때는 실제 곡(497노트)이 결과 화면까지 갔습니다. 로직 시험 95개 통과.
- 같은 날 나온 1.10.19의 변경을 모두 담고 있습니다.

## [1.10.19] - 2027-01-02

4차 풀코스 감사(6회차 실행, 5~6회차 연속 실질 변경 없음 조기 종료)·리팩토링·단위 테스트 보강입니다.

### 수정
- **전각 `％` 숫자 설정 버그 수정 (`SaveCustomKeyConfig.cs`):** `Number()` 설정 파싱 시 `ToHalfWidth`를 먼저 적용해 `30％`, `３０％` 같은 전각 퍼센트 기호가 기본값(0)으로 초기화되던 문제를 수정했습니다.
- **Unity `gameObject` 생존 가드·마라톤 방어 (`MusicSelectFeature.cs`, `AudioHooks.cs`, `GameplayHooks.cs`, `CustomMarathonFeature.cs`):** 프리뷰/BGA의 `gameObject == null` 가드, `CustomMarathon.Prepare`의 빈 ID 제외, `Update`의 `BackToMusicSelect` 누락 시 경고 후 중단, `DrawLoadingBanner`의 인덱스 범위 가드를 추가했습니다.
- **개발 도구 수정 (`tools/CsOutlineGenerator/Program.cs`, `tools/method_length_scan.py`):** `IsOrHolds`의 드라이브 루트(`C:\`, `H:\`) 이중 구분자 버그를 수정하고, `method_length_scan.py`가 대상 폴더 및 `--threshold`·`--limit` 인자를 받도록 개선했습니다.

### 리팩토링
- **`TryParseSideSetting` 표 통합 (`ConfigValueParser.cs`, `SaveCustomKeyConfig.Parsing.cs`):** `JudgmentBarSide` 해석을 `SideNames` 사전 표 기반의 순수 메서드로 통합해 `ShapeNames`·`ColorKeywords`와 패턴을 맞췄습니다.

### 테스트·검증
- `sxtg2.LogicTests` 단위 테스트 8건 추가(87 → 95개, 실패 0개): `TryParseSideSetting`, `BmsControlFlow`(고정/중첩/미종료/불일치), 3자리 `#WAV`·`#BPM`·`#STOP`+변박 복합, 3연속 게이트, 한 마디 복수 16진 변속, `TrackInfo` 구분자 보존·빈/없는 폴더, `SharedFile.ListSongFiles` 정규화 정렬·부속 필터.
- Release/Debug x64 빌드, `CsOutlineGenerator`, `playtest` 빌드 모두 경고 0·오류 0. **게임 실행 확인은 하지 않았습니다.**

## [1.10.18] - 2027-01-02

리팩토링 중심이며 플레이 동작은 그대로입니다.

### 수정 (개발용 도구)
- `tools/CsOutlineGenerator`는 출력 폴더를 통째로 지우고 다시 만드는데, 출력 경로로 원본 폴더나 그 상위 폴더를 주면 원본까지 지웠습니다. 이제 거절합니다. 변환하지 못한 파일이 있으면 종료 코드 1로 알립니다.

### 리팩토링
- 파일 주소 만들기(`ConfigValueParser.ToFileUri`)를 `StripExtendedPrefix`·`AppendRoot`로 나누고, 읽는 곳이 없던 판정바 변수 두 개를 뺐습니다.
- 1,547줄짜리 로직 시험을 주제별 다섯 파일로 나눴습니다. 시험을 목록에 따로 등록하지 않아도 모두 돌아갑니다.

### 확인
- 주소 300만 개를 이전 코드와 견줘 결과가 같습니다. 무작위 채보 60,000개(노트 153만 개)의 시각이 따로 짠 기준 계산과 0.004ms 안에서 맞습니다. 로직 시험 87개 통과.

## [1.10.17] - 2027-01-01

곡 정보 파일을 더 너그럽게 읽습니다. 플레이 동작은 그대로입니다.

### 개선
- 같은 곡 폴더를 다른 커스텀 차트 모드와 함께 쓸 수 있게, `info.txt`의 이름표를 일곱 모드가 같은 목록으로 읽습니다. 이름표와 값 사이에 `=`·`＝`도 쓸 수 있습니다.

### 리팩토링
- 키뷰어의 키 이름과 인코딩 표시(BOM) 판별을 표로 바꾸고, 배경음 해제 코드를 `DisposeQuietly`로 합쳤습니다.

### 확인
- 글자·곡 정보 무작위 입력 46,000건을 이전 버전과 견줘 결과가 같습니다. 로직 시험 87개 통과.

## [1.10.16] - 2027-01-01

리팩토링 중심이며 플레이 동작은 그대로입니다.

### 리팩토링
- 설정의 색 이름과 도형 이름을 길게 이어진 조건문 대신 표(`ColorKeywords`, `ShapeNames`)에서 찾습니다. 이름을 더할 때 표에 한 줄만 넣으면 됩니다.

### 확인
- 설정·색·채보 무작위 입력을 이전 버전과 견줘 결과가 같습니다. 로직 시험 87개 통과.

## [1.10.15] - 2026-12-31

### 리팩토링
- `BmsControlFlow.cs`의 100줄 넘는 분기 처리 함수를 `BranchState` 클래스로 나눴습니다. `#RANDOM`·`#IF`·`#SWITCH`를 읽는 결과는 그대로입니다(이전 버전과 제어 구문 6,000개, 실제·무작위 채보 1,500여 개를 견줘 차이 0). 여덟 모드가 namespace만 다른 같은 파일을 씁니다.

## [1.10.14] - 2026-12-31

플레이 동작은 그대로 유지하며, 3차 10회차 풀코스 감사·리팩토링·테스트 확충을 반영했습니다.

### 리팩토링
- **긴 메서드 단계별 분리 (1~2회차):** `ConfigValueParser.cs`(`AtomicFile.WriteAllText`), `MusicSelectFeature.cs`(`InjectCustomTracks`), `LaneCoverHook.cs`(`TryComputeClip`), `AudioHooks.cs`(`SyncPlayingVideo`), `SaveCustomKeyConfig.IO.cs`(`SetCustomNotesFromInventory`)를 단계별 헬퍼로 분리했습니다.
- **중복 경로·상수 통합 (3회차):** 4곳에 중복된 `Path.GetDirectoryName(Application.dataPath)` 계산을 `ModHelpers.cs`의 `GamePaths`로 통합하고, `AudioHooks.cs`의 싱크 임계값(`SyncCheckIntervalSeconds`, `HardResyncThresholdSeconds`)을 상수화했습니다.

### 감사·안전성·성능·경계 보강
- **Unity 생존·텍스처 가드 (4회차):** `AudioHooks.cs`(`ReleaseClip`, `ApplyLoadedClip`)의 `gameObject == null` 가드와 `GuiTextures.LoadSpriteFromBytes`의 빈 바이트 조기 반환을 보강했습니다.
- **업데이트 내성 보강 (5회차):** `SafeReflect.FieldRef` 빈 필드명 가드, `SafeReflect.MethodDelegate` 열린 제네릭 메서드 가드, `SafePatcher.PatchAll`/`Describe` null 방어를 추가했습니다.
- **성능·할당 최적화 (6회차):** `AudioHooks.GetAudioType`, `ConfigValueParser.IsPlaySceneName`, `TrackInfoParser.ApplyTrackInfoEntry`의 `ToLowerInvariant` 할당을 제거하고 `OrdinalIgnoreCase` 비교로 전환했습니다.
- **경로·인코딩·I/O 경계 (7회차):** `ConfigValueParser.ToFileUri`의 루트(`/`, `C:/`, `C:\`) 슬래시 보존, `ConfigFileText.Decode` null/빈 바이트 방어, `AtomicFile.WriteAllText` `encoding == null` 방어를 보강했습니다.

### 테스트·문서
- `sxtg2.LogicTests` 단위 테스트 6건 추가(81개 → 87개).
- `AGENTS.md` 및 다국어 `README*.md` 테스트 수(87개)를 동기화했습니다.

## [1.10.13] - 2026-12-31

플레이 동작은 그대로 유지하며, 2차 10회차 풀코스 감사·리팩토링·테스트 확충을 반영했습니다.

### 리팩토링
- **JudgmentBar 정리 (`Features/JudgmentBarFeature.cs`):** 캡슐·삼각 마스크 텍스처 생성/캐시를 `GetOrCreateMaskTexture`로 통합하고, 4회 반복되던 그림자 라벨을 `DrawShadowedLabel`로 추출했으며 기본 판정 범위·크기·캐시 한도 상수를 정리했습니다.
- **설정 파싱·오디오·앨범 필터 정리:** `SaveCustomKeyConfig.Parsing.cs`의 `ParseSideSetting`·`ParseColorSetting`·`TryParseColorComponent`가 `ConfigValueParser.ToHalfWidth`·`TryParseNumber`를 재사용하도록 통합하고, `AudioHooks.cs`의 스트리밍 임계값 상수화·확장자 중복 조회 제거, `MusicSelectFeature.cs`의 `IsIgnoredAlbumDirectory`(`__MACOSX`·`._*` 제외) 분리를 적용했습니다.
- **전수 정리:** `GameplayHooks.cs`, `JudgeAndScoreHooks.cs`, `LaneCoverHook.cs`, `LaneCoverHook.Debug.cs`, `NoteVisualHooks.cs`, `ModHelpers.cs`, `SaveCustomKeyConfig*.cs`, `BmsParser.cs`, `TrackInfoParser.cs`의 미사용 `using` 지시문을 제거하고, `NoteSpriteHook`의 반복 오류 억제를 `ModLog.WarningOnChange`로 일원화했습니다.

### 감사·안전성·성능·경계 보강
- **예외·Null·리소스 가드:** `SaveCustomKeyConfig.IO.cs`·`Main.cs`·`MusicSelectFeature.cs`·`CustomNoteLoaders.cs`의 `Application.dataPath` 상위 경로 null 가드, `CustomNoteLoaders.cs` 중복 스프라이트 교체 시 기존 텍스처 해제 및 자식 null 가드, `CustomMarathonFeature.cs`의 트랙/`ManagerResult` null 가드, `LaneCoverHook.TryExpandRootRect`의 root null 가드를 추가했습니다.
- **업데이트 내성·호환성:** `Main.LogRuntimeVersion`이 모드 어셈블리 버전도 함께 기록하도록 보강하고, `NoteSpeedChaosHook`의 `NaN`/`Infinity` 가드, `AutoPlayHook.GetLaneCount` null 가드, `AllPerfectJudgeHook`의 `IsEnum`/빈 열거형 안전 처리, `CustomNoteSkin.SetTimingPostfix`의 `transform` null 가드를 추가했습니다.
- **성능·할당 최적화:** `ConfigValueParser.TrySplitSetting`의 주석 앞 공백 판별을 할당 없는 `HasNonWhitespaceBefore`로 전환하고, `TrackInfoParser.FindTrackInfoFile`의 NFC 정규화 결과를 1회 캐싱·`ParseDifficulties`의 `Exists` 델리게이트 제거·`CustomMarathon.Prepare` 단일 패스 수집을 적용했습니다.
- **플랫폼·인코딩·I/O 경계:** `SharedFile.IsReservedDeviceName`이 하위 경로 구분자(`/`, `\`)를 포함한 입력도 파일명 기준으로 판별하도록 보강하고, `SharedFile.ReadAllBytes`의 0바이트 빈 파일 즉시 반환(`Array.Empty<byte>()`), `AtomicFile.WriteAllText`의 빈 경로 차단·`Path.GetFullPath` 정규화를 추가했습니다.

### 테스트·문서
- `sxtg2.LogicTests` 단위 테스트 8건 추가(73개 → 81개).
- `AGENTS.md`(MelonLoader 버전 표기 통일), `README.md`·`README.en.md`·`README.ja.md`·`README.zh-CN.md`, `docs/environment-and-architecture.md`, `docs/hooks-and-pipeline.md`의 수치·버전 설명을 동기화했습니다.

## [1.10.12] - 2026-12-31

플레이 동작은 그대로 유지하며, 10회차 풀코스 감사·리팩토링·테스트 확충을 반영한 버전입니다.

### 리팩토링
- **파서·차트·설정 긴 메서드 분리:** `SaveCustomKeyConfig.Parsing.cs`(`ParseColorSetting`), `SaveCustomKeyConfig.IO.cs`(`LoadConfigFile`), `CustomChartInjector.cs`(`InjectBmsNotesToLaneData`, `CreateNote`), `BmsParser.cs`(`ParseBmsFromLines`), `BmsParser.Notes.cs`(`ParseNoteData`, `PairHoldNotes`), `BmsParser.Timeline.Build.cs`(`ReadEvents`), `TrackInfoParser.cs`(`ParseTrackInfoFile`).
- **에셋·미디어·오버레이·패치 긴 메서드 분리:** `AudioHooks.cs`(`CheckAndSync`, `LoadAudio`), `LaneCoverHook.cs`(`TryComputeClip`, `TryExpandRootRect`), `MusicSelectFeature.cs`(`LoadAndPlayPreview`), `KeyViewerFeature.cs`(`Draw`), `CustomMarathonFeature.cs`(`StartTrack`, `Draw`), `CustomNoteLoaders.cs`(`TryLoadSpriteFile`), `NoteVisualHooks.cs`(`ApplyHoldMultiplier`).
- **중복 코드 제거 및 공통 유틸 정리:** `ConfigValueParser.LineSeparators` 공유, `TrackInfoParser.ReadLinesWithFallback` → `ConfigFileText.Decode` 재사용, `GuiTextures.LoadSpriteFromBytes` 공유, `BGMPlayerHook.CreateAudioRequest`·`CancelAndDisposeRequest`·`ReleaseClip` 공유, `CustomMarathonFeature.DrawBannerBox` → `GuiTextures.Fill` 재사용.

### 감사 및 안전성 강화
- **예외 격리·로그:** 반복 호출 경로(`JudgmentBar.RegisterHit`·`RefreshJudgeRange`·`TryJudgeShortNote`, `NoteRendererRecovery`, `CustomNoteSkin.SetTimingPostfix`)를 `ModLog.WarningOnChange`로 전환하고, `WarningOnChange`에 `Exception` 오버로드·스레드 안전 잠금·`ErrorsOnly` 조기 반환을 추가했습니다.
- **업데이트 내성·생존 가드:** `NoteSwayHook`·`NoteSpeedChaosHook`의 `null`/비유한(`NaN`/`Infinity`) 가드, `LaneCoverHook.TryGetLaneDistances` 퇴화 투영 가드, `TrackDataAnalyzer`의 `donor` null 가드, `ManagerPlayHook`·`JudgmentBar`·`CustomMarathon`의 방어 가드를 보강했습니다.
- **성능·정규식·문화권 안전성:** `SaveCustomKeyConfig.IO.cs` 설정 치환 정규식을 `Compiled | CultureInvariant` 정적 캐시로 전환하고, `BmsParser`·`CustomMarathon`·`MusicSelectFeature`의 문자열 비교·컬렉션 `StringComparer`를 명시했으며 미사용 `using`을 정리했습니다.
- **파일 I/O 안전성:** `AtomicFile.WriteAllText`에서 부모 디렉터리 보장·고유 임시 파일명·`Flush(flushToDisk: true)`를 적용하고, `SharedFile.ListSongFiles`에서 Windows 예약 장치 이름(`CON`, `NUL`, `COM1~9`, `LPT1~9`, `aux .txt` 포함)을 제외하고 NFC 정렬을 적용했습니다. `TrackInfoParser.FindTrackInfoFile`의 NFC/NFD 비교와 `MusicSelectFeature`의 `__MACOSX` 제외도 보강했습니다.

### 테스트·문서
- `sxtg2.LogicTests` 크로스플랫폼 단위 테스트 10개 추가(63개 → 73개).
- `AGENTS.md`, `README.md`, `docs/environment-and-architecture.md`, `docs/hooks-and-pipeline.md`의 C# 파일 수(33개) 및 테스트 수(73개)를 동기화했습니다.

## [1.10.11] - 2026-12-30

플레이 동작은 그대로이고, 코드 구조만 정리한 버전입니다.

### 리팩토링
- 153줄짜리 판정바 그리기를 자리 계산·판정 범위·기준선·틱·평균·글자로 나누고, 판정바와 키뷰어에 따로 있던 사각형 그리기를 `GuiTextures.Fill` 하나로 합쳤습니다. 설정과 화면 크기를 섞은 12만 프레임에서 그리는 자리·색·순서가 고치기 전과 모두 같습니다.

### 검증
- **게임에서 확인(2026-12-30, MelonLoader 0.7.5):** 시험 곡을 자동 연주해 PASS(노트 183개, 시각 오차 최대 0.003ms, 놓친 노트 0개).

## [1.10.10] - 2026-12-29

플레이 동작은 그대로이고, 코드 구조만 정리한 버전입니다.

### 리팩토링
- 변속·정지 표를 만드는 253줄짜리 함수를 읽기·박 위치 변환·누적으로 나눠 `Loaders/BmsParser.Timeline.Build.cs`로 옮겼습니다. 무작위 채보 3,000개, 일부러 망가뜨린 채보 1,500개, 설치된 실제 채보 29개에서 고치기 전과 결과가 모두 같습니다.

### 검증
- **게임에서 확인(2026-12-29):** 시험 곡을 자동 연주해 PASS(노트 183개, 시각 오차 최대 0.003ms, 놓침 0).

## [1.10.9] - 2026-12-29

### 리팩토링
- 판정바·키뷰어·레인 커버 디버그·마라톤 표시에 네 번 복사돼 있던 흰 텍스처 만들기를 `GuiTextures.White`(`Helpers/ModHelpers.cs`) 하나로 합쳤습니다. 화면은 같습니다.
- 쓰지 않는 함수 두 개를 지웠습니다(`JudgmentBarFeature.JudgeIndexOf`, `BmsParser.HasVariableTiming`).

### 검증
- `sxtg2.LogicTests` 63개 통과.
- **게임에서 확인(2026-12-29):** 시험 곡 자동 연주 PASS(183노트, 시각 오차 최대 0.003ms, 놓침 0). 판정바와 키뷰어를 켠 채로 예외 0건.

## [1.10.8] - 2026-12-28

### 수정
- **`#RANDOM`/`#IF`·`#SWITCH` 분기가 있는 채보에서 모든 분기의 노트가 한꺼번에 들어가 겹치던 문제 (`Loaders/BmsParser.cs`):** 분기를 몰라 모든 마디 줄을 읽었습니다. 이제 1번 분기(`#SETRANDOM n`·`#SETSWITCH n`이면 n번)만 읽어 매번 같은 차트가 나옵니다. 분기를 푸는 `BmsControlFlow.cs`는 리듬게임 모드 여덟 곳이 같은 파일을 씁니다.

### 리팩토링
- 910줄이던 `BmsParser.cs`를 노트 짝짓기(`BmsParser.Notes.cs`)와 시각 계산(`BmsParser.Timeline.cs`)으로 나눴습니다. 동작은 같습니다.

### 검증
- `sxtg2.LogicTests` 63개 통과(1개 추가). 무작위로 만든 분기 구조 20만 개를 따로 계산한 답과 맞춰 모두 같았고, 짝이 깨진 입력 30만 개에서 예외가 없었습니다. 설치된 곡에는 분기가 있는 채보가 없어 지금 곡은 달라지지 않습니다.

## [1.10.7] - 2026-12-27

### 수정
- **맥에서 옮긴 곡 폴더에서 엉뚱한 파일을 고르던 문제 (`Helpers/ConfigValueParser.cs`의 `SharedFile.ListSongFiles`):** macOS가 USB·네트워크 폴더에 남기는 부속 파일(`._chart.bms`)은 확장자가 진짜와 같고 이름순 맨 앞이라, 진짜 대신 골라져 노트 없는 곡이 됐습니다. 이제 `._`로 시작하는 파일은 무시합니다.
- **맥에서 압축한 곡의 한글이 깨지던 문제 (`SharedFile.Compose`):** 맥은 한글을 자모로 풀어(`ㅂㅗㅁ`) 저장해, 폴더 이름으로 만든 제목이 깨져 보이고 `제목` 같은 낱말을 알아보지 못했습니다. 읽을 때 한 글자로 합칩니다.
- **설정값의 전각 숫자와 쉼표 소수점 (`ConfigValueParser.TryParseNumber`·`ToHalfWidth`):** 일본어·한글 입력 상태로 적은 `１`·`０．６`과 `0,6`이 다른 커스텀 모드처럼 숫자로 읽힙니다. 전에는 기본값으로 돌아갔습니다.

### 검증
- `sxtg2.LogicTests` 62개 통과(3개 추가).

## [1.10.6] - 2026-12-27

### 수정
- **메모장 ANSI(CP949)로 저장한 `config.txt`가 깨지던 문제 (`Helpers/ConfigValueParser.cs`의 `ConfigFileText`):** 설정을 읽을 때 UTF-8로만 읽어 `켜짐` 같은 낱말이 기본값이 됐고, 게임에서 노트 스킨을 바꾸면 깨진 글자를 그대로 저장해 한국어 주석이 모두 사라졌습니다. 이제 인코딩을 알아보고, 고쳐 쓸 때는 UTF-8(BOM)로 저장합니다. 다른 여섯 모드는 전부터 그렇게 읽습니다.
- **다른 프로그램이 열어 둔 곡 파일을 못 읽던 문제 (`SharedFile`):** 편집기나 변환기가 채보·`info.txt`·자켓·노트 그림을 쓰기로 열어 둔 채 곡을 고르면 "다른 프로세스에서 사용 중"으로 실패해 노트나 자켓 없이 시작했습니다. 이제 열려 있어도 읽습니다. `config.txt`는 전처럼 저장이 끝난 뒤에 읽습니다(반쯤 저장된 파일을 읽으면 아직 안 쓰인 설정이 기본값으로 바뀝니다).

### 검증
- `sxtg2.LogicTests` 59개 통과(설정 파일을 여섯 인코딩으로 저장해 읽고 다시 써도 글자가 같은지, 열려 있는 채보를 읽는지).

## [1.10.5] - 2026-12-27

### 수정
- **한국어·일본어 옛 인코딩의 곡 정보가 깨지던 문제 (`Loaders/LegacyTextDecoder.cs`):** 1.10.3에서 넣은 CP949·Shift-JIS 읽기는 게임 안에서 한 번도 동작하지 않았습니다. 게임의 Mono에는 두 코드 페이지가 없어 `Encoding.GetEncoding(949)`가 `NotSupportedException`입니다(게임 폴더의 Mono 엔진만 띄워 확인). 이제 Windows의 `MultiByteToWideChar`로 읽고, 두 인코딩 중 어느 쪽인지는 내용으로 고릅니다.
- **뒤에 적은 원곡·BGA·자켓·앨범 크레딧이 곡 제목·아티스트를 덮던 문제 (`Loaders/TrackInfoParser.cs`):** `BGA 아티스트`, `Original Artist`, `원곡 제목`, `Album Title` 같은 줄은 무시합니다.
- **읽지 못한 난이도 칸이 뒤 값을 앞으로 당기던 문제:** `3, 6, -, 12`가 3/6/12/12로 보였습니다. 이제 그 칸만 바탕 곡의 값을 씁니다. `9+`, `Lv.9`, `3/6/9/12`, 전각 숫자도 읽습니다.
- 곡 정보의 전각 콜론(`：`)과 중국어·일본어 키(`歌名`, `曲名`, `难度` …)를 읽습니다. 후속판과 같은 목록입니다.
- **설정 파일의 켜기/끄기 낱말과 구분자를 다른 커스텀 모드와 맞춤 (`Helpers/ConfigValueParser.cs`):** 모드마다 받는 낱말이 달라, 한 모드에서 되던 `사용`·`켬`·`启用` 같은 값이 다른 모드에서는 기본값으로 돌아갔습니다. 이제 일곱 모드가 같은 낱말 목록을 쓰고, `AutoPlay: 1`과 값 뒤의 주석(`1 # 메모`)도 읽습니다. 전에는 `AutoPlay: 1`을 빠진 항목으로 보고 기본값으로 다시 써 버렸습니다.

### 검증
- 같은 `info.txt` 22가지와 곡 제목 52개를 여섯 인코딩으로 저장해 다른 모드의 해석기와 대조, 설치된 곡 정보는 고치기 전과 결과가 같습니다.
- 무작위 변속·정지·마디 길이 채보 4,000개(노트 741,960개)를 따로 만든 계산식과 대조해 가장 큰 오차 0.004ms, 깨뜨린 채보 93,000회에서 예외 0.
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 57개 통과.

## [1.10.4] - 2026-12-27

### 수정
- **맞닿은 OPEN 게이트의 길이가 0이 되던 문제 (`Loaders/BmsParser.cs`)**: 게이트(`04`/`05`)는 채널을 가리지 않고 레인 9 하나로 모입니다. 앞 게이트가 닫히는 바로 그 시각에 다른 채널에서 다음 게이트가 열리면, 파일에서 시작 줄이 끝 줄보다 위에 있을 때 앞 게이트는 끝을 잃고 뒤 게이트는 길이가 0이 됐습니다. 이제 같은 시각에서는 열려 있는 게이트를 먼저 닫아, 줄 순서와 상관없이 같은 결과가 나옵니다.
- 같은 뜻의 채보를 줄 순서·줄바꿈·주석·빈 줄 등 10가지로 바꿔 쓴 3,226개를 읽혀 찾은 결함입니다.

### 검증
- 공식 채보 2,415개는 고치기 전과 결과가 모두 같습니다. 설치된 커스텀 채보 50개 중에서는 이 결함에 걸리던 1개만 달라졌습니다.
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 52개 통과.

## [1.10.3] - 2026-12-26

### 수정 / 개선 (10회차 심층 풀코스 감사)
- **확장 UNC 경로 URI 변환 수정 (`Helpers/ConfigValueParser.cs`):** `ToFileUri`가 `\\?\UNC\server\share\...` 경로를 `file:///UNC/server/...`로 깨뜨리던 문제를 `//?/UNC/` 우선 처리로 수정해 `file://server/share/...`로 변환되도록 보강했습니다.
- **BMS 파서 줄바꿈·토큰폭 판별 보강 (`Loaders/BmsParser.cs`):** 단독 `\r` 줄바꿈(`LineSeparators`)을 파일/텍스트 양쪽 모두에서 분리하도록 통일하고, `CountDefinedTokens`에서 휴지 토큰(`00`/`000`)을 제외해 `#BPM00`/`#STOP00`가 있어도 2자리/3자리 토큰폭을 정확히 고르게 했습니다.
- **곡 정보 파서 오매칭·음수 난이도·인코딩 폴백 (`Loaders/TrackInfoParser.cs`):** `Subtitle`/`Sub Title`/`부제`가 `Title`을, `Original Artist`/`Sub Artist`/`Artist URL`이 `Artist`를 덮어쓰던 오매칭을 차단하고 음수 난이도(`-5` → `"-05"`)를 무시하도록 수정했습니다. 또한 BOM 5종 감지 및 엄격 UTF-8 → CP949 → Shift-JIS → UTF-8 폴백 디코딩(`ReadLinesWithFallback`)을 추가했습니다.
- **설정 파일 인코딩 보존·정규식 타임아웃 (`Helpers/SaveCustomKeyConfig.IO.cs`):** `RewriteConfigValues` 정규식에 1초 타임아웃을 추가하고, `ReadConfigTextWithEncoding`으로 UTF-8/UTF-16/UTF-32 BOM을 감지해 동일 인코딩으로 다시 저장하도록 보강했습니다.
- **프리뷰 클립 누수·대기 경계·텍스처 예외 안전 (`Features/MusicSelectFeature.cs`, `Helpers/ModHelpers.cs`, `Loaders/CustomNoteLoaders.cs`, `Hooks/NoteVisualHooks.cs`):**
  - 프리뷰 파일이 없는 커스텀 곡으로 옮겨도 이전 `_loadedPreviewClip`을 해제하고, `WaitForSeconds(clip.length)`에 양수·유한 가드를 추가했습니다.
  - `ThumbnailLoader.LoadSprite`와 `CustomNoteSpriteLoader.LoadCustomSpritesFromFolder`에서 `Sprite.Create` 예외 시 직전에 만든 `Texture2D`를 파괴해 VRAM 누수를 막았습니다.
  - `NoteSpeedChaosHook.NoteGeneratorStartPostfix`에서 `notePreGenerateTime`의 양수·유한 가드를 추가했습니다.
- **테스트 추가 (`sxtg2.LogicTests`):** `ConfigValueParser_ToFileUri_HandlesExtendedUncPrefix`, `ParseBmsFromText_SupportsStandaloneCarriageReturn`, `ParseBmsFromText_IgnoresZeroTokensWhenChoosingDefinitionTokenWidth` 3건을 추가했습니다(총 51개).

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 51개 통과. **게임 실행은 하지 않았습니다.**

## [1.10.2] - 2026-12-26

### 수정
- **커스텀 곡이 64개를 넘으면 자켓이 한꺼번에 사라지던 문제 (`Helpers/ModHelpers.cs`, `Features/MusicSelectFeature.cs`, `Hooks/GameplayHooks.cs`)**: v1.10.1의 자켓 캐시는 65번째 자켓을 읽는 순간 캐시 전체를 파괴했습니다. 화면에 보이던 자켓까지 사라지고, "한 번 찾아봤음" 표시가 남아 기본 자켓으로 굳었습니다. 이제 읽는 도중에는 비우지 않고 곡 선택 화면에 새로 들어올 때만 정리하며(`TrimCache`), 정리로 사라진 자켓을 다시 물으면 다시 읽습니다. 64곡 이하에서는 v1.10.1과 동작이 같습니다.

### 검증
- 해석기 교차 대조: 무작위 채보 7,700개를 따로 만든 기준 계산과 비교해 노트 수가 모두 같고 시각 오차 0.00ms.
- 공식 채보 2,247개(노트 1,519,267개)를 BMS로 뽑아 다시 읽어 원본과 비교: 빠진 노트 0개, 최대 0.96ms.
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 48개 통과. 게임 자동 점검 PASS(노트 183개, 최대 오차 0.003ms, 놓침 0). 자켓 65개 이상은 코드로만 확인했고 게임에서 직접 보지는 않았습니다.

## [1.10.1] - 2026-12-26

### 수정 / 개선 (10회차 심층 풀코스 감사)
- **BMS 파서 경계값 보강 (`Loaders/BmsParser.cs`)**: `DetectNoteValueWidth`의 6글자 `#WAV` 키 판별에 base-36 검증(`BmsTimeline.IsAllBase36`)을 추가해 `#WAV-01` 같은 비정상 키가 2자리 차트를 3자리로 오인하지 않게 했습니다. 채널 `03` 16진 BPM 파싱에도 정확한 2글자 16진 검증(`IsHexPair`)을 추가해 공백이 낀 토큰(`"00 C8"`) 오파싱을 차단했습니다.
- **문화권·확장 경로 URI 안전성 (`Features/MusicSelectFeature.cs`, `Helpers/ConfigValueParser.cs`)**: `BuildLevelArray`의 `D2` 포맷에 `CultureInfo.InvariantCulture`를 적용하고, `ToFileUri`가 Windows 확장 길이 경로 접두사(`\\?\`)를 벗기도록 보강했습니다.
- **커스텀 자켓 VRAM 누수 차단 및 캐싱 (`Helpers/ModHelpers.cs`)**: `ManagerMusicSelect.Awake()`마다 `trackDatas`가 재생성되며 자켓 `Texture2D`/`Sprite`가 해제 없이 누적되던 문제를 `ThumbnailLoader`의 경로·수정시각·크기 기반 캐시(상한 64, 초과/변경 시 `Destroy`)로 해결했습니다.
- **`UnityWebRequest` 중단·중복 `Awake` 가드·비유한 투영 방어 (`Hooks/AudioHooks.cs`, `Features/MusicSelectFeature.cs`, `Features/CustomMarathonFeature.cs`, `Hooks/LaneCoverHook.cs`, `Features/CustomNoteSkinFeature.cs`)**:
  - `BGMPlayerHook`: `_activeRequest` 추적·`Abort()`+`Dispose()` 및 `finally` 예외 격리로 `_isLoading` 고착과 요청 잔류를 방지했습니다.
  - `ManagerMusicSelectHook.CancelActivePreviewRequest`: `Dispose()` 전 `Abort()` 호출을 추가하고, 두 `AwakePostfix`에 중복 인스턴스 조기 반환 가드를 추가했습니다.
  - `LaneCoverHook.TryGetLaneDistances`: `judge.y`/`probe.y` 비유한(`NaN`/`Infinity`) 가드를 추가했습니다.
  - `CustomNoteSkin.ConfirmWindowRefreshItemInfoPostfix`: `__instance == null` 조기 반환 가드를 추가했습니다.
- **빈 `catch` 제거 및 스로틀링 경고 (`Hooks/NoteVisualHooks.cs`, `Hooks/JudgeAndScoreHooks.cs`, `Hooks/LaneCoverHook.Debug.cs`, `Main/Main.cs`)**: 프레임/초기화 경로의 무음 `catch`를 `ModLog.WarningOnChange` 또는 1회 `MelonLogger.Warning`으로 교체했습니다.
- **테스트 추가 (`sxtg2.LogicTests`)**: `ParseBmsFromText_IgnoresMalformedWavKeyAndSpacedHexBpm`, `ConfigValueParser_ToFileUri_StripsExtendedPathPrefix` 2건을 추가했습니다(총 48개).

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 48개 통과. **게임 실행은 하지 않았습니다.**

## [1.10.0] - 2026-12-26

### 추가 / 개선 (10회차 풀코스: 마이크로 인터랙션 강화)
- **키뷰어 탭 하이라이트 (`Features/HudMotion.cs`):** 키를 누른 첫 순간을 홀드 유지 단계(`KeySteps = 8`)보다 선명한 `TapSteps = 10`(흰빛 강조)으로 띄운 뒤 `TapSeconds = 0.05s` 동안 `KeySteps`로 가라앉힙니다. (`StepWhileHeld` 추가, `KeyMix` 확장, `KeyGlow.Step` 갱신)
- **판정바 평균 마커 선명도 (`Features/HudMotion.cs`, `Features/JudgmentBarFeature.cs`):** 최근 판정 오차의 흔들림(MAD) 기반 `OffsetTrend.Tightness`(0..1)를 추가해 평균 마커의 밝기에 은은하게 반영합니다(`0.72 + 0.28 * Tightness`). 틱 위치는 움직이지 않습니다.
- **명시적 초기화 (`Reset()`):** `OffsetTrend`·`SteadyGlow`·`KeyGlow`에 `Reset()` 메서드를 추가하고 `JudgmentBar.Reset()`·`KeyViewer.Reset()`에서 명시적으로 호출합니다.
- **방어 보강 (`Features/JudgmentBarFeature.cs`):** `RegisterHit`의 비유한(`NaN`/`Infinity`) 오차와 `RefreshJudgeRange`의 `Infinity` 판정 범위를 무시하도록 가드했습니다.
- **5개 레포 공통 `HudMotion.cs` 해시 일치:** `GRC2`·`STARTRAIL`과 `namespace` 외 바이트 단위 동일 구현.

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 46개 통과(신규 3개 추가).

## [1.9.0] - 2026-12-25

### 추가
- **정확한 판정이 이어질 때의 빛:** 가장 높은 판정이 이어질수록 판정바의 0ms 기준선 뒤가 은은하게 밝아집니다. 24개쯤 이어지면 가장 밝고, 빗나간 판정이 나면 바로 줄며, 1.5초 동안 판정이 없으면 서서히 사라집니다. 번쩍이지 않고, 기준선·판정 틱의 위치와 판정 자체는 그대로입니다. 판정바를 끄면 함께 꺼집니다.

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 43개 통과(1개 추가).
- 게임 안 자동 점검 `PASS`: 노트 183개, 시각 오차 최대 0.003ms, 놓친 노트 0개. 판정이 이어질 때 빛이 켜지고 쉬면 꺼지는 것을 화면으로 확인했습니다.

## [1.8.0] - 2026-12-25

### 추가
- **최근 판정 평균 표시:** 판정바 바깥쪽 가장자리의 작은 흰 표시가 최근 판정이 빠른 쪽인지 늦은 쪽인지를 부드럽게 따라갑니다. 판정이 4개 쌓이면 나타나고, 1.5초 동안 판정이 없으면 서서히 사라집니다. 어두운 테두리가 있어 밝은 배경에서도 보입니다. 판정 틱의 위치와 판정 자체는 그대로이고, 판정바를 끄면 함께 꺼집니다.
- **게임 안 자동 점검 (`tools/playtest`)**: 타이틀부터 결과 화면까지 스스로 넘어가며 시험 곡을 직접 칩니다(자동 재생이 아님). 게임이 쓴 노트 시각을 따로 계산한 값과 비교합니다. 소리는 나지 않고, Steam 클라우드 저장과 게임 서버 전송을 막습니다.

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 42개 통과(1개 추가).
- 시각을 아는 무작위 차트 430곡과 실제 채보 44곡에서 v1.7.0과 달라진 것 없음, 망가뜨린 차트 300곡에서 예외·멈춤 없음.
- **게임에서 확인**: `tools/playtest` 통과. 변박·변속·정지가 섞인 시험 곡의 노트 183개가 모두 계산한 시각에 나와 판정됐습니다(최대 오차 0.003ms). 화면 갈무리로 평균 표시와 v1.7.0의 판정바 반응을 확인했습니다. 손으로 친 키 입력과 키뷰어 반응은 확인하지 않았습니다.

## [1.7.1] - 2026-12-24

### 수정 / 개선 (10회차 풀코스 감사 — 리소스 누수·OOM·파서 키 검증·내성·문서)
- **프리뷰 `UnityWebRequest` 네이티브 누수 수정 (`MusicSelectFeature.ManagerMusicSelectHook`)**: Unity Mono의 `StopCoroutine`은 코루틴 내부 `using`/`finally`를 실행하지 않으므로, 곡 목록을 빠르게 이동할 때 진행 중인 프리뷰 요청이 `Dispose`되지 않던 문제를 막기 위해 `_activePreviewRequest` 추적 및 `CancelActivePreviewRequest()`를 추가했습니다(`AwakePostfix`/`PlayPreviewPrefix`/`finally`에서 해제).
- **비정상 롱노트 OOM 방지 (`CustomChartInjector`)**: 극단 `#STOP`·길이·`BPM`으로 인해 `HoldNote.FinishHoldNote`가 과도한 틱 배열을 할당하지 않도록 `MaxHoldTicks = 100000` 및 유한 실수 가드를 추가했습니다(초과 시 `Long`은 일반 노트 변환, `Open`은 건너뜀).
- **BMS 확장 키 검증 및 할당 정리 (`BmsParser.BmsTimeline`)**: `#BPMxx`/`#STOPxx` 정의 키가 base-36(`[0-9A-Za-z]`)인지 검사해 `#BPM:1 240`, `#STOP-1 192` 같은 오입력을 무시하도록 보강하고, `DefinitionTokenWidth`의 LINQ `.All()`을 무할당 루프로 교체했습니다.
- **업데이트 내성·예외 격리·로깅**:
  - `ModHelpers.SafeReflect.FieldRef`: `field.IsLiteral`(const) 필드를 `FieldRefAccess` 호출 전에 명시적으로 걸러 경고합니다.
  - `NoteVisualHooks.NoteSpeedChaosHook`: `notePreGenerateTime` `FieldInfo`를 캐시하고 `!IsLiteral && !IsInitOnly` 검사를 추가했습니다.
  - `AudioHooks.BGMPlayerHook`: `GetRunner().StartCoroutine(...)` 실패 시 `_isLoading`이 고착되지 않도록 `FinishLoading(version)` 복구를 추가하고, 불필요한 `$` 문자열 보간 1곳을 정리했습니다.
  - `CustomNoteSkinFeature.OnInitializePrefix`: `EnsureItem()` 호출을 예외 격리했습니다.
- **테스트 보강 (`sxtg2.LogicTests`)**: `ParseBmsFromText_IgnoresMalformedBpmAndStopKeys`, `ParseBmsFromText_IgnoresNegativeAndNonFiniteTimingValues`, `ConfigValueParser_ToFileUri_EncodesPlusAndUnicode` 3건을 추가했습니다(총 41개).
- **문서 동기화**: `AGENTS.md`, `README.md`, `docs/environment-and-architecture.md`, `docs/hooks-and-pipeline.md`의 버전(`v1.7.1`)·파일 수(C# 28개)·테스트 수(41개)·`MelonInfo` 표기를 최신화했습니다.

## [1.7.0] - 2026-12-24

### 추가 (판정바·키뷰어 반응)
- **판정바**: 판정이 난 순간 새 틱과 글자가 밝게 보였다가 0.12초 만에 제 색으로 돌아옵니다. 틱의 위치(오차)는 그대로입니다.
- **키뷰어**: 누르면 바로 켜지고, 떼면 바로 어두워진 뒤 남은 빛이 0.12초 동안 빠집니다. 연타에서 뗀 사이가 묻히지 않습니다.

### 수정
- **판정바 글자**: 오차가 정확히 0인 판정(자동 재생 등)이 `+0.0 ms (FAST)`로 보이던 것을 `0.0 ms`로 고쳤습니다. 소수점은 Windows 언어와 관계없이 마침표로 씁니다.

### 검증
- Release x64 빌드(경고 0), `sxtg2.LogicTests` 38개 통과(3개 추가).
- 시각을 아는 무작위 차트 400곡에서 기준 계산과 최대 0.015ms 차이, 깨진 차트 900곡에서 예외·멈춤 없음. **게임 실행은 하지 않았습니다.**

## [1.6.10] - 2026-12-23

### 수정 / 개선 (풀코스 5회차 — `%XX` URI 오독·`UnityWebRequest` 수명·문화권·콜론 구분 WAV 키)
- **`file://` URI `%XX` 오독 수정 (`ConfigValueParser.ToFileUri`)**: `AudioHooks.CreateRequest`와 `MusicSelectFeature.LoadAndPlayPreview`에서 쓰던 `new Uri(path).AbsoluteUri`는 경로 안의 `%41` 같은 조각을 이스케이프로 풀어 버려 없는 파일을 요청했습니다(STARGAZER Dead End 23 교차 확인). 드라이브(`C:`)·UNC 호스트를 보존하고 세그먼트마다 `Uri.EscapeDataString`으로 인코딩하도록 교체했습니다.
- **`UnityWebRequest` 누수·장기 점유 방지**: 요청 생성 중(`FileInfo` 등) 예외가 나면 `Dispose()`가 호출되지 않던 누수를 막고, `MusicSelectFeature.LoadAndPlayPreview`에서 `using (var request = created)` 블록을 `WaitForSeconds(clip.length)` 전에 닫아 프리뷰 재생 내내 네이티브 버퍼가 묶여 있지 않도록 고쳤습니다.
- **문화권 독립·파서 경계**: `SaveCustomKeyConfig.IO.RewriteConfigValues` 정규식에 `RegexOptions.CultureInvariant`를 추가하고, `ConfigValueParser.TryParseShapeSetting`의 `int.TryParse`에 `NumberStyles.Integer, CultureInfo.InvariantCulture`를 지정했습니다. `BmsParser.DetectNoteValueWidth`가 콜론(`:`)으로 구분된 3자리 `#WAV001:kick.wav`도 인식하도록 구분자에 `:`를 포함했습니다(`#WAVCMD`/`#WAVVOL`/`#WAVPAN` 방어 유지).
- **테스트**: `ConfigValueParser_ToFileUri_PreservesPercentSequences`, `ParseBmsFromText_DetectsThreeCharWavKeyWithColonSeparator` 추가(총 35개).

### 검증
- Release x64 빌드(VS MSBuild), `sxtg2.LogicTests` 35개 통과. **게임 실행은 하지 않았습니다.**

## [1.6.9] - 2026-12-23

### 수정 (풀코스 5회차 — 8개 모드 파서 대조)
- **차트 파서**: `#WAVCMD`·`#WAVVOL`·`#WAVPAN` 줄이 있는 2자리 차트를 3자리 차트로 잘못 읽어 노트가 거의 다 사라지던 문제를 고쳤습니다. 같은 무작위 차트를 다른 모드의 파서와 기준 계산에 함께 넣어 찾았습니다. 이 줄이 없는 차트의 결과는 그대로입니다.
- **테스트**: `ParseBmsFromText_WavCommandsDoNotWidenNoteValues`를 추가했습니다(총 33개).

### 검증
- Release x64 빌드, `sxtg2.LogicTests` 33개 통과. 무작위 차트(변속·변박·정지·3자리·겹친 줄 등 조합별 40~120개)의 노트 시각이 기준 계산과 0.02ms 안에서 일치, 실제 차트 30개는 v1.6.8과 결과가 같음. **게임 실행은 하지 않았습니다.**

## [1.6.8] - 2026-12-22

### 수정 / 개선 (풀코스 5회차 — 파서 퍼징·프레임 경로 점검)
- **차트 파서**: `BmsParser.ParseNoteData`가 시각이 무한대/NaN으로 넘친 노트(`#xxx02:1e38` 같은 극단적 마디 길이·BPM·STOP)를 건너뜁니다. 예전에는 그런 노트가 그대로 게임 노트 목록에 들어갔습니다. 정상 차트의 결과는 그대로입니다.
- **로그 폭주 방지**: `ModLog.WarningOnChange`를 추가해 매 프레임 불리는 경로(BGA 동기화, 키뷰어 입력·그리기, 판정바 그리기, 마라톤 배너)에서 같은 경고가 이어지면 처음 한 번만 남깁니다. 예전에는 같은 예외가 초당 60줄 이상 쌓일 수 있었습니다.
- **커스텀 마라톤**: 자동 진행의 결과창 상태 확인(`IsBackable`)도 예외 처리 안으로 옮겼습니다. 실패하면 한 번 남기고 마라톤을 끝냅니다.
- **문화권 독립**: 설정·키뷰어·`track.txt` 해석의 `StartsWith` 7곳을 `StringComparison.Ordinal`로 고정했습니다.
- **테스트**: `ParseBmsFromText_SkipsNotesWithOverflowedTime`을 추가했습니다(총 32개).

### 검증
- Release x64 빌드(`sxtg2.dll` v1.6.8.0), `sxtg2.LogicTests` 32개 통과, 무작위 차트 약 5만 개 퍼징에서 예외·비유한 시각 0건.
- 실제 게임 실행(2026-12-22): v1.6.8 로드, 패치 클래스 15개 적용(실패 0), 초기화·종료 로그에 오류 없음. **곡을 플레이하는 확인은 하지 않았습니다.**

## [1.6.7] - 2026-12-21

### 수정 / 개선 (풀코스 5회차 — 최소 침습 감사·내성·할당·로그·문서 동기화)
- **정확성·안전성 (1회차)**:
  - `CustomNoteSkinFeature`: `ConfirmWindow.RefreshItemInfo` 후처리에서 Unity 오브젝트(`InventoryItemObject`, `TextLocalizer`)에 C# `?.` 대신 명시적 `!= null` 검사를 사용해 파괴된 오브젝트 호출을 방지했습니다. `EnsureItem`/`OnInitializePostfix`의 검색 조건에도 null 방어를 추가했습니다.
  - `CustomMarathonFeature`: `Prepare()`/`Abort()`에서 `_advancedFromResult = 0`으로 초기화해 이전 실행의 결과창 인스턴스 ID가 남지 않도록 정리했습니다.
  - `MusicSelectFeature`: `ManagerMusicSelectHook.AwakePostfix`에 `__instance == null` 조기 반환 가드를 추가했습니다.
  - `AudioHooks.BGAPlayerHook`: `ResetReplacementFlag()`에서 `_bgaFilePath = null`도 함께 초기화합니다.
- **업데이트 내성 (2회차)**:
  - `ModHelpers.SafeReflect`: 필드 미발견·형식 불일치·델리게이트 바인딩 실패 시 조용히 `null`을 돌려주던 것을 경고 로그(`MelonLogger.Warning`)로 남기도록 보강했습니다(호출부마다 1회 캐싱).
  - `TrackInfoParser.ParseDifficulties`: `NumberStyles.Integer, CultureInfo.InvariantCulture`로 문화권 독립 정수 파싱을 적용했습니다.
- **병목·할당 최적화 (3회차)**:
  - `CustomNoteLoaders.ExtractNoteType`: `ToLowerInvariant()` 문자열 할당 대신 `IndexOf(..., StringComparison.OrdinalIgnoreCase)`로 교체했습니다.
  - `NoteVisualHooks`, `JudgmentBarFeature`, `AudioHooks`, `SaveCustomKeyConfig`: 핫 경로 및 재로드 경로의 `ModLog.Verbose($"...")` 호출을 `ModLog.Level == ModLogLevel.Verbose` 조건으로 감싸 기본 로그 레벨에서 불필요한 문자열 보간·`Summary()` 할당을 제거했습니다.
- **테스트·진단 로그 (4회차)**:
  - `NoteSpriteHook.Initialize()`: 실제 패치 방식과 어긋나던 오래된 로그(`자동 HarmonyPatch 적용 상태`)를 `SafePatcher 수동 패치 대상`으로 수정했습니다.
  - `sxtg2.LogicTests`: `BgaSyncMath` 음수/무한대 경계 및 `BmsParser` 빈 입력/미지원 채널 테스트 2건을 추가했습니다(총 31개).
- **문서 (5회차)**:
  - `AGENTS.md`, `README.md`, `docs/environment-and-architecture.md`, `docs/hooks-and-pipeline.md`의 버전·파일 수·테스트 수 표기를 `v1.6.7`(C# 26개, 테스트 31개) 기준으로 동기화했습니다.

### 검증
- Release x64 빌드 (`sxtg2.dll` v1.6.7.0) 및 `sxtg2.LogicTests` 31개 통과. **게임 실실행 확인은 하지 않았습니다.**

## [1.6.6] - 2026-12-19

### 수정 (리듬게임 풀코스 — BGA·판정바 감사)
- **판정바 싱크 보정 이중 차감 (`JudgmentBarFeature.JudgmentBar_TryJudgeShortNote_Patch`)**: 원본 `TryJudgeShortNote`는 첫 줄에서 인자 자체를 바꾸고(`judgeTime -= adjustSync / 1000f`), Harmony Postfix는 그 바뀐 값을 받습니다. v1.6.5 Postfix가 거기서 `adjustSync`를 한 번 더 빼, 게임 싱크 보정이 0이 아니면 판정바 틱·ms·등급 색이 보정값만큼 밀렸습니다. Prefix가 바뀌기 전 `judgeTime`을 `__state`로 넘겨 게임과 같은 식으로 계산합니다(HarmonyX 2.10 실험으로 Postfix가 바뀐 인자를 받는 것을 확인).
- **BGA 끝에서 매 프레임 재시작 방지 (`BGABGMSyncHook.CheckAndSync`, 새 `Helpers\BgaSyncMath.cs`)**: 루프가 아닌 영상이 BGM보다 짧으면 끝난 뒤 `isPlaying=false`가 되는데, 이것을 "멈춤"으로 보고 곡 끝까지 매 프레임 `time = BGM 시간`·`Play()`를 다시 불렀습니다. 이제 끝난 영상은 그대로 두고, 루프 영상은 BGM 시간을 영상 길이로 나눈 나머지와 비교해 한 바퀴마다 하드 탐색하지 않습니다(뮤즈대시2 이식본 `BgaSyncRules`에서 되가져옴).
- **문서**: `docs/hooks-and-pipeline.md`(4개 언어) 훅 표가 v1.6.5 변경(`FastSlowMeter` 올퍼펙트 제외, `TryJudgeShortNote` 직접 훅)을 반영하지 않던 것을 고치고, `docs/rationale-and-dead-ends.md`에 Postfix 인자 함정과 Unity 버전별 `VideoPlayer.url` 디코딩 차이(2020.3 디코딩 안 함 / 2022.3.62 디코딩함)를 적었습니다.

### 검증
- Release x64 빌드 경고 0 (`sxtg2.dll` v1.6.6.0), `sxtg2.LogicTests` 29개 통과(`BgaSyncMath` 3개 추가).
- 레거시 Mono 실게임을 창 없이 띄워 `SafePatcher` 패치 15개 적용·실패 0 확인(바뀐 Prefix/Postfix 서명이 실제 `TryJudgeShortNote`에 붙음). **판정바 위치(싱크 보정 ≠ 0)와 짧은 BGA 끝 동작은 플레이로 확인하지 않았습니다.**

## [1.6.5] - 2026-12-19

### 수정
- **판정바(`JudgmentBar`) ms 무반응 수정 (`JudgmentBarFeature.JudgmentBar_TryJudgeShortNote_Patch`)**: `FastSlowMeter.OnGetJudge` 훅은 해당 위젯이 꺼져 있거나 장착되지 않으면 호출되지 않는 문제가 있었습니다. `RG_PS_Judgement.TryJudgeShortNote(float judgeTime, Note _note)` Postfix로 교체해 위젯 상태와 무관하게 실제 오차와 판정 등급을 표시합니다.
- **올퍼펙트 모드 Fast/Slow 판정 등급 유지 (`JudgeAndScoreHooks.AllPerfectJudgeHook`)**: `targetTypes`에서 `FastSlowMeter`를 제외해 `AllPerfect=1`에서도 게임 기본 Fast/Slow(ms) 위젯이 원래 판정 등급을 받아 표시되도록 수정했습니다.

### 검증
- Release x64 빌드 성공 (`sxtg2.dll` v1.6.5.0), `sxtg2.LogicTests` 26개 통과, 레거시 Mono 실게임 판정바 틱·ms 표시 정상 동작 확인.

## [1.6.4] - 2026-12-19

### 수정
- **커스텀 BGA(시네마) 검은 화면 수정 (`AudioHooks.BGAPlayerHook`)**: Unity `2020.3.9f1`의 `WindowsMediaFoundation`이 `%20`·UTF-8로 퍼센트 인코딩된 `file:///` URI를 디코딩하지 않고 문자 그대로 열어 `received empty file`을 내던 문제를 수정했습니다. `VideoPlayer.url`에 `Path.GetFullPath(bgaFilePath)` 원본 경로를 넘기고 `source = VideoSource.Url`, `clip = null`을 먼저 지정합니다.
- **BGA 준비·동기화 가드 (`AudioHooks.BGAPlayerHook`, `BGABGMSyncHook`)**: `Prepare()` 호출 전 `videoPlayer.gameObject.SetActive(true)`를 보장하고, `CheckAndSync()`에서 `isPrepared`가 `false`일 때 매 프레임 `time`/`Play()`를 재호출하지 않도록 가드를 추가했습니다.
- **문서**: `docs/rationale-and-dead-ends.md`에 WMF `VideoPlayer.url` 주의사항을 기록했습니다.

### 검증
- Release x64 빌드 성공 (`sxtg2.dll` v1.6.4.0), `sxtg2.LogicTests` 26개 통과, 레거시 Mono 실게임 BGA(시네마) 정상 재생 확인(`유령열차`, `MARENOIA`).

## [1.6.3] - 2026-12-18

### 수정 / 개선 (풀코스 6회차 — Assembly-CSharp 전수 대조·취약 훅 보강)
- **실제 게임 `Assembly-CSharp.dll` 대조 검증**: Harmony 패치 대상 타입·메서드·필드 전체가 레거시 Mono 빌드(`ManagerPlay`, `TrackData`, `RhythmGame.NoteGenerator`, `RhythmGame.RG_NoteObject`, `RhythmGame.Play.RG_PS_Judgement`, `ManagerMusicSelect`, `ManagerResult`, `Setter_NoteSkin`, `InventoryPopup`, `InventoryItemInfo`, `CSVParser`, `ConfirmWindow`, `UserAccountModule`, `Util`, `EJudges`, `RectMask2D.Canvas`)와 일치함을 확인했습니다.
- **프리뷰·트랙 ID null 가드 (`MusicSelectFeature`)**: `ManagerMusicSelectHook.PlayPreviewPrefix`에서 `___previewSource`, `___bgmSource`, `__instance` null 가드를 추가해 씬 전환 직후 `NullReferenceException`을 방지했습니다. `BuildStableCustomId`의 `Path.GetDirectoryName` 반환값에도 null 폴백을 추가했습니다.
- **마라톤 준비 null 가드 (`CustomMarathonFeature`)**: `CustomMarathon.Prepare`에 `musicSelect` 및 `musicSelect.trackDatas` null 가드를 추가했습니다.
- **레인 커버 null 가드 (`LaneCoverHook`)**: `CalculatePositionPostfix`의 `__instance` null 가드와 `TryComputeClip`의 `maskCanvas.rootCanvas` null 가드를 추가해 `LaneCoverHook.Debug`와 일관된 방어 수준으로 맞췄습니다.
- **인벤토리 썸네일 null 가드 (`CustomNoteSkinFeature`)**: `GetThumbnailSpritePrefix`에 `__instance` null 가드를 추가했습니다.

### 검증
- Release x64 빌드 성공 (`sxtg2.dll` v1.6.3.0), `sxtg2.LogicTests` 26개 통과. **게임 실행 확인은 하지 않았습니다.**

## [1.6.2] - 2026-12-17

### 수정 / 개선 (풀코스 1회차)
- **BGM 로드 고착 방지 (`AudioHooks.BGMPlayerHook`)**: 요청 URL 생성을 `CreateRequest`의 try 안으로 옮기고 전송·후처리를 try/finally로 감싸, 경로 오류로 코루틴이 터져도 `_isLoading`이 풀리게 했습니다(남으면 `CheckBGMStart`가 BGM 시작을 영원히 보류).
- **프리뷰 실패 시 메뉴 BGM 복구 (`ManagerMusicSelectHook`)**: 프리뷰 요청 생성이 실패하면 이미 멈춘 메뉴 BGM을 되살립니다.
- **앨범별 예외 격리 (`TrackDataAnalyzer`)**: 앨범 폴더 하나의 접근 오류가 나머지 커스텀 곡 추가를 중단시키지 않도록 BMS 탐색을 폴더별 try 안으로 옮겼습니다.
- **패치 대상 중복 제거 (`FastSlowMeter_OnGetJudge_Patch`, `AllPerfectJudgeHook`)**: 짧은 타입 이름·상속 메서드로 같은 메서드가 두 번 잡혀 히트 하나가 판정바에 두 번 쌓이던 문제를 `HashSet`으로 막았습니다.
- **버전 가드 (`Main.LogRuntimeVersion`)**: 시작 시 게임·Unity 버전을 로그에 남기고 Unity가 `2020.3.9f1`이 아니면 경고합니다. `notePreGenerateTime`은 형식(float) 검사 후에만 조정합니다.
- **문화권 독립 (`TrackInfoParser`)**: 곡 정보 키 비교를 `ToLowerInvariant`로 바꿨습니다.
- **문서**: `docs/hooks-and-pipeline.md`, `docs/rationale-and-dead-ends.md`, `AGENTS.md` 인수인계 6대 항목 요약을 현행화했습니다.

### 수정 / 개선 (풀코스 2회차)
- **배치 파일 이식성 (`build.bat`, `build-release.bat`, `.gitattributes`)**: 빌드한 DLL 경로를 하드코딩된 `H:\source\repos\sxtg2` 대신 스크립트 위치로 잡습니다. `.gitattributes`로 배치 파일을 항상 CRLF로 체크아웃합니다.
- **판정 등급 이름 해석 (`AllPerfectJudgeHook`, `FastSlowMeter_OnGetJudge_Patch`)**: `EJudges`를 순서(0번)가 아니라 이름(`BLUESTAR` 등)으로 찾고, 모르는 이름만 순서 값으로 폴백합니다.
- **마라톤 자동 진행 가드 (`CustomMarathon.Update`)**: 매 프레임 경로에서 결과창 이동이 실패하면 한 번만 기록하고 마라톤을 끝냅니다.
- **BMS 캐시 (`BmsParser.ParseBmsFileWithStatistics`)**: 파일 정보 조회를 한 번으로 줄이고 캐시 키에 크기를 더해 같은 시각 해상도 안의 수정도 다시 읽습니다.
- **문서**: `CURRENT_STATUS.md` 머리말, 빌드 스크립트 경로 설명 현행화.

### 수정 / 개선 (풀코스 3회차)
- **BMS 파일 I/O 예외 격리 및 캐시 상한 (`BmsParser`)**: `ParseBmsFileWithStatistics` 전체를 `try/catch`로 감싸 잘못된 경로나 잠긴 파일에서도 예외 대신 `null`을 반환하도록 보강하고, 캐시 상한(64개)과 `static readonly` 구분자 배열로 메모리·할당을 절감했습니다.
- **원자적 저장 잔여 파일 정리 (`AtomicFile.WriteAllText`)**: 설정 저장 중 예외가 발생해도 `.tmp` 임시 파일이 남지 않도록 `finally` 정리 로직을 추가했습니다.
- **설정·트랙 정보 파싱 정리 (`SaveCustomKeyConfig`, `TrackInfoParser`)**: `RewriteConfigValues`의 `$` 치환 이스케이프, `static readonly` 구분자 배열, 불필요한 `.ToArray()` 제거, `.txt` 폴백 정렬로 결정론적 동작을 확보했습니다.
- **스프라이트·자켓 리소스 최적화 (`CustomNoteSpriteLoader`, `ThumbnailLoader`)**: 재초기화 시 기존 `Sprite`/`Texture2D`를 명시적으로 파괴해 네이티브 누수를 막고, 자켓 텍스처의 미사용 mipmap 생성을 꺼서 VRAM 사용을 줄였습니다.
- **차트 주입 null 가드 (`CustomChartInjector`)**: `SXGTData.laneData`, `unfinished`, `bpm`, 개별 레인 리스트에 null 가드를 추가했습니다.
- **로직 테스트 보강 (`sxtg2.LogicTests`)**: BMS 길이 변경 캐시 무효화, 잘못된 경로 `null` 반환, `AtomicFile` 생성/덮어쓰기 및 `.tmp` 잔여 없음 검증 3건 추가(총 26개).

### 수정 / 개선 (풀코스 4회차)
- **커스텀 BGM `AudioClip` 네이티브 누수 방지 (`AudioHooks.BGMPlayerHook`)**: 교체·씬 이탈 시 직전에 로드한 커스텀 `AudioClip`을 해제하고, 씬 이탈 직후 완료된 요청의 클립도 즉시 파괴하도록 보강했습니다. BGA/BGM 폴백 파일 탐색은 대소문자 무시 정렬로 결정론화했습니다.
- **씬 전환 예외 격리 및 미디어 상태 정리 (`Main.UpdatePlaySceneState`)**: 씬 전환 콜백 전체를 `try/catch`로 감싸 다른 `activeSceneChanged` 구독자가 끊기지 않게 보호하고, 플레이 씬 이탈 시 BGA/BGM 교체 플래그와 참조를 즉시 해제합니다.
- **게임플레이·트랙 미디어 훅 null 가드 (`GameplayHooks`)**: `UserAccountModule.Instance.userData`, `defaultBGAcanvas`, `CustomTrackData.ResourceDonor`에 null 가드를 추가했습니다.
- **레인 커버·노트 시각 훅 안전성 (`LaneCoverHook`, `NoteVisualHooks`)**: 씬 전환 시 `_debugCanvas` 참조 정리, `Apply`의 Unity 오브젝트 파괴 가드, `DrawDebug`의 OnGUI 예외 격리, `NoteSwayDampingTime`/`NoteSpeedChaosMin` 0 나눗셈 방어를 추가했습니다.

### 수정 / 개선 (풀코스 5회차)
- **곡 선택 프리뷰 `AudioClip` 네이티브 누수 방지 (`MusicSelectFeature`)**: 커스텀 곡을 스크롤할 때마다 누적되던 이전 프리뷰 `AudioClip`을 해제하도록 수정하고, 대용량/`.wav` 프리뷰에 스트리밍 옵션을 적용했습니다. 앨범 내 BMS 탐색도 대소문자 무시 정렬로 결정론화했습니다.
- **기능별 방어 가드 (`CustomMarathonFeature`, `CustomNoteSkinFeature`, `JudgmentBarFeature`)**: `RG_SceneManager.Instance`, 인벤토리 `ListViewer`, `SaveUserData` 인스턴스의 null 가드와 `JudgmentBar`의 `HitHistory` 상한(512)·`maxMsRange` 0 나눗셈 방어를 추가했습니다.
- **버전 및 문서 동기화**: `Main.cs`, `AssemblyInfo.cs`, `README.md`, `AGENTS.md`, `docs/`, `CURRENT_STATUS.md`를 `v1.6.2`·로직 테스트 26개 기준으로 일괄 현행화했습니다.

### 검증
- Release x64 빌드 경고 0, 로직 테스트 26개 통과, `CsOutlineGenerator` Release 빌드 경고 0. **게임 실행 확인은 하지 않았습니다.**

## [1.6.1] - 2026-12-17

### 수정 / 개선
- **설정 파싱 안정화 (`SaveCustomKeyConfig.Parsing`)**: `ParseFloatSetting`에서 `NaN`/`Infinity`가 범위 검사를 통과하던 문제를 차단하고, `ParseColorSetting`의 쉼표 구분 RGBA 파싱을 예외 기반 `float.Parse`에서 `float.TryParse` + `Mathf.Clamp01`로 개선했습니다.
- **오디오·마라톤 씬 전환 안전성 (`MusicSelectFeature`, `AudioHooks`, `CustomMarathonFeature`)**: 곡 선택 미리듣기 코루틴 대기 후 `previewSource` null 가드를 추가하고 중복 `GetAudioType` 헬퍼를 `BGMPlayerHook.GetAudioType`으로 통합했습니다. 마라톤 중단/다음 곡 이동 시 `_result` 참조를 즉시 정리하도록 보강했습니다.
- **UTF-8 명시 및 핫스팟 할당 절감 (`BmsParser`, `TrackInfoParser`, `JudgmentBarFeature`)**: BMS/트랙 정보 파일 읽기에 `Encoding.UTF8`을 명시하고, BMS 노트 토큰 0 판별(`IsAllZeros`)에서 LINQ 할당을 제거했습니다. `JudgmentBar.DrawJudgmentBar`에서 프레임당 캐시된 `now`를 재사용하고 텍스처 생성 시 `Color32`를 직접 쓰도록 개선했습니다.
- **버전 및 문서 동기화**: `AssemblyInfo.cs` 어셈블리 버전을 `1.6.1.0`으로 동기화하고 `README.md`·`AGENTS.md`·`docs/environment-and-architecture.md`의 파일 수(C# 25개)·테스트 수(23개)를 현행화했습니다.

### 검증
- Release x64 빌드, 로직 테스트 23개 통과. **게임 실행 확인은 하지 않았습니다.**

## [1.6.0] - 2026-12-17

### 추가 / 개선
- **STOP·3자리 BPM 지원 (`BmsParser.BmsTimeline`)**: `#STOPxx` / `#mmm09` 정지 구간, 3글자 `#BPMxxx` 정의를 지원합니다. 변속·변박·STOP이 없는 곡은 기존 고정 공식 `(마디 + 분수) × 240 / BPM`을 그대로 씁니다.
- **소스 분할**: 600줄을 넘던 `GameplayHooks`·`ModHelpers`를 파일 8개로 나눴습니다(동작 변경 없음, 패치 클래스 목록 동일).

### 수정
- 3글자 STOP/BPM 키를 쓰는 곡에서 데이터 길이가 6의 배수이면 2글자로 잘라 정지·변속이 사라지던 문제를 고쳤습니다.
- `#TITLE Vol.11: 0101`처럼 헤더 끝 두 글자가 채널 번호로 읽혀 유령 노트가 생기던 문제를 고쳤습니다. 데이터 줄은 `#mmmcc:` 꼴만 받습니다.

### 검증
- Release x64 빌드, 로직 테스트 23개 통과. **게임 실행 확인은 하지 않았습니다.**

## [1.5.0] - 2026-11-30

### 추가 / 개선
- **패치 격리 (`SafePatcher`)**: `[assembly: HarmonyDontPatchAll]`과 클래스별 격리 패치를 적용해 한 훅 클래스가 실패해도 나머지 모드가 계속 동작하도록 개선.
- **BMS 변속·변박 지원 (`BmsParser.BmsTimeline`)**:
  - 마디 길이(`#mmm02`), 16진 BPM(`#mmm03`), 확장 BPM(`#mmm08` + `#BPMxx`) 지원.
  - 2-패스 빌드로 `#mmm08` 뒤에 정의된 `#BPMxx`도 정상 해석.
  - 데이터 공백 `Trim()`, 동일 박자 변속의 결정론적 파일 순서 유지, 최소 BPM 하한(`>= 1f`) 클램핑으로 `FinishHoldNote` OOM 방지, 누적 시간표 + `Array.BinarySearch` `O(log B)` 조회.
- **미완성 홀드 노트 다운그레이드 (`CustomChartInjector`)**: 짝이 맞지 않는 롱노트(`Length <= 0f`)를 미완성 `HoldNote` 대신 일반 `ShortNote`로 변환해 `RG_PS_Judgement.CheckHoldTick`의 `NullReferenceException` 반복을 방지(미완성 `Open` 노트는 건너뜀).
- **오버레이 및 씬 판별 개선 (`Main`, `JudgmentBarFeature`)**:
  - `IsPlayScene` 판별에서 `PlayLoading` 씬을 제외.
  - `ManagerPlay.Instance.isOnPause`가 true일 때 판정바와 키뷰어를 숨김.
  - 씬 전환 시 `JudgmentBar.Reset()` 호출, `RefreshJudgeRange()`를 매 프레임 `OnUpdate`에서 곡 시작(`FetchBMSToModules`) 및 씬 로드 시점으로 이동.
  - `FastSlowMeter_OnGetJudge_Patch.TargetMethods`에 `BindingFlags.DeclaredOnly`를 추가해 히트 1회당 중복 등록 제거.
  - `CapsuleTexCache` / `TriangleTexCache` 비우기 전 기존 `Texture2D` `Destroy` 처리.
- **성능·안정성·보안 개선 (`GameplayHooks`, `CustomMarathonFeature`, `AudioHooks`, `ModHelpers`)**:
  - `NoteSwayHook` 감쇠로 `amplitude <= 0f`가 될 때 루트 x 좌표를 `BaseX`로 복원.
  - `ResultSaveBlockHook`이 `CustomPlayState` 외에 `ManagerResult.trackData`도 함께 검사해 재시도/씬 전환 상태 드리프트 방지.
  - `LaneCoverHook`의 `ClipResult`/`LaneDistances`를 `readonly struct`로 전환해 프레임당 힙 할당 제거, `SaveCustomKeyConfig.LaneCover`를 설정 로드 시 캐시.
  - `AutoPlayHook`이 `judgeInputEnabled`·`initialized` 조기 반환 상태와 맞춰 오토 오판정 방지 및 `numLanes`/`noteJudgeCursor` 필드 접근 최적화.
  - 주요 `AccessTools.FieldRefAccess`/`MethodDelegate` 바인딩을 지연·예외 안전(`SafeReflect`) 방식으로 전환해 필드명 변경 시 `TypeInitializationException` 전파 차단.
  - `CustomMarathon.StartTrack`에서 `userData.lastSelectedSongIndex`에 `CUSTOM_<hash>`를 쓰지 않도록 제거, `UpcomingAfter` LINQ 할당 제거, 씬 전환 람다 null/`try-catch` 가드 추가.
  - 로컬 미디어 URL 생성을 `new Uri(Path.GetFullPath(...)).AbsoluteUri`로 통일, `CustomNoteSpriteLoader`의 `LoadImage` 실패 시 텍스처 `Destroy`, 2026-08-03 시이(Shii) 진단 훅 4종 제거.
  - `ModLog._logLevelEntry`를 `MelonPreferences_Entry<int>`로 변경해 로그당 박싱 제거, 미사용 `CorrelationStack`/`BeginCorrelation` 등 데드 코드 제거.
  - `JudgmentBarShape` 유효 범위(`0..2`, `-1` 거부) 검증 분리, `SetCustomNotesFromInventory` 원자적 파일 쓰기(`AtomicFile`), `RewriteConfigValues` 파일 존재 가드 추가.
- **빌드 & 저장소 정리**:
  - `sxtg2-mod/sxtg2.csproj`에 `$(GamePath)` 기본값 지원 추가, `build.bat` / `build-release.bat`를 `/p:Platform=x64`로 수정해 Release 최적화가 실제 적용되도록 수정.
  - 불필요 추적 파일(`list_managed_games.txt`, `clean.bat`, `release/`, `tools/merge_partial_classes.py`) 제거, `sxtg2.LogicTests` 회귀 테스트 21종으로 확장.

## [1.4.0] - 2026-10-12

### 추가 / 개선
- **인벤토리 커스텀 노트 스킨 (`CustomNoteSkinFeature`)**: `CustomNotes` 폴더에 PNG가 있을 때 인벤토리 노트 스킨 목록 끝에 "커스텀 노트" 항목 추가(`userData.noteSkin`에는 바탕 스킨 `Default` 유지, 선택 상태는 `config.txt`의 `CustomNotes`로 저장, `Thumbnail.png`·다국어 이름·미리보기 노트·확인창 표시 지원).
- **페이드 인 / 페이드 아웃 (`LaneCoverBand`, `LaneCoverHook`)**: 서든/히든과 별도로 `FadeIn`/`FadeInStart`/`FadeInLength`, `FadeOut`/`FadeOutStart`/`FadeOutLength` 옵션 추가(`RectMask2D.softness` 연동, 시작 시 자동 비활성화).
- **설정 파일 구역화 (`SaveCustomKeyConfig`)**: `SaveCustomKey/config.txt`를 10개 카테고리 구역 형식으로 재구성하고 단일 `Sections` 테이블 기반으로 통합, 구형 설정 자동 변환 및 `config.txt.bak` 백업 생성.
- **테스트**: `sxtg2.LogicTests` 12개 통과.
