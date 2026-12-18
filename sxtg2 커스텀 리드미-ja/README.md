[한국어](../sxtg2%20커스텀%20리드미/README.md) · [English](../sxtg2%20커스텀%20리드미-en/README.md) · [日本語](README.md) · [简体中文](../sxtg2%20커스텀%20리드미-zh-CN/README.md)

> このドキュメントは韓国語版の翻訳です。

# sxtg2 ドキュメント

このフォルダは、Sixtar Gate: STARTRAIL 用 `sxtg2` MOD のドキュメント集です。

現在のドキュメントは 2026-05-15 のコード整理以降の構造を基準に再構成されています。古い分析・レビュードキュメントは `90-archive/` に保管されています。

## 先に読むドキュメント

- [CURRENT_STATUS.md](CURRENT_STATUS.md): 現在のコード状態と最近の整理内容
- [00-overview/PROJECT_OVERVIEW.md](00-overview/PROJECT_OVERVIEW.md): プロジェクト概要
- [00-overview/DOCUMENTATION.md](00-overview/DOCUMENTATION.md): 最新の総合フロー
- [03-development/CODE_STRUCTURE.md](03-development/CODE_STRUCTURE.md): 現在のコード構造
- [01-user-guide/INSTALL_AND_LAYOUT.md](01-user-guide/INSTALL_AND_LAYOUT.md): インストール、`hwa` フォルダ配置、MOD 設定ファイル
- [01-user-guide/TROUBLESHOOTING.md](01-user-guide/TROUBLESHOOTING.md): トラブルシューティング
- [02-systems/PLAY_OVERLAY.md](02-systems/PLAY_OVERLAY.md): プレイシーンの判定バー／キービューアオーバーレイ

## フォルダ構成

```text
sxtg2 커스텀 리드미/
├── README.md
├── CURRENT_STATUS.md
├── 00-overview/       # 概要、全体フロー、用語
├── 01-user-guide/     # インストール、フォルダ配置、トラブルシューティング
├── 02-systems/        # BMS、メディア、スコア、フック等の詳細システム
├── 03-development/    # コード構造、実装詳細、デバッグ
└── 90-archive/        # 過去のレビュー・レガシー分析ドキュメント
```

## 最新コード基準の要約

- C# ソースファイルは `sxtg2-mod/` 基準で 87 個です（`bin`、`obj`、`.vs` 除外）。
- `BmsFileResolver` が BMS 拡張子とファイル選択ルールを共通管理します。
- `SXGTReaderHook`、`InitialMediaFileScanner`、`NumberInterpolatorHook`、および未使用モデル／マニピュレータ／診断ファイルは削除されました。
- スコア／終了判定のため、`CustomChartInjector` が `SXGTData.totalNotes` と `totalNoteWithTicks` を更新します。
- `TextHook` はまだプレイローディングテキスト検知の補助経路として残っています。

## ドキュメントの信頼度

`CURRENT_STATUS.md`、`00-overview/DOCUMENTATION.md`、`03-development/CODE_STRUCTURE.md` は最新のコード整理後に書き直されたドキュメントです。

`02-systems/` の一部の古い詳細ドキュメントには、まだ歴史的な説明が混ざっている場合があります。最新の判断が必要な場合は上記の 3 ドキュメントを優先して参照してください。
