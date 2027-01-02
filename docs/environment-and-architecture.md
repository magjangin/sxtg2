[한국어](environment-and-architecture.md) · [English](../docs-en/environment-and-architecture.md) · [日本語](../docs-ja/environment-and-architecture.md) · [简体中文](../docs-zh-CN/environment-and-architecture.md)

# sxtg2 환경, 프로젝트 구조 및 빌드·배포 가이드

> 갱신일 2027-01-02 (`v1.10.19`).
> **주의 — 레거시 Mono 전용 저장소:** 이 저장소(`magjangin/sxtg2`)는 **Sixtar Gate STARTRAIL 레거시 Mono 빌드(Unity `2020.3.9f1`)** 전용입니다.
> 2026-11-06 게임의 IL2CPP 전환 이후 대응하는 현행 후속 저장소는 **[https://github.com/magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)**입니다.

## 1. 프로젝트 개요

- **무엇인가:** Sixtar Gate STARTRAIL 레거시 Mono 빌드용 커스텀 차트 모드(**v1.10.19**). 로컬 `hwa` 폴더의 BMS 차트·미디어를 불러와 노트 주입, 음악 선택 흐름에 커스텀 TrackData 추가, BGA/BGM/미리듣기/썸네일 교체, 인벤토리 커스텀 노트 스킨, 판정바·키뷰어·서든/히든/페이드·마라톤 제공.
- **종류:** 게임 모드 (레거시 Mono)
- **현행 후속 저장소 (IL2CPP):** `https://github.com/magjangin/sxtg2-update`
- **최근 수정일:** 2027-01-02 (`v1.10.19`)
- **git 원격:**
  - `origin`: `https://github.com/magjangin/sxtg2.git`
  - `local`: `H:\local-repos\sxtg2.git`
- **디렉터리 구성:**
  - `sxtg2-mod/`: 모드 소스 (C# 33개)
  - `sxtg2/`: 게임 `Assembly-CSharp` 디컴파일본 (`.gitignore` 제외)
  - `sxtg2.LogicTests/`: 로직 테스트 프로젝트
  - `tools/CsOutlineGenerator/`: C# 아웃라인 생성 도구
  - `sxtg2 커스텀 리드미/`: 사용자·아키텍처 문서
- **먼저 읽을 기존 문서:**
  - [README.md](../README.md)
  - [CHANGELOG.md](../CHANGELOG.md)
  - [sxtg2 커스텀 리드미\CURRENT_STATUS.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/CURRENT_STATUS.md)
  - [sxtg2 커스텀 리드미\00-overview\ARCHITECTURE.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/ARCHITECTURE.md)
  - [sxtg2 커스텀 리드미\00-overview\PROJECT_OVERVIEW.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/PROJECT_OVERVIEW.md)
  - [sxtg2 커스텀 리드미\01-user-guide\INSTALL_AND_LAYOUT.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/01-user-guide/INSTALL_AND_LAYOUT.md)
  - [sxtg2 커스텀 리드미\02-systems\PLAY_OVERLAY.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/02-systems/PLAY_OVERLAY.md)

## 2. 게임 버전 및 고정 여부

| 게임 | 설치 경로 | AppID | Steam Build ID (실측) | AutoUpdateBehavior | .acf 읽기 전용 |
| --- | --- | --- | --- | --- | --- |
| Sixtar Gate STARTRAIL custom mode | `H:\Sixtar Gate STARTRAIL custom mode` | - | 스팀 라이브러리 밖(수동 사본) | - | - |

- 스팀 라이브러리 밖의 수동 사본이라 스팀 자동 업데이트 영향은 받지 않는다. 사본의 원본 버전은 **미확인**.

## 3. 런타임 백엔드 및 디컴파일 경로

- **Sixtar Gate STARTRAIL custom mode:** Unity / **Mono** / Unity `2020.3.9f1` / x64 (실측)
  - 설치된 MelonLoader: `0.7.5 (net6)` (2026-12-30 실측)
  - 참조 어셈블리: `H:\Sixtar Gate STARTRAIL custom mode\Sixtar Gate STARTRAIL_Data\Managed\`
  - 현재 `Mods/` 내용: `sxtg2.dll`
- **프로젝트별 타깃 프레임워크:**
  - 모드 프로젝트 `sxtg2-mod\sxtg2.csproj`: `v4.7.2` (구형 csproj)
  - 테스트 프로젝트 `sxtg2.LogicTests\sxtg2.LogicTests.csproj`: `net8.0` (SDK 스타일)
  - 도구 프로젝트 `tools\CsOutlineGenerator\CsOutlineGenerator.csproj`: `net10.0` (SDK 스타일)
  - 보조 프로젝트(디컴파일본·덤퍼): `sxtg2\Assembly-CSharp.csproj`
- **디컴파일 안내:** 디컴파일본은 저장소에 포함되지 않는다. Mono는 `ilspycmd`로 `<Game>_Data/Managed/Assembly-CSharp.dll`을, Il2Cpp는 `MelonLoader/Il2CppAssemblies/`를 `SignatureDumper`로 덤프해서 본다.

## 4. 빌드 명령 및 배포 경로

- **솔루션:** `sxtg2.sln`
- **`sxtg2-mod\sxtg2.csproj`** (구형 csproj → Visual Studio MSBuild 필요, `/p:Platform=x64` 필수, `/p:GamePath=...` 재정의 가능):
  ```powershell
  & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:UseSharedCompilation=false /nr:false /t:Build /v:minimal /nologo
  ```
- **`sxtg2.LogicTests\sxtg2.LogicTests.csproj`:**
  ```powershell
  dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release
  ```
- **`tools\CsOutlineGenerator\CsOutlineGenerator.csproj`:**
  ```powershell
  dotnet build "tools\CsOutlineGenerator\CsOutlineGenerator.csproj" -c Release
  ```
- **빌드/배포 스크립트:** `build-release.bat`, `build.bat`, `run-logic-tests.bat`
- **배포 처리:** `build-release.bat`, `build.bat`가 처리(내용에 `Mods\` 경로 복사 포함)
  - 저장소 위치는 배치 파일이 있는 폴더(`%~dp0`)로 잡으므로 다른 경로에 클론해도 된다. 게임 경로만 상단 `GAME_PATH`를 고친다.
  - 배치 파일은 `.gitattributes`로 항상 CRLF 체크아웃된다(LF면 cmd가 라벨·`goto`를 잘못 읽을 수 있음).
- **배포 위치:** `H:\Sixtar Gate STARTRAIL custom mode\Mods\`
- **GitHub Releases:** `https://github.com/magjangin/sxtg2/releases` (바이너리는 git에 커밋하지 않고 릴리스에 첨부)

## 5. GitHub 릴리스 배포 규칙 및 인수인계 체크리스트

- **GitHub 릴리스 에셋 규칙 (2026-12-01 사용자 지시):**
  - GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올린다. `.zip`으로 묶어 올리지 않는다.
  - 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부한다.
- **다음 작업자 확인 사항:**
  - 작업 전 2절의 Build ID와 현재 설치본 `.acf`의 `buildid`를 비교한다. 다르면 훅 대상 시그니처부터 다시 확인한다.
  - 인게임 동작을 확인하면 미확인 항목(사본 원본 버전 등)을 실제 내용으로 바꾼다.
