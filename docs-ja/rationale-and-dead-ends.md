[한국어](../docs/rationale-and-dead-ends.md) · [English](../docs-en/rationale-and-dead-ends.md) · [日本語](rationale-and-dead-ends.md) · [简体中文](../docs-zh-CN/rationale-and-dead-ends.md)

> このドキュメントは韓国語版の翻訳です。

# sxtg2 設計意図（Rationale）および失敗記録（Dead Ends）

> 更新日 2026-12-17。コードコメントに残された設計意図・注意点・失敗・クラッシュ記録を現在の位置（`ファイル:行`）とともにまとめています。
> 行番号はこの更新時点のものです。コードを大きく修正した後は `grep` で再検索してください。
> （旧版の `.cursor\skills\...` 引用や分割前の `GameplayHooks.cs`・`ModHelpers.cs` の行番号は存在しなくなったため整理しました。）

## 1. 設計意図と回避理由（Rationale）

### パッチ登録・設定再読み込み
- `sxtg2-mod\Main\Main.cs:15` — `[assembly: HarmonyDontPatchAll]` + `SafePatcher`: クラスごとに個別にパッチを当て、1 つのクラスの失敗が他を止めないようにします。この行を削除するとすべてのフックが二重に掛かります。
- `sxtg2-mod\Main\SafePatcher.cs:49` — Harmony は実際の原因を `InnerException` の内側に包んで投げるため、展開してログに出力します。
- `sxtg2-mod\Main\Main.cs:65` — 起動時に `Application.unityVersion` が `2020.3.9f1` でなければ警告のみ出します（バージョンガード、ブロックはしない）。IL2CPP 正規版は後継リポジトリの対象です。
- `sxtg2-mod\Main\Main.cs:127` — 設定はプレイシーン突入ごとに再読み込みします。リトライは同じ名前の Play シーンを再ロードするため、立ち上がりエッジ比較では見逃します。
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:267` — 満点定数 `1000000f` はフィールドではなく IL リテラルであるため Transpiler でしか変更できません。再読み込みを反映するためデフォルト値でも常にパッチを適用します（`:282`）。

### カスタムノーツスキン（`CustomNoteSkinFeature.cs`）
- `:20` — ゲームアセット上に「カスタム」という実体スキンは存在しないため、`userData.noteSkin` にはカスタム ID を絶対に残さずベーススキン（`Default`）ID を入れます。カスタム選択状態は `config.txt` の `CustomNotes` が記憶します。
- `:133` — 元メソッドで例外が発生してもカスタム ID が残らないよう Finalizer で処理します。
- `:264` — 最終セーフガード: `SaveUserData` 直前にカスタム ID をベーススキンへ戻します。

### 譜面・オーディオ
- `sxtg2-mod\Processors\CustomChartInjector.cs:107` — 対になっていないロングノーツ（`Length <= 0f`）は通常ノーツへ変換します。未完成の `HoldNote` は `RG_PS_Judgement.CheckHoldTick` で `NullReferenceException` を繰り返し発生させます。
- `sxtg2-mod\Loaders\BmsParser.cs` (`FindBaseBpm`) — 最小 BPM を `1` にクランプします。0 に近い BPM は `FinishHoldNote` でティック数が爆発し OOM を起こします。
- `sxtg2-mod\Hooks\AudioHooks.cs:340` — BGM リクエスト作成失敗時は即座に `_isLoading` を解除します。残ると `CheckBGMStart` が永続的に BGM 開始をブロックします。

## 2. 試して失敗したもの（Dead Ends）

同じ方法を再試行する前に必ず該当箇所を確認してください。

### レーンカバー（サドゥン／ヒドゥン／フェード）
- `sxtg2-mod\Hooks\LaneCoverHook.cs:31~33` — 判定線をプレハブのアンカー基準点で計算すると実際より下（キャンバス y `-435`、実際は約 `-180`）になりノーツが丸ごと見えなくなりました（2026-10-11 実機検証）。「ノーツ画像位置 − 残り落下距離」で測り、境界は毎フレーム再計算して失敗時は隠さないようにしました。
- `sxtg2-mod\Hooks\LaneCoverHook.cs:392~393` — ノーツルート矩形が小さな点であるためそのまま `RectMask2D` を付けると Unity が子要素をすべてカリングしました（「ブラインド」問題）。ルート矩形を縦に引き伸ばし、ピボットも合わせて移動させて解決しました。
- アルファ値でノーツ丸ごとを隠す方式は、ホールド本体が境界を跨いだ際に半分だけ隠すことができないため破棄しました（`LaneCoverHook.cs:27~28`）。

### 設定ファイル
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:139` — シーン遷移コールバックから呼ばれるため、例外が漏れると他の購読者まで途切れます。
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:220~229` — 読み込み失敗時点で先にデフォルト値へリセットすると設定が丸ごと消えます（エディタ保存中のロック時）。読み込み成功後にのみリセットします。
- `sxtg2-mod\Helpers\SaveCustomKeyConfig.IO.cs:267` — 曲ごとの再読み込み中にファイル全体を再書き込みすると保存途中のファイルを上書きし得るため、起動時にのみ整理します。

### BMS パース
- `sxtg2-mod\Loaders\BmsParser.Notes.cs` (`ParseNoteData`) — データ行を `#mmmcc:` 形式に制限しないと、`#TITLE Vol.11: 0101` のようなヘッダ行末尾 2 文字がチャンネルとして読まれゴーストノーツが発生しました（v1.6.0 で修正）。
- 3 文字の STOP/BPM キーを 2 文字に切り詰めて停止・変速が消えていた問題 — `BmsTimeline.DefinitionTokenWidth` が定義に合うトークン数で幅を選択するよう修正（v1.6.0 で修正）。

### パッチ対象収集
- `sxtg2-mod\Features\JudgmentBarFeature.cs:434` — `AccessTools.TypeByName("FastSlowMeter")` は短縮名でも `RhythmGame.Play.FastSlowMeter` として解決され、同一メソッドが 2 回取得されました。重複を除外しないと 1 回のヒットが判定バーに 2 回記録されます。
- `sxtg2-mod\Hooks\JudgeAndScoreHooks.cs:170` — 継承された `PlayWidget.OnGetJudge` がサブタイプごとに再取得されるため、同一メソッドは 1 回のみ返します。

### ビルド・インストール・パス制約
- レガシー csproj のため `dotnet build` ではなく VS MSBuild + `/p:Platform=x64` が必要です。Git Bash から MSBuild を呼ぶと `/p:` 引数がパスに変換され `MSB1008` エラーになるため、PowerShell から実行してください。
- `{ゲームインストールフォルダ}\hwa\` が無いと BMS/メディア探索に失敗します（`Main.OnInitializeMelon` が起動時に作成します）。
