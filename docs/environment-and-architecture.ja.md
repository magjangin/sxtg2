[한국어](environment-and-architecture.md) · [English](environment-and-architecture.en.md) · [日本語](environment-and-architecture.ja.md) · [简体中文](environment-and-architecture.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# sxtg2 環境・プロジェクト構成・ビルド／配布ガイド

> 更新日 2026-12-17（`v1.6.2`）。
> **注意 — レガシー Mono 専用リポジトリ:** このリポジトリ（`magjangin/sxtg2`）は **Sixtar Gate: STARTRAIL レガシー Mono ビルド（Unity `2020.3.9f1`）** 専用です。
> 2026-11-06 のゲームの IL2CPP 移行以降に対応する現行の後継リポジトリは **[https://github.com/magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)** です。

## 1. プロジェクト概要

- **概要:** Sixtar Gate: STARTRAIL レガシー Mono ビルド向けのカスタム譜面 MOD（**v1.6.2**）。ローカルの `hwa` フォルダから BMS 譜面・メディアを読み込み、ノーツ注入、選曲フローへのカスタム `TrackData` 追加、BGA/BGM/プレビュー/サムネイル差し替え、インベントリのカスタムノーツスキン、判定バー・キービューア・サドゥン／ヒドゥン／フェード・マラソンを提供します。
- **種別:** ゲーム MOD（レガシー Mono）
- **現行の後継リポジトリ（IL2CPP）:** `https://github.com/magjangin/sxtg2-update`
- **最終更新日:** 2026-12-17（`v1.6.2`）
- **git リモート:**
  - `origin`: `https://github.com/magjangin/sxtg2.git`
  - `local`: `H:\local-repos\sxtg2.git`
- **ディレクトリ構成:**
  - `sxtg2-mod/`: MOD ソース（C# 25 ファイル）
  - `sxtg2/`: ゲームの `Assembly-CSharp` デコンパイル済みソース（`.gitignore` で除外）
  - `sxtg2.LogicTests/`: ロジックテストプロジェクト
  - `tools/CsOutlineGenerator/`: C# アウトライン生成ツール
  - `sxtg2 커스텀 리드미/`: ユーザー・アーキテクチャドキュメント
- **先に読むべき既存ドキュメント:**
  - [README.ja.md](../README.ja.md)
  - [CHANGELOG.md](../CHANGELOG.md)
  - [CURRENT_STATUS.ja.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/CURRENT_STATUS.ja.md)
  - [ARCHITECTURE.ja.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/ARCHITECTURE.ja.md)
  - [PROJECT_OVERVIEW.ja.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/00-overview/PROJECT_OVERVIEW.ja.md)
  - [INSTALL_AND_LAYOUT.ja.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/01-user-guide/INSTALL_AND_LAYOUT.ja.md)
  - [PLAY_OVERLAY.ja.md](../sxtg2%20%EC%BB%A4%EC%8A%A4%ED%85%80%20%EB%A6%AC%EB%93%9C%EB%AF%B8/02-systems/PLAY_OVERLAY.ja.md)

## 2. ゲームバージョンおよび固定状況

| ゲーム | インストールパス | AppID | Steam Build ID（実測） | AutoUpdateBehavior | .acf 読み取り専用 |
| --- | --- | --- | --- | --- | --- |
| Sixtar Gate STARTRAIL custom mode | `H:\Sixtar Gate STARTRAIL custom mode` | - | Steam ライブラリ外（手動コピー） | - | - |

- Steam ライブラリ外の手動コピーであるため、Steam 自動アップデートの影響を受けません。コピーの元バージョンは**未確認**です。

## 3. ランタイムバックエンドおよびデコンパイルパス

- **Sixtar Gate STARTRAIL custom mode:** Unity / **Mono** / Unity `2020.3.9f1` / x64（実測）
  - インストール済み MelonLoader: `0.7.3.0 (net6)`（実測）
  - 参照アセンブリ: `H:\Sixtar Gate STARTRAIL custom mode\Sixtar Gate STARTRAIL_Data\Managed\`
  - 現在の `Mods/` 内容: `sxtg2.dll`
- **プロジェクト別ターゲットフレームワーク:**
  - MOD プロジェクト `sxtg2-mod\sxtg2.csproj`: `v4.7.2`（レガシー csproj）
  - テストプロジェクト `sxtg2.LogicTests\sxtg2.LogicTests.csproj`: `net8.0`（SDK スタイル）
  - ツールプロジェクト `tools\CsOutlineGenerator\CsOutlineGenerator.csproj`: `net10.0`（SDK スタイル）
  - 補助プロジェクト（デコンパイル済み・ダンパー）: `sxtg2\Assembly-CSharp.csproj`
- **デコンパイル案内:** デコンパイル済みファイルはリポジトリに含まれません。Mono は `ilspycmd` で `<Game>_Data/Managed/Assembly-CSharp.dll` を、IL2CPP は `MelonLoader/Il2CppAssemblies/` を `SignatureDumper` でダンプして確認します。

## 4. ビルドコマンドおよび配布パス

- **ソリューション:** `sxtg2.sln`
- **`sxtg2-mod\sxtg2.csproj`**（レガシー csproj → Visual Studio MSBuild が必要、`/p:Platform=x64` 必須、`/p:GamePath=...` 上書き可能）:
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
- **ビルド／配布スクリプト:** `build-release.bat`、`build.bat`、`run-logic-tests.bat`
- **配布処理:** `build-release.bat`、`build.bat` が処理（`Mods\` パスへのコピーを含む）
  - リポジトリの位置はバッチファイルのあるフォルダ（`%~dp0`）を基準にするため、別パスにクローンしても動作します。ゲームパスだけ先頭の `GAME_PATH` を修正してください。
  - バッチファイルは `.gitattributes` により常に CRLF でチェックアウトされます（LF だと cmd がラベル・`goto` を誤解釈することがあります）。
- **配布先:** `H:\Sixtar Gate STARTRAIL custom mode\Mods\`
- **GitHub Releases:** `https://github.com/magjangin/sxtg2/releases`（バイナリは git にコミットせずリリースに添付）

## 5. GitHub リリース配布ルールおよび引き継ぎチェックリスト

- **GitHub リリースアセットルール（2026-12-01 ユーザー指示）:**
  - GitHub リリースに配布する際は、ビルド済みの `.dll` ファイルそのものをリリースアセットとしてアップロードします。`.zip` でまとめないでください。
  - 複数の DLL が必要な場合は、各 `.dll` を個別のアセットとして添付します。
- **次の作業者の確認事項:**
  - 作業前に第 2 節の Build ID と現在インストールされている `.acf` の `buildid` を比較します。異なる場合はフック対象シグネチャから再確認してください。
  - インゲーム動作を確認したら、未確認項目（コピーの元バージョンなど）を実際の情報に更新してください。
