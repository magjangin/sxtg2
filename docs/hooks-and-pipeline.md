[한국어](hooks-and-pipeline.md) · [English](../docs-en/hooks-and-pipeline.md) · [日本語](../docs-ja/hooks-and-pipeline.md) · [简体中文](../docs-zh-CN/hooks-and-pipeline.md)

# sxtg2 핵심 훅 시그니처 및 주입 파이프라인

> 기준 버전: `v1.11.3` (2027-01-02, Sixtar Gate STARTRAIL 레거시 Mono, Unity `2020.3.9f1`).

## 1. MelonLoader 특성

- `[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]`
- `[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.11.3", "화영왕")]`
- `[assembly: HarmonyDontPatchAll]` (`SafePatcher.PatchAll`이 `[HarmonyPatch]` 클래스를 하나씩 적용, 실패한 클래스만 빠짐)

## 2. 시작 순서 (`Main.OnInitializeMelon`)

1. `LogRuntimeVersion` — 게임/Unity 버전 로그, Unity가 `2020.3.9f1`이 아니면 경고(버전 가드)
2. `ModLog.RegisterPreferences` → `SaveCustomKeyConfig.Initialize`(config.txt 로드·정리, 서든/히든·페이드 0으로 초기화) → `hwa\` 폴더 생성 → `NoteSpriteHook.Initialize`(CustomNotes PNG 로드)
3. `SafePatcher.PatchAll`
4. `SceneManager.activeSceneChanged` 구독 → 플레이 씬 진입마다 설정 재로드·오버레이 상태 리셋

## 3. Harmony 패치 대상

| 대상 클래스 | 메서드 및 패치 종류 | 패치 클래스(파일) | 역할 |
| --- | --- | --- | --- |
| `ManagerPlay` | `FetchBMSToModules` (Prefix / Postfix) | `ManagerPlayHook` (`GameplayHooks.cs`) | Prefix: 커스텀 차트·BGM/BGA 주입 / Postfix: 판정 범위 갱신 |
| `ManagerPlay` | `CheckBGMStart` (Prefix) | `ManagerPlayHook` | 커스텀 BGM 로드 중이면 시작 보류 |
| `ManagerPlay` | `CheckGameFinished(float)` (Prefix) | `AutoPlayHook` (`JudgeAndScoreHooks.cs`) | `CurrentTimeSeconds` 추적 |
| `TrackData` | `GetJacketSprite()`, `GetThumbSprite`, `GetAudioClip()`, `GetLoadingAnimation`, `GetSixtarPatternDirectory`(2개 오버로드) (Prefix) | `TrackDataMediaHook` (`GameplayHooks.cs`) | 커스텀 자켓·리소스 기증 트랙 위임 |
| `NoteGenerator` | `Generate` (Postfix) | `NoteSpriteHook`, `LaneCoverHook` | 커스텀 노트 스킨 / 레인 가림 마스크 |
| `NoteGenerator` | `Start` (Postfix) | `NoteSpeedChaosHook` (`NoteVisualHooks.cs`) | `notePreGenerateTime` 연장(형식 검사 후) |
| `RG_NoteObject` | `CalculatePosition` (Postfix) | `NoteSwayHook`, `NoteSpeedChaosHook`, `LaneCoverHook` | 흔들림·속도 카오스·가림 경계 갱신 |
| `RG_NoteObject` | `SetTiming` (Postfix) | `CustomNoteSkin` | 인벤토리 미리보기 노트 스킨 |
| `RG_PS_Judgement` | `Update` (Postfix) | `AutoPlayHook` | 오토플레이 |
| `RG_PS_Judgement` | `Update`, `CalculateJudgeScore(float)` (Transpiler) | `JudgeScoreMaxHook` | 만점 상수 → `MaxScore` |
| `RG_PS_Judgement`, `JudgeCounter`, `JudgeTextViewer`, `RedStarCounter` | `JudgeAction`, `JudgeDivergence`, `TryJudgeShortNote`, `AddJudge`, `OnGetJudge` (첫 인자 `EJudges`, Prefix) | `AllPerfectJudgeHook` | 점수·판정 문구·카운터를 BLUESTAR로 강제(중복 대상 제거). `FastSlowMeter`는 v1.6.5부터 제외해 Fast/Slow(ms) 위젯은 실제 등급을 받는다 |
| `RG_PS_Judgement` | `TryJudgeShortNote(float, Note)` (Prefix `__state` + Postfix) | `JudgmentBar_TryJudgeShortNote_Patch` (`JudgmentBarFeature.cs`) | 판정바 히트 기록(위젯 장착 여부·`AllPerfect`와 무관하게 실제 오차·등급). Prefix가 원본이 `adjustSync`를 빼기 전 `judgeTime`을 넘긴다(v1.6.6) |
| `ManagerMusicSelect` | `Awake` (Postfix) | `ManagerMusicSelectHook`, `CustomMarathonMusicSelectHook` | 커스텀 트랙 주입·`CustomPlayState` 초기화 / 마라톤 중단 |
| `ManagerMusicSelect` | `PlayPreview` (Prefix) | `ManagerMusicSelectHook` | 커스텀 곡 미리듣기 |
| `ManagerMusicSelect` | `MoveToPlayLoadingScene` (Prefix) | `CustomMarathonMusicSelectHook` | 마라톤 준비 |
| `ManagerResult` | `Start` (Postfix), `BackToMusicSelect` (Prefix), `GetKeyMap` (Postfix) | `CustomMarathonResultHook` | 마라톤 결과 등록 / 다음 곡 / Esc 중단 |
| `ManagerResult` | `PostRequestPlayResult`, `ComparePlayResultHighScore` (Prefix) | `ResultSaveBlockHook` | 커스텀 곡·치트 랭킹 저장 차단 |
| `Setter_NoteSkin`, `InventoryPopup.RefreshNoteGenerate(string)`, `InventoryItemInfo.GetThumbnailSprite`, `CSVParser.GetLocalizedString`, `ConfirmWindow.RefreshItemInfo`, `UserAccountModule.SaveUserData`, `Util.GetNoteSkinDir` | 각 Prefix/Postfix/Finalizer | `CustomNoteSkin` | 인벤토리 커스텀 노트 스킨 UI·선택·저장 안전장치 |

## 4. 커스텀 곡 주입 파이프라인

1. 곡 선택 `Awake` → `TrackDataAnalyzer.InjectCustomTracks`: `hwa\`와 하위 앨범 폴더마다(폴더별 예외 격리) 첫 `*.bms/*.bme/*.bml`과 곡 정보 txt를 읽어 `CustomTrackData`(ID `CUSTOM_<FNV-1a 64>`)를 목록에 추가
2. 곡 시작 → `ManagerPlay.FetchBMSToModules` Prefix: `BmsParser.ParseBmsFileWithStatistics`(마지막 수정 시각 캐시) → `CustomChartInjector.InjectBmsNotesToLaneData`로 `laneData` 교체 → BGM(`UnityWebRequest` 코루틴)·BGA(`VideoPlayer.url`) 교체
3. `CheckBGMStart` Prefix가 BGM 로드가 끝날 때까지 시작을 보류, `OnUpdate`의 `BGABGMSyncHook`가 BGA를 BGM 시간에 맞춤(`isPrepared` 확인, 루프 영상은 길이로 나눈 나머지, 루프가 아닌 영상이 BGM보다 짧으면 끝난 뒤 그대로 둠 — `Helpers\BgaSyncMath.cs`)
4. 결과 화면: `ResultSaveBlockHook`가 서버 전송·하이스코어 저장 차단, 마라톤이면 다음 곡으로

## 5. 모드 소스 파일 (`sxtg2-mod/`, C# 46개)

- **진입점·패치 관리:** `Main\Main.cs`, `Main\SafePatcher.cs`
- **훅:** `Hooks\GameplayHooks.cs`, `Hooks\AudioHooks.cs`, `Hooks\AudioFileResolvers.cs`, `Hooks\JudgeAndScoreHooks.cs`, `Hooks\NoteVisualHooks.cs`, `Hooks\LaneCoverHook.cs`, `Hooks\LaneCoverHook.Debug.cs`
- **기능 모듈:** `Features\MusicSelectFeature.cs`, `Features\SmokeTest.cs`(`SmokeTest=1`일 때만 훅 4개를 직접 붙임), `Features\JudgmentBarFeature.cs`(`.Rendering`), `Features\JudgmentLabel.cs`, `Features\HudMotion.cs`, `Features\CustomMarathonFeature.cs`(`.Overlay`), `Features\CustomNoteSkinFeature.cs`, `Features\KeyViewerFeature.cs`
- **헬퍼:** `Helpers\ModHelpers.cs`, `Helpers\ModLog.cs`, `Helpers\ThumbnailLoader.cs`, `Helpers\AtomicFile.cs`, `Helpers\BgaSyncMath.cs`, `Helpers\ColorParser.cs`, `Helpers\ConfigFileText.cs`, `Helpers\ConfigValueParser.cs`, `Helpers\CustomTrackRules.cs`, `Helpers\KeyLabelFormatter.cs`, `Helpers\LaneCoverBand.cs`, `Helpers\SaveCustomKeyConfig.cs`, `Helpers\SaveCustomKeyConfig.IO.cs`, `Helpers\SaveCustomKeyConfig.Parsing.cs`, `Helpers\SharedFile.cs`
- **로더:** `Loaders\BmsParser.cs`(`.Notes`·`.Timeline`·`.Timeline.Build`), `Loaders\BmsControlFlow.cs`, `Loaders\CustomNoteLoaders.cs`, `Loaders\CustomNoteRules.cs`, `Loaders\LegacyTextDecoder.cs`, `Loaders\TrackInfoParser.cs`
- **프로세서·모델·메타:** `Processors\CustomChartInjector.cs`, `Models\CustomTrackData.cs`, `Properties\AssemblyInfo.cs`
- 로직 테스트(`sxtg2.LogicTests`)는 `BmsParser.cs`, `BmsControlFlow.cs`, `CustomNoteRules.cs`, `LegacyTextDecoder.cs`, `TrackInfoParser.cs`, `LaneCoverBand.cs`, `HudMotion.cs`, `JudgmentLabel.cs`, `AtomicFile.cs`, `ConfigFileText.cs`, `ConfigValueParser.cs`, `ColorParser.cs`, `CustomTrackRules.cs`, `KeyLabelFormatter.cs`, `BgaSyncMath.cs`, `SharedFile.cs`를 그대로 링크해 검사한다.
