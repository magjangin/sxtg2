[한국어](../../sxtg2%20커스텀%20리드미/02-systems/PLAY_OVERLAY.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/PLAY_OVERLAY.md) · [日本語](PLAY_OVERLAY.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/PLAY_OVERLAY.md)

> このドキュメントは韓国語版の翻訳です。

# プレイオーバーレイ（判定バー / キービューア）

プレイシーン上に IMGUI（`OnGUI`）で描画される 2 つのオーバーレイを説明します。ゲームの UI キャンバスには触れず MelonLoader の `OnGUI` コールバックから直接描画するため、ゲーム元の UI 階層への影響はありません。

- 実装: `sxtg2-mod/Features/JudgmentBarFeature.cs`、`sxtg2-mod/Features/KeyViewerFeature.cs`
- エントリーポイント: `sxtg2-mod/Main/Main.cs` の `OnUpdate()` / `OnGUI()`
- 表示有無: `SaveCustomKey/config.txt` の `EnableJudgmentBar`、`EnableKeyViewer`（設定ファイル全体の説明は `01-user-guide/INSTALL_AND_LAYOUT.md` 6 節参照）

両オーバーレイとも `AutoPlayHook.IsPlayScene` が真であり、かつポーズ状態（`ManagerPlay.Instance.isOnPause`）でないときのみ更新・レンダリングされます。このフラグは `Main.UpdatePlaySceneState()` が `ConfigValueParser.IsPlaySceneName()` で判別し、`PlayLoading` シーンは除外します。

---

## 1) 判定バー（JudgmentBar）

ノーツを叩くたびに実際の判定誤差（ms）を目盛上のティックとして残し、最後のヒット数値をテキストで表示します。

### データ出典

ゲームはノーツ判定が確定すると、すべての `PlayWidget` に判定結果をブロードキャストします。

```text
RG_PS_Judgement.TryJudgeShortNote(judgeTime, note)
  judgeTime -= userData.adjustSync / 1000      // ユーザーシンク補正適用
  -> ManagerPlay.WidgeInvoke(pw => pw.OnGetJudge((EJudges)i, note.timing - judgeTime))
```

`FastSlowMeter_OnGetJudge_Patch` がこの `OnGetJudge(EJudges, float)` を Postfix でフックし、**判定グレード（`EJudges`）** と **誤差（秒）** を受け取ります。すなわち画面に出る ms はゲームが実際の判定に使った値そのものであり、シンク補正も既に反映された値です。

符号ルールはゲーム本体 `FastSlowMeter` と同じです — **正 = FAST（早く叩いた）**、負 = SLOW。

### 判定範囲は難易度ごとに異なる

色と目盛はハードコーディング定数ではなく、ゲームが注入した実際の判定範囲に従います。`ManagerPlay.Set()` が難易度別 `JudgeBalancer.BalanceList[(int)lv]` を `RG_PS_Judgement.SetJudgeRange()` で渡し、シーン突入および曲開始（`ManagerPlay.FetchBMSToModules` Postfix）時点で `JudgmentBar.RefreshJudgeRange()` が `ManagerPlay.Instance.judgeModule.JudgeRange` を読んで ms 単位でキャッシュします。シーン遷移時には `JudgmentBar.Reset()` が履歴と範囲を初期化します。

| 難易度 | BLUESTAR | WHITESTAR | YELLOWSTAR | REDSTAR |
| --- | --- | --- | --- | --- |
| Comet | 72ms | 119ms | 170ms | 204ms |
| Nova | 54ms | 102ms | 153ms | 204ms |
| SuperNova / Quasar | 36ms | 85ms | 136ms | 187ms |

判定モジュールがまだ準備できていないフレームでは SuperNova/Quasar 基準のフォールバック値を使用します。

### 表示ルール

- ティック色: ゲームが付けた判定グレードそのまま — BLUESTAR 青 / WHITESTAR 白 / YELLOWSTAR 黄 / REDSTAR 赤
- 背景ボックス: BLUESTAR / WHITESTAR / YELLOWSTAR 境界をそれぞれ重ねて表示
- バー全体幅: REDSTAR 境界（= 判定が拾われる最大誤差）に合わせて自動スケール
- テキスト: `+32.4 ms · BLUESTAR (FAST)` 形式（小数点以下 1 桁）
- ティックとテキストは 1.5 秒かけて徐々に消えます。
- 出たばかりの判定は 0.12 秒間だけ明るく長く表示され、その後グレードの色に戻ります（v1.7.0）。位置は動きません。
- 配置: `JudgmentBarVertical=1` なら画面左側の縦バー（`x=60`）、`0` なら画面中央の横バー
- 形状: `JudgmentBarShape` で `0`（四角バー）、`1`（カプセル）、`2`（三角／ダイヤ）から選択可能。
  - 既存の `JudgmentBarCapsule=1` 設定と 100% 下位互換。
  - 三角（Triangle）形状は中央（0ms）で最も幅が広く両端（±MaxMs）誤差限界へ向かって尖るダイヤマスクテクスチャ（`GetTriangleTexture`）を生成してアンチエイリアス処理されます。
  - `JudgmentBarRangeShape`（`-1` = 追従、`0` = 四角、`1` = カプセル、`2` = 三角）設定で内側のグレード範囲ボックス（BLUESTAR/WHITESTAR/YELLOWSTAR）の形状も統一したり変えたりできます。
- 左右配置: `JudgmentBarSide` で `Left`（画面左端、余白 60px）/ `Right`（画面右端、余白 60px）/ `Center`（既定値 — 縦バーは従来通り左固定、横バーは画面中央）から選択。縦バーを `Right` にするとヒットテキストラベルも自動でバー左側に付き、画面外に見切れません。

### 今後の計画: グレード別累積判定カウンター

**計画中**: BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR の 4 グレード累積数をプレイ中リアルタイム表示するウィジェットを追加予定（判定バーのように `EnableJudgmentBar` 類のトグルでオン／オフ可能にする計画）。

- データはゲーム本体にすでに蓄積済み: `RG_PS_Judgement.JudgeCount`（`sxtg2/RhythmGame.Play/RG_PS_Judgement.cs`）が `JudgeCounter` 型（`sxtg2/JudgeCounter.cs`、`int[4]` 配列）であり、ノーツ判定ごとに `JudgeDivergence()` で `JudgeCount.AddJudge(j)` により累積される。`JudgeCount[(int)EJudges.BLUESTAR]` のようにグレード別に直接読める。
- ゲーム本体には REDSTAR（ミス）のみリアルタイム表示する `RedStarCounter`（`sxtg2/RhythmGame.Play/RedStarCounter.cs`、`PlayWidget` 継承、`"Red : N"` テキスト）があり、BLUESTAR/WHITESTAR/YELLOWSTAR 用ライブウィジェットは無い — 新ウィジェットはこの 4 グレードすべてを扱う拡張版という位置づけ。
- 実装方針は `JudgmentBar` のように `OnGUI` で直接描画する方式が有力。データソースは `FastSlowMeter_OnGetJudge_Patch`（同ファイル、`RG_PS_Judgement.JudgeDivergence` フック）を流用するか、`RG_PS_Judgement.Instance.JudgeCount` を毎フレーム直接読む形になる。

### 精度の限界（ゲーム本体の仕様）

`ManagerPlay.CurTime` はオーディオクロックではなく `Time.time` ベースで計算され（`CurTime = Time.time - SumPausedTime - playSceneStartTime`）、キー入力も `Update` ポーリングで処理されます。よって判定時刻の分解能はフレーム単位（60fps なら約 16.7ms）に量子化されています。表示される ms は「ゲームが付けた判定と同じ値」という意味で正確であり、物理的な絶対誤差ではありません。

### 重複登録防止（`BindingFlags.DeclaredOnly`）

`OnGetJudge` は `WidgeInvoke` を通じて**すべての `PlayWidget` にブロードキャスト**されます。過去には `JudgeTextViewer` が 2 引数版をオーバーライドしていなかったため、継承された `PlayWidget.OnGetJudge(EJudges, float)` ベースメソッドも同時に引っ掛かり 1 ヒットが複数回登録され得ました。v1.5.0 で `FastSlowMeter_OnGetJudge_Patch.TargetMethods` に `BindingFlags.DeclaredOnly` を追加し、`FastSlowMeter.OnGetJudge(EJudges, float)` のみが単一フックされるよう修正されました。

---

## 2) キービューア（KeyViewer）

プレイシーン下部中央に 7 レーンのリアルタイム入力状態を表示します。

### レーン構成

画面左 → 右の順で `LT LL L GATE R RR RT`（`SixtarInput.RhythmGame_*`）です。ゲーム内部レーンインデックス（`LaneIndex`）とは順序が異なり、キービューアは画面配置順に従います。

### キーラベル

`UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()` から実際の `KeyCode` を読み込むため、ゲーム設定でキーをリマッピングするとラベルも追従します。シーンが変わると `KeyViewer.Reset()` でキャッシュをクリアし、次のポーリングで再読込します。

ラベルは `Alpha1` → `1`、`Space` → `SPC`、`LeftShift` → `LSFT` のように短縮表示し、バインドが `KeyCode.None` のレーン（例: 未使用の GATESUB）は `-` と薄く表示します。

### 入力検知

`Main.OnUpdate()` で `KeyViewer.Poll()` が `Input.GetKey()` で直接ポーリングします。ゲームの `ManagerPlay.LaneTouchStates` を使わない理由は、その値がポーズ中（`isOnPause`）やゲート未開放（`gear.IsGateOpened == false`）状態で更新されずキーを押しても false のままになるためです。キービューアは物理入力をそのまま見せる方が適切です。

### 表示ルールおよび色カスタマイズ

- キーを押すとすぐに点灯します。離すとすぐに暗くなり、残りの光が 0.12 秒かけて消えます（v1.7.0）。
- ボックスサイズ `44×44`、間隔 `6`、画面下端から `56px` 上
- `config.txt` でカスタム色を指定可能:
  - `KeyViewerPressedColor`: 通常ノーツキー入力時の背景色（既定 `#26BFD9D9` / シアン）
  - `KeyViewerNormalColor`: 未入力状態の背景色（既定 `#141414A6` / 半透明ダーク）
  - `KeyViewerGatePressedColor`: 中央 GATE キー入力時の専用背景色（既定 `#FF4081E6` / マゼンタ）
- 対応カラー書式:
  - HEX コード: `#00FFCC`、`#26BFD9D9`
  - RGBA 数値: `255,128,0`、`0.15,0.75,0.85,0.85`
  - **韓国語色名**: `시안`（シアン）、`마젠타`（マゼンタ）、`노랑`（黄）、`빨강`（赤）、`파랑`（青）、`초록`（緑）、`흰색`（白）、`검정`（黒）、`주황`（オレンジ）、`보라`（紫）、`분홍`（ピンク）、`하늘색`（水色）、`민트`（ミント）等
- 描画順上、判定バーより後に描かれるため重なった場合はキービューアが前面に来ます。（既定座標では重なりません — 縦判定バーとはウィンドウ `868×500` 未満、横判定バーとはウィンドウ高さ `224px` 未満のときのみ重なります。）
