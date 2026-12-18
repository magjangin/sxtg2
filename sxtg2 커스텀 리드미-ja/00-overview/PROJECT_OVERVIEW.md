[한국어](../../sxtg2%20커스텀%20리드미/00-overview/PROJECT_OVERVIEW.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/PROJECT_OVERVIEW.md) · [日本語](PROJECT_OVERVIEW.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/PROJECT_OVERVIEW.md)

> このドキュメントは韓国語版の翻訳です。

# プロジェクト概要

`sxtg2` は Sixtar Gate: STARTRAIL 向けの MelonLoader ベースカスタム MOD です。

主な目的は、`hwa` フォルダに配置した BMS 譜面とメディアファイルをゲームプレイに注入することです。

## 主な機能

- BMS ファイルのパースおよびカスタムノーツ注入
- カスタム TrackData の注入
- カスタム BGA/BGM 差し替え
- BGA/BGM 時間同期
- カスタムサムネイル／プレビュー楽曲の適用
- カスタム譜面向けスコア制限補正
- 元のポーズ突入地点後でのカスタムジャケットサムネイル適用

## 現在の主な構成

```text
sxtg2-mod/
├── Main/          # MelonMod エントリーポイント、初期化／更新、BMS ブートストラップ
├── Features/      # カスタムプレイフロー、シーン検知、TrackData 注入
├── Hooks/         # Harmony フックおよびゲームオブジェクト差し替え
├── Helpers/       # Reflection、Track、Screen、Pause などの補助機能
├── Loaders/       # BMS / track info パーサ
└── Processors/    # BMS ノーツをゲームノーツへ変換・注入
```

## 整理された点

- 古い実験／診断フックを削除しました。
- BMS ファイル選択ルールを `BmsFileResolver` に集約しました。
- スコア補正で型不一致を起こしていた `targetBestScore` 修正経路を削除しました。
- ルートのドキュメントフォルダをトピック別サブフォルダに整理しました。

## 参考

最新の実際のコードフローは [DOCUMENTATION.md](DOCUMENTATION.md) と [../CURRENT_STATUS.md](../CURRENT_STATUS.md) を優先して確認してください。
