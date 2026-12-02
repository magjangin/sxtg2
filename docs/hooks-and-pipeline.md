# sxtg2 핵심 훅 시그니처 및 주입 파이프라인

> 기준 버전: `v1.5.0` (2026-11-30, Sixtar Gate STARTRAIL 레거시 Mono).

## 1. MelonLoader 특성

- `[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]`
- `[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.5.0", "화영왕")]`
- `[assembly: HarmonyDontPatchAll]` (`SafePatcher.PatchAll`이 패치 클래스를 개별 적용)

## 2. Harmony 패치 대상 (v1.5.0 기준)

| 대상 클래스 | 메서드 및 패치 종류 | 역할 |
| --- | --- | --- |
| `ManagerPlay` | `FetchBMSToModules` (Prefix / Postfix) | Prefix: 커스텀 차트·BGM/BGA 주입 / Postfix: 판정 범위 갱신 |
| `ManagerPlay` | `CheckBGMStart` (Prefix) | BGM 시작 제어 |
| `ManagerPlay` | `CheckGameFinished` (Prefix) | `CurrentTimeSeconds` 추적 |
| `NoteGenerator` | `Generate` (Postfix) | 커스텀 노트 스킨 / 레인 가림 |
| `NoteGenerator` | `Start` (Postfix) | `notePreGenerateTime` 연장 |
| `RG_NoteObject` | `CalculatePosition` (Postfix) | `NoteSwayHook`, `LaneCoverHook`, `NoteSpeedChaosHook` |
| `RG_NoteObject` | `SetTiming` (Postfix) | 인벤토리 미리보기 스킨 |
| `RG_PS_Judgement` | `Update` (Postfix / Transpiler) | Postfix: 오토플레이 / Transpiler: `JudgeScoreMaxHook` |
| `RG_PS_Judgement` | `CalculateJudgeScore(float)` (Transpiler) | `JudgeScoreMaxHook` |
| `RG_PS_Judgement` | `JudgeAction`, `JudgeDivergence`, `TryJudgeShortNote`, `AddJudge`, `OnGetJudge` | AllPerfect |
| `FastSlowMeter` | `OnGetJudge(EJudges, float)` (`BindingFlags.DeclaredOnly`) | `FastSlowMeter_OnGetJudge_Patch` |
| `ManagerMusicSelect` | `Awake` (Postfix) | 커스텀 트랙 주입 + `CustomPlayState` 초기화 + 마라톤 중단 |
| `ManagerMusicSelect` | `PlayPreview` (Prefix) | 커스텀 곡 미리듣기 |
| `ManagerMusicSelect` | `MoveToPlayLoadingScene` (Prefix) | 마라톤 준비 |
| `ManagerResult` | `Start` (Postfix) | 마라톤 결과 등록 |
| `ManagerResult` | `BackToMusicSelect` (Prefix) | 다음 마라톤 곡 |
| `ManagerResult` | `PostRequestPlayResult`, `ComparePlayResultHighScore` (Prefix) | 커스텀 곡 및 치트 랭킹 저장 차단 |
| `TrackData` | `GetJacketSprite`, `GetThumbSprite`, `GetAudioClip`, `GetLoadingAnimation`, `GetSixtarPatternDirectory` | 커스텀 에셋(자켓/썸네일/오디오/BGA/패턴) 오버라이드 |
| `Setter_NoteSkin`, `InventoryPopup`, `InventoryItemInfo`, `CSVParser.GetLocalizedString`, `ConfirmWindow.RefreshItemInfo` | (`CustomNoteSkinFeature`) | 인벤토리 커스텀 노트 스킨 UI·선택·미리보기 처리 |

## 3. 모드 소스 파일 (`sxtg2-mod/`, C# 18개)

- **진입점 및 패치 관리:** `Main\Main.cs`, `Main\SafePatcher.cs`
- **훅:** `Hooks\GameplayHooks.cs`, `Hooks\AudioHooks.cs`
- **기능 모듈:** `Features\MusicSelectFeature.cs`, `Features\JudgmentBarFeature.cs`, `Features\CustomMarathonFeature.cs`, `Features\CustomNoteSkinFeature.cs`, `Features\KeyViewerFeature.cs`
- **헬퍼:** `Helpers\ModHelpers.cs`, `Helpers\ConfigValueParser.cs`, `Helpers\LaneCoverBand.cs`
- **로더:** `Loaders\BmsParser.cs`, `Loaders\TrackInfoParser.cs`, `Loaders\CustomNoteLoaders.cs`
- **프로세서·모델·메타:** `Processors\CustomChartInjector.cs`, `Models\CustomTrackData.cs`, `Properties\AssemblyInfo.cs`
