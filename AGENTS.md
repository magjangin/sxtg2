# sxtg2 (AGENTS.md)

Sixtar Gate STARTRAIL **레거시 Mono 빌드**(Unity `2020.3.9f1` x64, MelonLoader `0.7.5 (net6)`) 전용 커스텀 차트·스킨·오버레이 모드(`v1.11.1`, 2027-01-02).
2026-11-06 IL2CPP 전환 이후 현행 후속 저장소는 **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**이며, 이 저장소의 대상 게임 경로는 스팀 라이브러리 밖 수동 사본 `H:\Sixtar Gate STARTRAIL custom mode`(원본 버전 미확인, `Mods\sxtg2.dll`)다.
타깃 프레임워크: 모드 `sxtg2-mod\sxtg2.csproj` (`v4.7.2` 구형 csproj, C# 34개) / 테스트 `sxtg2.LogicTests` (`net8.0`, 96개) / 도구 `tools\CsOutlineGenerator` (`net10.0`).

> **게시 대기 (2027-01-02):** `v1.11.1`은 코드만 `main`에 있다. 빌드와 오프라인 시험은 통과했지만 게임 점검을 못 해서 태그·릴리스·설치본 교체를 하지 않았다. 지금 게시본은 `v1.11.0`이다. 게임 점검을 통과한 DLL을 다시 빌드하지 말고 그대로 게시한 뒤 이 줄을 지울 것.

## 상시 불변식 (Invariants)

1. **레거시 Mono 전용 및 사전 확인:** 이 레포는 Mono 전용이며, 작업 전 대상 설치본 `.acf`의 `buildid` 변경 여부를 먼저 확인하고 달라졌으면 훅 시그니처부터 재검증한다.
2. **수동 Harmony 등록:** `[assembly: HarmonyDontPatchAll]`을 사용하므로 모든 패치는 `SafePatcher.PatchAll`을 통해 개별 등록한다.
3. **커스텀 스킨 ID 격리:** `userData.noteSkin`에는 `"커스텀"` ID를 절대 남기지 않고 바탕 스킨(`Default`) ID를 유지하며(예외 시에도 `Finalizer`로 복구), 커스텀 선택 여부는 `config.txt`의 `CustomNotes`에 기록한다.
4. **런타임·프레임 안전장치:** `LaneCover` 경계는 매 프레임 재계산해 실패 시 가리지 않으며, 플레이 프레임 훅·씬 전환 콜백은 예외를 삼켜 다른 구독자나 게임 루프가 끊기지 않게 한다. 매 프레임 경로의 경고는 `ModLog.WarningOnChange`(같은 문구 1회)로 남긴다.
5. **로컬 미디어·GitHub 릴리스 규칙:** `{게임 설치 폴더}\hwa\`가 없으면 BMS/미디어 탐색이 실패한다. 빌드 바이너리는 git에 커밋하지 않으며, GitHub 릴리스 에셋은 `.zip`으로 묶지 않고 `.dll` 파일 자체를 개별 첨부한다(2026-12-01 지시).

## 빌드·테스트·배포 명령

```powershell
# 모드 빌드 (VS MSBuild 필수, /p:Platform=x64 필수, /p:GamePath=... 재정의 가능)
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:UseSharedCompilation=false /nr:false /t:Build /v:minimal /nologo

# 로직 테스트 & 아웃라인 도구
dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release
dotnet build "tools\CsOutlineGenerator\CsOutlineGenerator.csproj" -c Release

# 게임을 켜서 시험 곡을 직접 치고 노트 시각 대조(약 2분, 소리·저장·서버 전송 없음, 끝나면 설정과 시험 곡을 되돌림)
# v1.11.0부터 화면을 넘기고 치는 일은 모드 안의 Features\SmokeTest.cs가 한다. 스크립트는 SaveCustomKey\config.txt에 SmokeTest=1만 켠다.
# v1.11.0: 2027-01-02 PASS(183노트, 최대 오차 0.003ms, 놓친 노트 0). 시험 곡 없이 켠 경우도 실제 곡 497노트로 PASS
# v1.10.18: 노트 183개, 시각 오차 최대 0.003ms, 놓친 노트 0개로 통과.
# v1.10.17: 2027-01-01 게시 전 PASS(183노트, 최대 오차 0.003ms, 놓친 노트 0)
# v1.10.11: 2026-12-30 MelonLoader 0.7.5에서 게시 전 PASS(183노트, 최대 오차 0.003ms). 플레이 동작은 v1.10.9와 같음(리팩토링)
# v1.10.9: 2026-12-29 게시 전 PASS(183노트, 최대 오차 0.003ms, 판정바·키뷰어 켠 채 예외 0)
# v1.10.8: 2026-12-28 게시 전 PASS(183노트, 최대 오차 0.003ms)
# v1.10.7: 2026-12-27 전각 설정값과 맥 부속 파일을 섞어 넣고 PASS(183노트, 최대 오차 0.003ms). 자켓 65개 이상(캐시 정리)은 게임에서 미확인
python "tools\playtest\run.py" --dll "sxtg2-mod\bin\Release\sxtg2.dll"
```

- **배치 스크립트:** `build-release.bat`, `build.bat` (내부에서 `H:\Sixtar Gate STARTRAIL custom mode\Mods\` 배포 처리), `run-logic-tests.bat`

## 인수인계 6대 항목 (요약 → 상세 문서)

1. **게임 버전·고정:** 스팀 라이브러리 밖 수동 사본이라 Steam Build ID·`.acf` 패치 차단 대상 아님(원본 버전 미확인). 모드는 시작 시 Unity 버전이 `2020.3.9f1`이 아니면 경고한다 → [environment-and-architecture.md §2](docs/environment-and-architecture.md)
2. **런타임·디컴파일:** Mono, MelonLoader `0.7.5 (net6)`, `ilspycmd` 디컴파일본 `sxtg2/`·아웃라인 `sxtg2-outline/`(둘 다 `.gitignore`) → [§3](docs/environment-and-architecture.md)
3. **설계 의도(Rationale):** [rationale-and-dead-ends.md §1](docs/rationale-and-dead-ends.md)
4. **핵심 훅·주입 파이프라인:** [hooks-and-pipeline.md](docs/hooks-and-pipeline.md)
5. **실패 기록(Dead Ends):** [rationale-and-dead-ends.md §2](docs/rationale-and-dead-ends.md)
6. **빌드·배포:** 아래 명령, 배포 경로 `H:\Sixtar Gate STARTRAIL custom mode\Mods\sxtg2.dll`, 릴리스 에셋은 `.dll` 개별 첨부 → [§4~5](docs/environment-and-architecture.md)

## Do-Not-Touch (보호 구역 — 버그·파손 근거 없이 수정 금지)

- `BmsControlFlow.cs`: 리듬게임 모드 8곳 공유 파일(namespace만 상이). 단독 수정 금지.
- `LaneCoverHook.cs`: 판정선 계산("노트 그림 위치 − 남은 낙하 거리"), 매 프레임 재계산, `RectMask2D` 장착 전 루트 사각형 확대·피벗 보정.
- `JudgmentBarFeature.cs`: `TryJudgeShortNote` Prefix `__state`로 `adjustSync` 차감 전 원래 `judgeTime` 전달(`FastSlowMeter.OnGetJudge` 전환 금지).
- `JudgeAndScoreHooks.cs`: `AllPerfectJudgeHook`의 `FastSlowMeter` 제외 및 상속 `OnGetJudge` 중복 제거, `JudgeScoreMaxHook` Transpiler 상시 패치.
- `CustomNoteSkinFeature.cs`: `userData.noteSkin`에 `"커스텀"` ID 잔류 금지(`Finalizer` + `SaveUserData` 안전장치).
- `AudioHooks.cs`: `VideoPlayer.url`은 `Uri.AbsoluteUri` 대신 `Path.GetFullPath` 원본 경로 사용(Unity `2020.3.9f1` WMF), `BgaSyncMath.IsPastEnd` 사용, 요청 실패 시 `_isLoading` 즉시 해제.
- `SaveCustomKeyConfig.IO.cs`: 씬 전환 콜백 예외 격리, 읽기 성공 후에만 `ResetToDefaults`, 파일 전체 재정리는 시작 시에만 수행.
- `BmsParser.cs` / `BmsParser.Notes.cs` / `CustomChartInjector.cs`: `MoveSameTimeEndFirst`(열린 게이트가 있을 때만 이동), `#mmmcc:` 제한, `DefinitionTokenWidth`, `Length <= 0f` 홀드→일반 노트 변환, 최소 BPM `1` 클램프.
- `LegacyTextDecoder.cs` (`MultiByteToWideChar` P/Invoke), `ModHelpers.cs` (`ThumbnailLoader.TrimCache`는 씬 진입 시에만 실행), `Main.cs` (`[assembly: HarmonyDontPatchAll]`, `2020.3.9f1` 가드).

## 문서 라우팅 테이블

| 작업 영역 | 문서 | 포함 내용 |
| --- | --- | --- |
| 환경·버전·빌드·배포 | [docs/environment-and-architecture.md](docs/environment-and-architecture.md) | 게임/런타임/MelonLoader 버전, git 원격, csproj TFM, 디컴파일 경로, 릴리스·인수인계 규칙 |
| 훅 시그니처·파이프라인 | [docs/hooks-and-pipeline.md](docs/hooks-and-pipeline.md) | Melon 특성, Harmony 패치 대상 전체 시그니처·역할, 시작 순서·주입 파이프라인, `sxtg2-mod/` C# 34개 목록 |
| 설계 의도·실패 기록 | [docs/rationale-and-dead-ends.md](docs/rationale-and-dead-ends.md) | 우회 사유(Rationale), 실게임 버그·크래시·금지 사항(Dead Ends, `파일:줄` 원문 인용) |
| 기존 개요·변경 이력 | [README.md](README.md) · [CHANGELOG.md](CHANGELOG.md) | 프로젝트 소개 및 버전별 변경 내역 |
| 기존 상세 리드미 | [CURRENT_STATUS.md](sxtg2%20커스텀%20리드미/CURRENT_STATUS.md) · [ARCHITECTURE.md](sxtg2%20커스텀%20리드미/00-overview/ARCHITECTURE.md) | 아키텍처, [PROJECT_OVERVIEW](sxtg2%20커스텀%20리드미/00-overview/PROJECT_OVERVIEW.md), [INSTALL_AND_LAYOUT](sxtg2%20커스텀%20리드미/01-user-guide/INSTALL_AND_LAYOUT.md), [PLAY_OVERLAY](sxtg2%20커스텀%20리드미/02-systems/PLAY_OVERLAY.md) |
