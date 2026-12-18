[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/TROUBLESHOOTING.md) · [English](../../sxtg2%20커스텀%20리드미-en/01-user-guide/TROUBLESHOOTING.md) · [日本語](TROUBLESHOOTING.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/01-user-guide/TROUBLESHOOTING.md)

> このドキュメントは韓国語版の翻訳です。

# トラブルシューティング（まとめ） - sxtg2 基準

`DOCUMENTATION.md` にもトラブルシューティングがありますが、実際にはケースが急速に増えるため別ドキュメントとして切り出しています。

## 1) カスタム譜面が注入されない

### チェック 1: `hwa` フォルダが存在しますか？

- 旧実装では `sxtg2` は `hwa` フォルダを自動生成しません。
- `{ゲームインストールフォルダ}\hwa\` が無いと BMS/メディア探索に失敗します。

### チェック 2: プレイローディングで `"커스텀 차트"` テキストが検知されていますか？

- `TextHook` は Play/Loading シーンで `"커스텀 차트"` 文字列を検知するとトラックベースの BMS パースを試みます。
- ログに `[TextHook] '커스텀 차트' 텍스트 감지!` が出ているか確認してください。

### チェック 3: プレイ開始フックで最終注入が呼ばれていますか？

- `ManagerPlayHook` ログで `set_bms`/`FetchBMSToModules`/`GetPatternFromDir` 呼び出しを確認してください。
- その後 `[SXGTDataHook] ProcessPendingNoteRemovalAndInjection 호출됨` が出力されて初めて実際の注入が進行します。

## 2) ホールドノーツがおかしい（長さ 0、`tickTime` 無し）

- 原因候補
  - BMS で 02-03（または 04-05）の終点ノーツが欠落している
  - HoldNote コンストラクタ選択に失敗し、`duration`/`tickTime` が正しく入っていない
- 確認ポイント
  - 初期化時に出力される「終点ノーツ欠落統計」を確認（`Main.ScanAndParseBmsFiles`）
  - `CustomChartInjector` ログで HoldNote `duration`/`tickTime` コンストラクタ使用が成功したか確認

## 3) BGA/BGM が差し替わらない

- プレイ開始フックで `BGAPlayerHook/BGMPlayerHook` が 1 回差し替えを試みます。
- 差し替えが遅れるか失敗する場合:
  - BGA: `VideoPlayer` をまだ見つけられていない状態の可能性（後から再呼び出しされないため、プレイ開始時点で探索に失敗すると差し替わらない場合があります）
  - BGM: 対象 `AudioSource` 選択に失敗したか、ロード失敗（`UnityWebRequest` エラー）

## 4) BGA と BGM の同期がずれ続ける

- `BGABGMSyncHook` は**短い基準間隔**でチェックし、誤差範囲に応じて 2 つの方式で補正します。
  - **小～中誤差区間**: 再生速度を調整する **Soft Sync**（飛ばず滑らかに）
  - **大誤差区間**: 時間を強制的に合わせる **Hard Sync**
- BGA または BGM のどちらかが再生中でない場合、同期は動作しません。

## 5) Score／クリアサウンドがおかしい

- カスタム譜面のスコア／終了判定は、注入されたノーツ数を `SXGTData.totalNotes`/`totalNoteWithTicks` に反映する方式で動作します。`MaxScore` 補正フックは使いません。
- クリアサウンドは MOD が差し替えずゲーム本体のまま再生します。
- **(2026-07-18 修正済み) 曲の途中でクリアサウンドが鳴っていた問題**: 原因は `totalNotes`/`totalNoteWithTicks` がカスタム譜面ではなくドナートラックのノーツ数のまま残っていたことでした。`CustomChartInjector` がノーツ注入直後に実際に注入されたノーツ数でこの値を再計算するよう修正しました。詳細は `02-systems/SCORE_SYSTEM.md` を参照してください。
  - 確認ポイント: ログに `[CustomChartInjector] 노트 개수 재계산 완료: totalNotes=..., totalNoteWithTicks=...` が出力され、その値がドナートラックではなく実カスタム BMS ファイルのノーツ数に近いか確認してください。
  - `totalNotes/totalNoteWithTicks` フィールドが見つからない旨の警告が出る場合は、ゲームビルドが変わりフィールド名が変わった可能性があります（`ReflectionMemberNames.SXGTDataMembers`）。
- **(2026-07-18) クリアサウンド差し替えコード削除**: 上記の根本原因修正後、実ゲームで `Clear_FullCombo`/`Clear_Normal` が正常タイミングで再生されることを確認しました。これに伴い `KeyBlue_Tam` 差し替えと `SoundObject.Play`/`PlayAndDestroy` フックを削除しました。
