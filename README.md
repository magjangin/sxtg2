[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# sxtg2

> **안내 (레거시 Mono 전용):** 이 저장소는 Sixtar Gate STARTRAIL의 **레거시 Mono 빌드(Unity `2020.3.9f1`)** 전용입니다.  
> **2026-11-06 게임의 IL2CPP 전환** 이후 버전에 대한 현행 모드는 후속 저장소 **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**에서 개발·배포됩니다.

`sxtg2`는 Sixtar Gate STARTRAIL(레거시 Mono 빌드)에서 로컬 `hwa` 폴더의 BMS 차트와 미디어 파일을 불러오는 MelonLoader 모드입니다.

## 주요 기능

- BMS 차트를 파싱하고 커스텀 노트를 플레이에 주입 (`#mmm02` 변박, `#mmm03`/`#mmm08` BPM 변속, `#STOPxx`/`#mmm09` 정지, 3자리 `#BPMxxx` 지원)
- `#RANDOM`/`#IF`·`#SWITCH` 분기가 있는 BMS는 1번 분기(`#SETRANDOM n`·`#SETSWITCH n`이면 n번)만 읽습니다. 매번 같은 차트가 나옵니다.
- 음악 선택 흐름에 커스텀 TrackData 추가 및 커스텀 곡 랭킹/기록 저장 차단
- 커스텀 트랙의 BGA, BGM, 미리듣기, 썸네일 교체 및 BGA/BGM 재생 동기화
- 커스텀 노트 스킨 (`CustomNotes/` + 인벤토리 "커스텀 노트" 항목)
- 실시간 판정바(`JudgmentBar`), 키뷰어(`KeyViewer`), 서든/히든/페이드 인·아웃, 노트 흔들림, 속도 카오스, 커스텀 곡 마라톤
- `SafePatcher` 클래스별 패치 격리 및 `SaveCustomKey/config.txt` 플레이 씬 진입 시 자동 재로드

## 저장소 구조

```text
sxtg2-mod/              # 메인 MelonLoader 모드 프로젝트 (v1.10.10, C# 파일 33개)
sxtg2.LogicTests/       # .NET 8 로직 테스트 실행 프로젝트 (63개 테스트)
sxtg2 커스텀 리드미/    # 프로젝트, 시스템, 사용자 문서
CHANGELOG.md            # 버전별 변경 이력 (v1.6.0 ~ )
sxtg2.sln               # Visual Studio 솔루션
build.bat               # Debug (x64) 빌드 및 로컬 Mods 복사 스크립트
build-release.bat       # Release (x64) 빌드 및 로컬 Mods 복사 스크립트
```

## 필요 환경

- Windows
- Sixtar Gate STARTRAIL (**레거시 Mono / Unity 2020.3.9f1** 사본)
- 게임에 설치된 MelonLoader (`net35` 호환)
- 메인 모드 프로젝트 빌드용 Visual Studio / MSBuild
- `sxtg2.LogicTests` 실행용 .NET 8 SDK

메인 프로젝트는 .NET Framework 4.7.2(`x64`)를 대상으로 하며, `$(GamePath)`(기본값: `H:\Sixtar Gate STARTRAIL custom mode`) 아래의 MelonLoader, Harmony, Unity 어셈블리를 참조합니다.

## 빌드

빌드 스크립트는 각 파일 상단의 `GAME_PATH` / `SOURCE_ROOT`를 사용하거나, MSBuild 호출 시 `/p:GamePath="..."`로 경로를 넘길 수 있습니다.

```bat
build.bat
```

Release(최적화 `x64`) 빌드는 아래 스크립트를 사용합니다.

```bat
build-release.bat
```

또는 MSBuild로 직접 빌드할 수 있습니다.

```powershell
msbuild "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:GamePath="H:\Sixtar Gate STARTRAIL custom mode"
```

배포용 바이너리는 GitHub 저장소의 [Releases](https://github.com/magjangin/sxtg2/releases)에서 내려받을 수 있습니다.

## 커스텀 콘텐츠 배치

게임 설치 폴더 아래에 `hwa` 폴더를 만들고, 그 아래 1단계 폴더를 앨범 폴더로 사용할 수 있습니다.

```text
{게임 폴더}\hwa\
  Album_A\
    trackinfo.txt
    chart.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
```

차트 확장자는 `.bms`, `.bme`, `.bml`을 지원합니다. BGM 탐색은 `.ogg`, `.mp3`, `.wav`를 지원하고, BGA 탐색은 `.mp4`를 사용합니다.

## 테스트

저장소 루트에서 로직 테스트 스크립트를 실행합니다.

```bat
run-logic-tests.bat
```

## 문서

자세한 문서는 아래에서 시작하세요.

- [문서 목차](sxtg2%20커스텀%20리드미/README.md)
- [프로젝트 개요](sxtg2%20커스텀%20리드미/00-overview/PROJECT_OVERVIEW.md)
- [설치와 폴더 구조](sxtg2%20커스텀%20리드미/01-user-guide/INSTALL_AND_LAYOUT.md)
- [현재 상태](sxtg2%20커스텀%20리드미/CURRENT_STATUS.md)
