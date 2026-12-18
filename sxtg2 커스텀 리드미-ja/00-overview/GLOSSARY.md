[한국어](../../sxtg2%20커스텀%20리드미/00-overview/GLOSSARY.md) · [English](../../sxtg2%20커스텀%20리드미-en/00-overview/GLOSSARY.md) · [日本語](GLOSSARY.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/00-overview/GLOSSARY.md)

> このドキュメントは韓国語版の翻訳です。

# 用語集（Glossary） - sxtg2 ドキュメント共通

ドキュメントが増えると用語が紛らわしくなりやすいため、共通の用語を一箇所にまとめています。

## ゲーム／データ構造

- **TrackData**: 楽曲メタデータ（ID、タイトル表示用文字列など）を保持するゲーム側の型
- **DisplayName**: MOD がタイトルを入れる際はインスタンス**フィールド** `DisplayName` にリフレクション `SetValue` で書き込みます（`TrackDataAnalyzer.Inject`）。他コードで値を読む際はフィールド・プロパティ候補を順に試す経路があります。
- **SXGTData**: ゲームの「譜面データ」を保持するコアオブジェクト（レーン別ノーツリスト等）
- **laneData**: `Dictionary<int, List<Note>>` 形式と推定されるレーン別ノーツ格納領域
- **Note / ShortNote / HoldNote**: ゲーム内部のノーツ型（通常／ホールド）
- **nType**: ノーツタイプ enum（例: `SHORT`、`HOLD`）
- **nColor**: ノーツカラー enum（例: `BLUE`、`RED`、`OPEN`）
- **duration**: ホールド持続時間（秒）
- **tickTime**: ホールド中間判定／ティックタイミング配列

## BMS 関連

- **Measure（小節）**: BMS の `#MMMCC:...` における `MMM` に該当
- **Channel（チャンネル）**: BMS の `CC` に該当
- **Tick**: `measure + (slotIndex / totalSlots)` で計算される位置値（実数）
- **OPEN/CLOSE (04/05)**: オープンノーツのペア（レーン 9 にマッピングされる特殊ホールド）

## MOD／フック関連

- **Hook**: Harmony でゲームメソッドを横取りするパッチコード
- **Prefix/Postfix**: Harmony パッチ位置（元メソッド呼び出し前／後）
- **OnPlaySceneStart**: `ManagerPlay` の主要メソッドフック後に共通して実行するプレイ開始処理（注入／メディア差し替え等）

## フォルダ／リソース

- **`hwa` フォルダ**: カスタムリソース（BMS/BGM/BGA/サムネイル/テキスト）を配置するゲームフォルダ配下のディレクトリ
- **アルバムフォルダ**: `hwa` 直下の第 1 階層サブフォルダ（トラック照合／リソース探索に使用）
