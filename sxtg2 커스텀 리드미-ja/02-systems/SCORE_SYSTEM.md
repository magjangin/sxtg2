[한국어](../../sxtg2%20커스텀%20리드미/02-systems/SCORE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/SCORE_SYSTEM.md) · [日本語](SCORE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/SCORE_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# スコアシステム

基準日: 2026-07-27

## 現在の役割

カスタム譜面プレイ中の、ノーツ数に基づくスコア・曲終了判定を補正し、設定ファイルでスコア上限（満点基準値）を変更できるようにします。

## 現在のコード経路

- `Hooks/SXGT/SXGTDataHook.Pending.cs`
- `Processors/CustomChartInjector.cs`（`AccumulateNoteCounts` / `ApplyNoteCountsToSxgtData`）
- `Hooks/GameplayHooks.cs` の `JudgeScoreMaxHook`（スコア上限 Transpiler）
- `Helpers/ModHelpers.cs` の `SaveCustomKeyConfig.MaxScore`

## 適用タイミング

```text
SXGTDataHook.ProcessPendingNoteRemovalAndInjection
  -> CustomChartInjector.InjectBmsNotesToLaneData
       -> （レーン別ノーツ注入中に AccumulateNoteCounts で累積）
       -> ApplyNoteCountsToSxgtData（最後に 1 回、totalNotes / totalNoteWithTicks 上書き）
```

## 現在の補正対象

- `SXGTData.totalNotes` / `SXGTData.totalNoteWithTicks`（2026-07-18 追加）
- 元の `Clear_FullCombo`/`Clear_Normal` サウンド再生（MOD による差し替え無し）

## 既知の根本原因と修正（2026-07-18）

カスタムトラックはドナー（複製元）`TrackData` をそのまま複製して作られており、`SXGTReader.ReadBMSFile()` がドナー譜面をパースして埋めた `totalNotes`/`totalNoteWithTicks`（ノーツ数ベースのスコア・曲終了判定値）は、`CustomChartInjector` が `laneData`（ノーツリスト）の中身だけカスタム譜面に差し替えても更新されませんでした。

- `RG_PS_Judgement.JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)`
- `RG_PS_Judgement` の曲終了判定: `elapsedNote >= bms.totalNoteWithTicks`

この 2 つの値が実際に再生中のカスタム譜面ではなくドナートラックのノーツ数を基準に計算されていたため、カスタム譜面のノーツ数がドナーより多い／少ないとスコアが実力と無関係に跳ね上がったり、曲途中で終わった扱いになって `Clear_FullCombo`/`Clear_Normal` が不適切なタイミングで再生されたりする症状として現れていました。

以前の `SXGTData.maxScore` **フィールド**補正はデコンパイル原版の実判定式が参照しないフィールドだったため効果がありませんでした。該当補正ファイルと呼び出し部は現在削除済みです。スコア上限を実際に変えるには下記「スコア上限設定」節の Transpiler 方式を使う必要があります。

**修正**: `CustomChartInjector` がノーツをレーンへ実際に注入する間に成功したノーツ数を直接数え（元ゲームと同じくレーン 9/10 除外、ホールドノーツは `tickLength` 分加算）、注入完了直後に `SXGTData.totalNotes`/`totalNoteWithTicks` をこの値で上書きします。

**後続確認（2026-07-18）**: 上記修正後、`Clear_FullCombo`/`Clear_Normal` が実際の曲終了時点で正常に再生されることを実ゲームで確認しました。そのため `KeyBlue_Tam` に差し替えていた応急処置と `SoundObject.Play`/`PlayAndDestroy` フックコードを削除しました。元のクリアサウンドは今後差し替えなしでそのまま再生されます。

## スコア上限設定（2026-07-27 追加）

`SaveCustomKey/config.txt` の `MaxScore` 値で満点基準値を変更できます。

- 実装: `Hooks/GameplayHooks.cs` の `JudgeScoreMaxHook`（Harmony **Transpiler**）
- 対象: `RhythmGame.Play.RG_PS_Judgement.Update()`、`RG_PS_Judgement.CalculateJudgeScore(float)`

満点定数 `1000000f` は `SXGTData.maxScore` フィールドではなく上記 2 メソッド内にリテラルとして直接埋め込まれています。そのためリフレクションでフィールドを変える方式（過去の `maxScore` 補正）は効果がなく、IL を書き換える Transpiler のみが動作します。

```text
Update()               : JudgeScore = Mathf.Lerp(0f, 1000000f, JudgeRatio / bms.totalNotes)
CalculateJudgeScore()  : JudgeScore = Mathf.Min(JudgeScore, 1000000f)
```

Transpiler は `Ldc_R4 1000000f` 命令を見つけ、定数を新しい値に焼き込む代わりに `JudgeScoreMaxHook.GetMaxScore()` **呼び出し**（`Call`）へ置換します。スタック効果が同一で安全であり、設定読込と Harmony パッチ適用順に関係なく常に最新の設定値を読みます。`CodeInstruction` の `opcode`/`operand` のみを置換するためラベルと例外ブロックも保持されます。

動作条件と安全装置:

- `MaxScore` が既定値 `1000000` なら `Prepare()` が `false` を返し**パッチ自体を当てません**。設定を触らないユーザーはゲーム IL がそのまま維持されます。
- `Prepare()` で `SaveCustomKeyConfig.EnsureInitialized()` を呼ぶため、MelonLoader が `OnInitializeMelon()` より先にパッチを適用しても設定値を正常に読み込みます。
- 対象メソッドで満点定数が見つからない場合（ゲームアップデート等）は警告ログのみ残し元の IL をそのまま返します。

注意: この値は**プレイ中の判定スコア計算**のみを変更します。リザルト画面・ミュージックセレクトの満点表示（`Util.cs`、`ManagerResult.cs`、`ManagerMusicSelect.cs` の `score >= 1000000` 比較）は別のハードコーディング定数のためそのままです。上限を `1000000` より大きくするとそれらの画面で満点扱いがずれる可能性があるため、`BlockSave=1` を維持したまま使用することを推奨します。

## 削除された補正

`ManagerPlay.targetBestScore` 補正は削除されました。

このフィールドは現行ゲームビルドで `Int32` と確認されており、既存コードが `-1f` を入れていたため次の警告を出していました。

```text
Object of type 'System.Single' cannot be converted to type 'System.Int32'.
```

現在のコードは該当フィールドを修正しません。

## 削除された関連コード

- `NumberInterpolatorHook`
- `SXGTReaderHook` の診断用フック
- `Hooks/Audio/AudioSourceHook.cs`（2026-07-18、`KeyBlue_Tam` 全スキャン用、根本原因修正後に不要化）

## 注意

スコア制限解除はオフラインのカスタムプレイ目的です。オンラインランキングや公式記録と混ざらないよう注意してください。
