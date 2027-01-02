[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# sxtg2

> **お知らせ（レガシー Mono 専用）:** このリポジトリは Sixtar Gate: STARTRAIL の **レガシー Mono ビルド（Unity `2020.3.9f1`）** 専用です。  
> **2026-11-06 にゲームが IL2CPP へ移行**した後のバージョン向けの現行 MOD は、後継リポジトリ **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)** で開発・配布しています。

`sxtg2` は、Sixtar Gate: STARTRAIL（レガシー Mono ビルド）でローカルの `hwa` フォルダから BMS 譜面とメディアファイルを読み込む MelonLoader MOD です。

## 主な機能

- BMS 譜面をパースし、カスタムノーツをプレイに注入（`#mmm02` の拍子変化、`#mmm03`/`#mmm08` の BPM 変化、`#STOPxx`/`#mmm09` の停止、3 桁の `#BPMxxx` に対応）
- `#RANDOM`/`#IF`・`#SWITCH` の分岐がある BMS は 1 番の分岐（`#SETRANDOM n`・`#SETSWITCH n` なら n 番）だけを読みます。毎回同じ譜面になります。
- 楽曲選択の流れにカスタム TrackData を追加し、カスタム楽曲のランキング送信と記録保存をブロック
- カスタムトラックの BGA、BGM、プレビュー、サムネイルを差し替え、BGA/BGM の再生を同期
- カスタムノーツスキン（`CustomNotes/` + インベントリの「カスタムノーツ」項目）
- リアルタイム判定バー（`JudgmentBar`）、キービューア（`KeyViewer`）、サドゥン／ヒドゥン／フェードイン・アウト、ノーツの揺れ、スピードカオス、カスタム楽曲マラソン
- `SafePatcher` によるクラス単位のパッチ分離と、プレイシーン突入時の `SaveCustomKey/config.txt` 自動再読み込み

## リポジトリ構成

```text
sxtg2-mod/              # メインの MelonLoader MOD プロジェクト（v1.11.3、C# ファイル 46 個）
sxtg2.LogicTests/       # .NET 8 ロジックテスト実行プロジェクト（テスト 101 件）
sxtg2 커스텀 리드미/    # プロジェクト・システム・ユーザー向けドキュメント
CHANGELOG.md            # バージョンごとの変更履歴（v1.6.0 以降）
sxtg2.sln               # Visual Studio ソリューション
build.bat               # Debug（x64）ビルドとローカル Mods へのコピー
build-release.bat       # Release（x64）ビルドとローカル Mods へのコピー
```

## 必要環境

- Windows
- Sixtar Gate: STARTRAIL（**レガシー Mono / Unity 2020.3.9f1** のコピー）
- ゲームにインストールされた MelonLoader（`net35` 互換）
- メイン MOD プロジェクトのビルド用に Visual Studio / MSBuild
- `sxtg2.LogicTests` の実行用に .NET 8 SDK

メインプロジェクトは .NET Framework 4.7.2（`x64`）を対象とし、`$(GamePath)`（既定値: `H:\Sixtar Gate STARTRAIL custom mode`）配下の MelonLoader、Harmony、Unity アセンブリを参照します。

## ビルド

ビルドスクリプトは各ファイル先頭の `GAME_PATH` / `SOURCE_ROOT` を使います。MSBuild を呼び出す際に `/p:GamePath="..."` でパスを渡すこともできます。

```bat
build.bat
```

Release（最適化 `x64`）ビルドには、以下のスクリプトを使います。

```bat
build-release.bat
```

MSBuild で直接ビルドすることもできます。

```powershell
msbuild "sxtg2-mod\sxtg2.csproj" /p:Configuration=Release /p:Platform=x64 /p:GamePath="H:\Sixtar Gate STARTRAIL custom mode"
```

配布用バイナリは、GitHub リポジトリの [Releases](https://github.com/magjangin/sxtg2/releases) からダウンロードできます。

## カスタムコンテンツの配置

ゲームのインストールフォルダ内に `hwa` フォルダを作り、その直下のフォルダをアルバムフォルダとして使えます。

```text
{ゲームフォルダ}\hwa\
  Album_A\
    trackinfo.txt
    chart.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
```

譜面の拡張子は `.bms`、`.bme`、`.bml` に対応しています。BGM の検索は `.ogg`、`.mp3`、`.wav` に対応し、BGA の検索には `.mp4` を使います。

## テスト

リポジトリのルートでロジックテストのスクリプトを実行します。

```bat
run-logic-tests.bat
```

## ドキュメント

詳しくは以下のドキュメントから始めてください。

- [ドキュメント目次](sxtg2%20커스텀%20리드미-ja/README.md)
- [プロジェクト概要](sxtg2%20커스텀%20리드미-ja/00-overview/PROJECT_OVERVIEW.md)
- [インストールとフォルダ構成](sxtg2%20커스텀%20리드미-ja/01-user-guide/INSTALL_AND_LAYOUT.md)
- [現在の状況](sxtg2%20커스텀%20리드미-ja/CURRENT_STATUS.md)
