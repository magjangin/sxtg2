[한국어](CURRENT_STATUS.md) · [English](CURRENT_STATUS.en.md) · [日本語](CURRENT_STATUS.ja.md) · [简体中文](CURRENT_STATUS.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# 現在の状況

基準日: 2026-12-17（v1.6.2）

> **リポジトリ区分案内:** このリポジトリ（`magjangin/sxtg2`）は **レガシー Mono ビルド（Unity `2020.3.9f1`）** 専用です。  
> 2026-11-06 のゲームの IL2CPP 移行以降に対応する現行リポジトリは **[magjangin/sxtg2-update](https://github.com/magjangin/sxtg2-update)** です。

## 2026-12-17: v1.6.2 フルコース 5 回監査・安定化

- 1 回目: BGM 読み込みコルーチン `_isLoading` 固着防止、プレビュー失敗時のメニュー BGM 復旧、アルバムフォルダ単位の例外分離、判定バー・オールパーフェクトパッチ対象の重複除去、起動時 Unity バージョンガード。
- 2 回目: `.gitattributes`（バッチファイルの CRLF チェックアウト）、`build.bat`/`build-release.bat` のスクリプト位置ベースパス、判定グレード名ベース解決（`BLUESTAR` 等）、マラソン自動進行の例外ガード、BMS キャッシュキーへのファイルサイズ追加。
- 3 回目: BMS ファイル I/O 例外分離とキャッシュ上限（64 件）、`AtomicFile` 失敗時の `.tmp` クリーンアップ、スプライト再初期化時の破棄・ジャケット mipmap 無効化、`CustomChartInjector` null ガード、ロジックテスト 3 件追加（計 26 件）。
- 4 回目: カスタム BGM `AudioClip` ネイティブリーク防止、`UpdatePlaySceneState` 例外分離とシーン離脱時のメディアフラグ整理、`GameplayHooks`・`LaneCoverHook`・`NoteVisualHooks` の null／ゼロ除算／OnGUI ガード。
- 5 回目: 選曲プレビュー `AudioClip` ネイティブリーク防止とストリーミング化、BMS 探索の決定論的ソート、マラソン／カスタムスキン／判定バーの防御ガード、`v1.6.2` バージョン・ドキュメント同期。
- すべて Release x64 ビルド警告 0・ロジックテスト 26 件合格まで確認済み。**ゲーム起動確認は行っていません。**

## 2026-12-17: v1.6.1 設定・オーディオ・マラソンの安全性

- 設定値 `NaN`/`Infinity` ブロック、カンマ区切り RGBA 色パースの `TryParse` 化、プレビュー null ガード、マラソン結果参照整理、BMS／トラック情報の UTF-8 明示。ロジックテスト 23 件合格。

## 2026-12-17: v1.6.0 STOP・3 桁 BPM 対応およびパーサ不具合 2 件修正

- 3 文字 STOP/BPM キーのデータ分割エラーとヘッダ行がノーツとして読まれていた問題を修正しました（`BmsParser`）。
- ロジックテスト 23 件合格、Release x64 ビルド確認済み。ゲーム起動確認は行っていません。

## 現在の結論

レガシー Mono 用 v1.6.2（フルコース 5 回監査・安定化・リソースリーク防止・ロジックテスト 26 件）までリリース済みです。以下の v1.5.0 記録は当時の結論です: レガシー Mono 用 v1.5.0 の監査・安定化・リリース整理を完了しました。PR #8（パッチ分離・カスタム楽曲記録保護・BMS 変速対応・ボトルネック整理）マージ後、コード／性能修正、レガシー診断フック削除、回帰テスト 21 種合格、および Release x64 ビルドを確認しました。

## 検証済み状態（v1.5.0）

- `dotnet run --project "sxtg2.LogicTests\sxtg2.LogicTests.csproj" --configuration Release` 21 件合格（失敗 0）
- `MSBuild` `Release|x64` ビルド成功（`sxtg2-mod\bin\Release\sxtg2.dll`、エラー 0）
- 不要な追跡対象成果物（`list_managed_games.txt`、`clean.bat`、`release/`、`tools/merge_partial_classes.py`）の整理完了

## 2026-11-30 追加: v1.5.0 パッチ分離、BMS 変速／変拍、安定化およびリリース整理

- **PR #8 反映および補完**:
  - `SafePatcher` によるパッチクラス単位の分離適用（`[assembly: HarmonyDontPatchAll]`）。
  - `CustomPlayState` + `ManagerResult.trackData` チェックによるカスタム楽曲ランキング／記録保存の二重ブロック。
  - `BmsParser.BmsTimeline`: `#mmm02` 拍子変化、`#mmm03`/`#mmm08` BPM 変化、2 パス構築による `#mmm08` 以降の `#BPMxx` 定義対応、`data.Trim()`、同一拍の安定タイブレーク、最小 BPM `>= 1f` クランプ、累積時間表 + 二分探索 `O(log B)`。未使用の `ParseBmsFile(string)` を削除。
- **ゲームプレイ／オーバーレイ／リソース修正**:
  - `CustomChartInjector`: 未完成ロングノーツ（`Length <= 0f`）を `ShortNote` にダウングレード（未完成の `Open` ノーツはスキップ）し `CheckHoldTick` の `NullReferenceException` を防止。
  - `Main`: `IsPlayScene` から `PlayLoading` を除外、`ManagerPlay.Instance.isOnPause` 中は判定バー／キービューアを非表示、シーン遷移時に `JudgmentBar.Reset()` 呼び出し。
  - `JudgmentBarFeature`: `TargetMethods` に `BindingFlags.DeclaredOnly` を追加（重複登録を除去）、テクスチャキャッシュ整理時に `Destroy`、`RefreshJudgeRange()` を曲開始（`FetchBMSToModules`）およびシーン読み込みへ移動。
  - `GameplayHooks`: `NoteSwayHook` 減衰終了時に `BaseX` を復元、`LaneCoverHook` の `ClipResult`/`LaneDistances` を `readonly struct` 化 + `LaneCover` キャッシュ、`AutoPlayHook` の `judgeInputEnabled`/`initialized` 一致とフィールドキャッシュ、`SafeReflect` の遅延バインディングで `.cctor` の `TypeInitializationException` を防止。
  - `CustomMarathonFeature`: `lastSelectedSongIndex` への `CUSTOM_<hash>` 記録を削除、`UpcomingAfter` の LINQ 割り当てを削除、シーン遷移ラムダに例外／null ガード追加。
  - `AudioHooks` / `MusicSelectFeature` / `CustomNoteLoaders`: `new Uri(Path.GetFullPath(...)).AbsoluteUri` 使用、`LoadImage` 失敗時に `Texture2D` を `Destroy`、2026-08-03 のシイ（Shii）診断フック 4 種（`OpenConfirmWindowPostfix`、`InstantiateOperatorCharacterPostfix`、`OperatorCharacterHook`、`ManagerResultHook`）を削除。
  - `ModHelpers`: `_logLevelEntry` を `MelonPreferences_Entry<int>` に変更、`JudgmentBarShape` 範囲（`0..2`）を分離検証、`SetCustomNotesFromInventory` にアトミック保存（`AtomicFile`）、`RewriteConfigValues` に存在ガード、未使用の `ModLog` デッドコードを削除。
  - ビルド: `sxtg2.csproj` の `$(GamePath)` 対応、`build.bat` / `build-release.bat` の `/p:Platform=x64` 修正。

## 2026-10-12 追加: インベントリカスタムノーツスキン、フェードイン／アウト、設定ファイルセクション化（v1.4.0）

- **インベントリ「カスタムノーツ」項目**（`Features/CustomNoteSkinFeature.cs`）: `CustomNotes` にノーツ PNG があると、ゲーム内インベントリのノーツスキン一覧の末尾に項目が追加され、選ぶと `CustomNotes=1`、別スキンに移ると `CustomNotes=0` を `config.txt` に書き込みます。ゲームはスキン ID でノーツプレハブ・ヒットエフェクトを探すため、`userData.noteSkin` にはカスタム ID を残さずベーススキン `Default` を入れます（MOD を消してもセーブが壊れません）。名前（KR/JP/EN）・サムネイル（`Thumbnail.png`）・プレビューノーツ・選曲確認ウィンドウ表示まで対応。詳細: `02-systems/NOTE_SYSTEM.ja.md`「インベントリノーツスキン項目」。
- **フェードイン／フェードアウト**（ユーザー要望によりサドゥン／ヒドゥンと分離した独立項目）: `FadeIn`（オン）・`FadeInStart`（現れ始める位置 %、既定 100）・`FadeInLength`（透明→不透明の長さ %、既定 20）、`FadeOut`・`FadeOutStart`（消え始める位置、既定 20）・`FadeOutLength`（既定 20）。位置は判定線 0% ～ 画面端 100%。サドゥン／ヒドゥンとの合成ルールは `Helpers/LaneCoverBand.cs`（同じ側ならより多く隠す境界が優先）。同じ `RectMask2D` の `softness` をフェード長の 2 倍に設定（シェーダが `softness/2` 内側でアルファ 1）。`softness` は上下共通のため、ノーツの頭が近い側の境界幅を使います（両境界に同時に掛かる長いホールド本体は遠い側のぼかし幅が異なる場合があります）。`FadeIn`/`FadeOut` は `Sudden`/`Hidden` 同様、ゲーム起動ごとに 0 に戻りますが位置・長さは保持されます。可視区間が 10% 未満ならフェードを無効化します。（同日先に作った長さのみの `SuddenFade`/`HiddenFade` 方式はリリース前にこちらへ置換。）
- **設定ファイルのセクション化**（ユーザー要望「設定ファイルの細分化」）: `config.txt` を `# ===== [プレイ] =====` のような 10 セクション（プレイ、判定バー、キービューア、ノーツ揺れ、ノーツスピードカオス、カスタムノーツスキン、サドゥン／ヒドゥン、フェードイン／アウト、カスタム楽曲マラソン、診断）に分割。旧形式ファイルはゲーム起動時に値を保ったままセクション形式へ書き換え、元ファイルを `config.txt.bak` として残します。不足項目も同様の方法で補完します（起動時のみ — 曲ごとの再読み込み時はエディタ保存中のファイルを上書きしないよう実施しません）。未知の設定名は警告します。
- リファクタリング: 設定ごとに別管理していた 4 箇所（読み込み if-else チェーン、既定ファイルテンプレート、不足項目追記、再読み込み比較スナップショット）を `SaveCustomKeyConfig.Sections` 表 1 つ（キー・別名・コメント・読込・書込）に統合。新設定は表に 1 行足すだけ。`config.txt` の 1 行書き換えは `RewriteConfigValues` を使用（起動時のサドゥン／ヒドゥン／フェードオフ化とインベントリ `CustomNotes` 保存が共用）。`NoteSpriteHook.ApplyCustomSkin` を分離しプレイ・プレビューノーツで共用。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 12 件合格（`LaneCoverBand` 5 件追加）。パッチ対象シグネチャ（フィールド・引数名）をインストール済みゲームの `Assembly-CSharp.dll` から `ilspycmd` で確認。ビルド済み DLL の `BuildConfigText` をユーザーの現在値で実行し生成内容を確認（値維持、`JudgmentBarCapsule` → `JudgmentBarShape`）。
- **インゲーム確認（08:53 実行ログ）**: `config.txt` がセクション形式に変わり `config.txt.bak` が生成、値も維持（`.bak` との差分は `JudgmentBarCapsule` → `JudgmentBarShape`/`JudgmentBarRangeShape` と新フェード項目のみ）、警告・エラー 0 件。インベントリに「カスタムノーツ」項目追加、カーソル移動ごとの `CustomNotes=0/1` 保存ログ確認。**未確認**: プレビューノーツ外観、確認ウィンドウ表示、フェードイン／アウト画面。
- ユーザー要望によりユーザー `config.txt` の `CustomMarathon` を 0 に戻しました（サドゥン／ヒドゥン／フェード／マラソンすべてオフ；コード既定値もすべてオフ）。
- 参考（既存動作）: 起動ログに「設定ロード完了」が 2 回出ます。`JudgeScoreMaxHook` がパッチ適用中に `EnsureInitialized()` で先に読み込み、`Main.OnInitializeMelon` が `Initialize()` でもう一度読むためです。結果は同じなのでそのままにしています。

## 2026-10-11 修正: カスタム楽曲マラソンの順番をランダムに（v1.3.1）

- ユーザー意図: マラソンは「決められた順番ではなく、ランダムかつ重複なしで」回るモード。v1.3.0 は曲リスト順（選んだ曲から循環）だった → 選んだ曲を 1 番目に固定し、残りをマラソン開始ごとに Fisher–Yates でシャッフル（`System.Random`）。重複なしは従来通り ID ベース dedupe + 1 回ずつ進行で保証。開始ログはランダム順を出力。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 7 件合格。実ゲームで順番が混ざるかは**未確認**。

## 2026-10-11 追加: サドゥン／ヒドゥン、カスタム楽曲マラソン（v1.3.0）

- **サドゥン／ヒドゥン**（`Sudden`/`Hidden`、%、既定 0）: 各ノーツルートに `RectMask2D` を付け、レーン上部（サドゥン）または判定線側（ヒドゥン）をクリップします。アルファではなくクリッピングを使うためホールド本体も境界で半分隠れます。境界は `LaneCoverSoftness`（既定 24px）でぼかします。レーン長は判定線～画面端基準。詳細: `02-systems/NOTE_SYSTEM.ja.md`「サドゥン / ヒドゥン」節。
- **カスタム楽曲マラソン**（`CustomMarathon`、既定 0）: カスタム曲を始めるとリザルト画面の Enter で選曲リストではなく次のカスタム曲を即座に開始（`ManagerResult.BackToMusicSelect` Prefix → `PlayLoading` シーンを元 `MoveToPlayLoadingScene` と同じ手順で直接開く）。全カスタム曲を 1 回ずつ回るとリストへ戻ります。リザルト画面の Esc（バニラ未使用キー）で中断、ポーズメニューからリストに戻っても中断。`CustomMarathonAutoNext` 秒で自動進行可能。通常フローが送るサーバー再生回数リクエスト（`IncreaseTrackPlayCount`）はマラソンでは送信しません。新規ファイル: `Features/CustomMarathonFeature.cs`。
- ユーザーのゲームフォルダ `config.txt` に両機能項目を追加済み（`CustomMarathon=1`、`Sudden=0`、`Hidden=0`）。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 7 件合格、ゲーム `Mods/` へ配置完了（Debug ビルド）。実ゲーム確認**未完了** — 確認事項: (1) `Sudden=30` でレーン上 30% からノーツが現れ、ホールド本体が境界で切れるか、最初のノーツで `[LaneCover]` ログが出るか (2) カスタム曲リザルト画面 Enter → 次曲ロード、最終曲完走後のリスト復帰、Esc 中断。
- **1 次実ゲームフィードバック反映**: 「次の曲名通りに行かずランダムに見える」との報告 → ログ上は正常順（`il vento d'oro` → `Lovely`、次 `MARENOIA`、各曲 `music.ogg`/`video.mp4` ロード確認）。順番が画面に見えないことによる混乱と判断し、(1) リザルト画面に次曲以降 2 曲まで表示、(2) ローディング画面上にマラソン進捗・曲名バナー表示、(3) 開始時に全順番をログ出力。「サドゥン／ヒドゥンが効かない」のは config が `Sudden=0`/`Hidden=0`（オフ）だったため — テスト用に 30/20 設定。
- **2 次フィードバック**: 30/20 をオンにするとノーツが丸ごと見えなくなる（「ブラインド」）。ログ上シェーダ（UI/Default）はクリップ対応、帯計算時点の判定線が実際より大幅に下（レーン展開アニメーション中に生成）→ パディングを毎フレーム再計算に変更、判定線は shortNote 親空間基準、計算失敗時は隠さない、判定線移動ログ追加。実ゲーム再確認**未完了**。
- **3 次フィードバック**: 依然ブラインド。ログ上判定線は動いておらず（アニメーション仮説棄却）。`UnityEngine.UI` をデコンパイルし真因を特定: `RectMask2D.PerformClipping` がクリップ帯とマスク自身の矩形が重ならないと子要素を全カリング → ノーツルート矩形（レーン底部の点）と帯が重ならず全消滅。修正: ルート矩形を縦に伸ばしピボット補正（子位置不変）、判定線は画像中心 − 残り落下距離、マスクが実際使うキャンバス（リフレクション）・`mask.canvasRect` 使用、`LaneCoverDebug` オーバーレイ + 階層診断ログ。→ **実ゲーム確認完了**（ユーザー: 「やっとうまく動いた」、デバッグ線が実判定線と一致）。
- **4 次補正**: 診断ログ上ギアが透視カメラキャンバス内で z = 1256 の奥行きにあり、キャンバス座標の「100%」が画面端ではなく画面 y 約 206px だった（サドゥン 30% が実画面レーンの約 57% を隠していた）。比率をカメラ投影後の実画面ピクセル基準に変更。階層診断ログは `LaneCoverDebug=1` 時のみに限定。→ 実ゲームログで確認: 判定線 y 484、サドゥン境界 y 145、ヒドゥン境界 y 387（予測一致）、失敗警告 0 件。
- **起動時のサドゥン／ヒドゥン初期化**（ユーザー要望）: MOD ロード時に `Sudden`/`Hidden` を 0 に戻し `config.txt` の 2 行も 0 に書き換え（曲突入ごとに設定を再読み込みするためファイル修正が必要）。ゲーム起動後に上げればそのセッション中は有効。ユーザー config は `LaneCoverDebug=0`、`Sudden=0`、`Hidden=0` に整理。
- **マラソン実ゲーム確認状況**: 1 → 2 → 3 連続遷移確認（23:26 セッション、末尾から先頭への循環含む、各曲の譜面・BGM・BGA 正常ロード）。Esc 中断、完走画面、自動進行、ポーズ中断は**未確認**。
- **未解決イシュー**: ユーザー報告「譜面が少しおかしい」（具体症状未確認）。15 譜面とも変拍（02）・変速（03/08）・STOP（09）を使っていないためパーサの変速未対応が原因ではない。

## 2026-10-11 追加: カスタムノーツスキンのオン／オフ（`CustomNotes`）（v1.2.0）

- **追加内容**: `config.txt` の `CustomNotes`（別名 `EnableCustomNotes`、既定値 1）でノーツスキン適用の有無を選択。0 なら `NoteSpriteHook.GeneratePostfix` が即座に抜けてスプライト差し替えもレンダラー復元（`SetNativeSize`）も行いません（バニラ同一）。他設定同様プレイシーン突入時に再読込されるため、起動したまま次曲から反映。
- 既存 `config.txt` に項目が無ければ `AppendSectionsMissingFrom` が末尾へ自動追記。ユーザーゲームフォルダの `config.txt` には直接 `CustomNotes=1` を追加済み。
- 併せて修正したドキュメント: `INSTALL_AND_LAYOUT.md` 6 節の「設定はゲーム起動時に 1 回読み込み」記述が v1.1.0（プレイシーン突入時再読込）以降誤りだったため修正。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 7 件合格、ゲーム `Mods/` へ配置完了。実ゲーム確認**未完了** — `CustomNotes=0` にして曲に入るとデフォルトノーツに戻るのが正常。

## 2026-10-11 修正: ノーツスキン（`CustomNotes`）がどのノーツにも適用されなかった問題（v1.2.0）

- **症状**: 2026-07-18 に InventoryPopup から移植したノーツスキン機能がゲーム内で表示されない。起動ログでは `CustomNotes` の PNG が正常ロードされているが（`blue`、`red`）、実際のノーツはすべてデフォルトスプライトのままだった。
- **原因**: 移植直後（`14fe077`）は InventoryPopup と同じルールだったが、v0.1.3 コミット（`12348f5`）でファイルを `Loaders/CustomNoteLoaders.cs` へ統合した際にマッチング規則が変わりデグレ。
  - `ExtractNoteType` が「ノーツ名に `_blue` が含まれるか」ではなく「1 つ目のアンダースコア後から 2 つ目まで」を切り出す方式に変化。実際のノーツ名は `_Blue(Clone)` のため `Blue(Clone)` が抽出され、どの PNG 名とも合わず `shortNote` が常に null だった。
  - 終点ノーツ／ホールド本体もドキュメント規則（`BlueTail`/`TailBlue`/`Tail`/`TailNote`、`BlueHold`/…）ではなく `blue_tail`/`tailNote` を探し、無ければメインノーツにフォールバック（本来フォールバック無し）するようになっていた。
  - Gate → Blue フォールバックも抜けていた。
- **修正**: `CustomNoteSpriteLoader` のマッチング規則を InventoryPopup 原版およびドキュメント（`INSTALL_AND_LAYOUT.md` 5 節）の規則に戻した。ノーツタイプは `_blue`/`_red`/`_gate` 含有（大文字小文字無視）で判定し、終点／ホールドは `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 共用名の順で探して無ければ原版を維持。`NoteSpriteHook` は抽出済みタイプを渡すよう整理。ドキュメントの実装ファイルパスも統合後基準に更新。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 7 件合格、ゲーム `Mods/` へ配置完了。実ゲーム確認**完了**（ユーザー確認）— 現在 `CustomNotes` には `blue.png`/`red.png` のみがあるため、LL/RR（青）・ゲート（青フォールバック）・LT/RT（赤）ノーツが変わり、L/R（白）ノーツとホールド終点／本体はデフォルトのままが正常。

## 2026-08-03 追加: MusicSelect 確認画面 Enter フローおよびシイ（Shii）キャラクター調査

- **調査内容**: 選曲画面で Enter（`SixtarInput.A`、キーボード `KeyCode.Return`）を押した際に実際に呼ばれるメソッドチェーンを診断用 Harmony フックで実ゲーム追跡。
- **確認された呼び出しチェーン**:
  ```text
  InputListenerForPC.Update()
   -> ManagerMusicSelect.<GetKeyMap>b__77_6() (キーマップデリゲート)
   -> ManagerMusicSelect.OpenConfirmWindow(bool willFetchKey = true)
   -> ConfirmWindow.ActiveCharacterLayer(willFetchKey)
   -> characterLayer.SetActive(willFetchKey)
  ```
  `OpenConfirmWindow` の `willFetchKey` パラメータ 1 つが `FetchKeyMap()` 呼び出し有無、`Startable`、`ActiveCharacterLayer` の 3 箇所に同時に影響する（チュートリアル等で `false` で呼ばれるとシイがオフのまま確認画面だけ出る — `ManagerMusicSelect.cs:209`）。
- **シイ（Shii）キャラクター確認**: `confirmWindow.characterLayer`（「Operator Layer」オブジェクト）配下に `SHII_MODEL_211103` という Live2D Cubism モデルが常に子として存在（エディタで事前配置されており、実行時に `Instantiate` されるわけではない）。`ActiveCharacterLayer` はこのオブジェクトを `SetActive` でオンオフするだけで、有効化後のまばたきや物理揺れは Live2D SDK の `CubismUpdateController` が `LateUpdate()` で `ICubismUpdatable` コンポーネント（`CubismEyeBlinkController`、`CubismPhysicsController`、`CubismExpressionController` 等）を集めて自律駆動する — ゲームロジックとは無関係。
- **アセットの実位置**: AssetBundle ではなく Unity `Resources` システムにある。`Assets/Resources/L2DCharacter/SHII_MODEL_211103/` フォルダに `.moc3`/`.model3n`/テクスチャと `IDLE`/`CLEAR_1`/`CLEAR_1_JP_0~2`/`CLEAR_2_FC`/`CLEAR_2_PB`/`CLEAR_IDLE`/`FAILED`/`FAILED_IDLE` モーションファイルが入っている。ビルドファイル基準で `resources.assets` にコンパイルされており、`level8`（MusicSelect シーン）と `level12`（Result シーン）の双方にインスタンスが存在 — 確認画面だけでなくリザルト画面でも同モデルでクリア／失敗リアクションを見せる構造。
  （参考: `ManagerMusicSelect.instantiateOperatorCharacter(opCharID, opCharLayer)` は `Resources.Load<GameObject>("Rhythm Game Part/Operators/" + opCharID)` パスを使うが、シイの実パス `L2DCharacter/...` とは別のローダーと見られ、今回一度も呼び出しログが出なかった — シイはこの経路を通らない。）
- **診断用に追加していたフック（v1.5.0 で削除完了）**: `Features/MusicSelectFeature.cs` の `ManagerMusicSelectHook.OpenConfirmWindowPostfix`（+`LogCharacterLayer`/`LogHierarchy`）、`InstantiateOperatorCharacterPostfix`、`OperatorCharacterHook`（`SetUp`/`ShowDialogue`）、`ManagerResultHook` は v1.5.0 で削除されました。
- **検証**: `dotnet build` 成功（警告 0）、ゲーム `Mods/` 配置完了、実ゲームログで上記すべて確認。

## 計画中: カスタムシイ（Shii）Live2D モデル差し替え

- 確認画面／リザルト画面に出るシイ（`SHII_MODEL_211103`、`Assets/Resources/L2DCharacter/SHII_MODEL_211103/`）を別 Live2D モデルに差し替える計画。
- このモデルはコードから `Resources.Load` で動的ロードされるのではなく `ConfirmWindow.characterLayer` フィールドにシーン段階で事前配置されているため、差し替えるには (a) 同じフォルダ構成・ファイル名でリソースファイル自体を置換するか (b) `ConfirmWindow.characterLayer` が指すオブジェクトをフックで別プレハブに差し替えるかのいずれかが必要。`.moc3`/テクスチャ/モーション一式を維持したまま中身だけ変える (a) の方がコード変更なしで済む最も簡単なルートと見られる。
- まだ着手前 — 調査のみ完了した状態。

## 2026-08-03 追加: 判定バー三角（Triangle）形状オプションおよびグレード別範囲ボックス拡張

- **追加内容**:
  - `JudgmentBarShape`（0 = 四角バー、1 = カプセル、2 = 三角／ダイヤバー、既定 0）— 従来の `JudgmentBarCapsule=1` と 100% 下位互換。
  - 三角（Triangle）形状は中央（0ms 基準線）で幅が最も広く、両端（±MaxMs）誤差限界へ向かって尖るダイヤ／二等辺三角形マスクテクスチャ（`GetTriangleTexture`）を生成してアンチエイリアス描画。
  - `JudgmentBarRangeShape`（-1 = 背景トラック形状に追従、0 = 四角、1 = カプセル、2 = 三角、既定 -1）— 背景トラックだけでなく内部の判定範囲ボックス（BLUESTAR/WHITESTAR/YELLOWSTAR）にも指定形状を統一／個別適用。
  - `JudgmentBarSide`（`Left`/`Right`/`Center`、既定 `Center`）— 判定バーを画面左右端（余白 60px）に配置するか、従来既定位置（縦＝左固定、横＝中央）を維持。
  - **キービューア色カスタマイズ（`KeyViewerPressedColor`、`KeyViewerNormalColor`、`KeyViewerGatePressedColor`）**: 通常入力背景／未入力背景／中央 GATE キー専用押下色を設定可能に。`#RRGGBB`、`#RRGGBBAA`、`R,G,B,A` 数値のほか **韓国語色名**（`시안`、`마젠타`、`노랑` 等）のパースにも対応（`ParseColorSetting`）。
  - **リザルトシーン オペレーターレイヤーロギング（`ManagerResultHook`）**: `RhythmGame.Result.ManagerResult` 突入時にオペレーター関連フィールド、シーン内 `Operator Layer` / `characterLayer`、Live2D モデル（`SHII_MODEL_211103`）および `OperatorCharacter` 階層構造（`LogHierarchy`）を詳細診断ログ出力。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 6 件合格、`Mods/sxtg2.dll` 配置完了。画面外に見切れない（`labelOnLeftOfBar` 分岐）。
- カプセル形状は `JudgmentBarFeature.cs` の `GetCapsuleTexture(w, h)` がサイズ別アルファマスクテクスチャを生成・キャッシュする方式で実装（スタジアム形状、半径 = `min(幅,高さ)/2`、ピクセル中心と線分間の距離で 1px アンチエイリアス）。中央線とヒットティックは常に細い直線のまま。
- **バグ修正**: 既存インストールの `config.txt` に `JudgmentBarCapsule`/`JudgmentBarSide` キーが無くても自動追記されない問題があった（`AppendSectionsMissingFrom` に未登録だった — `MaxScore`/`NoteSway`/`NoteSpeedChaos` のみ対象だった）。両キーを登録し、次回起動時から末尾に自動追記されるよう修正。
- **検証**: `dotnet build` 成功（警告 0）、`sxtg2.LogicTests` 6 件合格、`Mods/sxtg2.dll` 配置完了。実ゲーム確認**未完了** — カプセル形状／左右配置・既存 `config.txt` 自動追記のプレイ確認が必要。
- 詳細: `02-systems/PLAY_OVERLAY.ja.md`、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`

## 計画中: グレード別累積判定カウンター（BLUESTAR/WHITESTAR/YELLOWSTAR/REDSTAR）

- 判定バー（`JudgmentBar`）のようにプレイ中リアルタイムで 4 グレードの累積数を表示するウィジェットを追加予定。
- データはゲーム本体の `RG_PS_Judgement.JudgeCount`（`JudgeCounter`、`int[4]`）にすでに蓄積されており、本体には REDSTAR（ミス）のみリアルタイム表示する `RedStarCounter` ウィジェットがある — これを 4 グレードすべてに拡張する構想。
- 詳細（コード箇所、実装方針）: `02-systems/PLAY_OVERLAY.ja.md` の「今後の計画: グレード別累積判定カウンター」節を参照。

## 2026-07-27 追加: ノーツスピードカオス（`NoteSpeedChaos`）

- **追加内容**: ノーツごとに落下速度倍率を変えるチャレンジ機能（`NoteSpeedChaosHook`）。`NoteSpeedChaosPerLane` で「ノーツごと」（完全カオス）と「レーンごと」（同レーン内では順序維持）を選択可能。既定はオフ。
- ノーツ同士が追い越し合うのは**意図された動作**。正常な SV（累積距離関数ベース）とは異なり、カスタム曲では BPM 変化を使わないため SV は未実装。
- ホールドはヘッドと長さに同倍率を掛け、テールを `ヘッド + 長さ` で再計算して本体が倍率分伸びるようにする。マスクを動かしたため `holdTexture` オフセット補正も再適用。
- `NoteGenerator` が速度に関係なく固定 3 秒前にノーツを生成するため、倍率 1 未満のノーツはそのままでは画面内側から突然出現する。`NoteGenerator.Start` Postfix で `notePreGenerateTime` を `3 / 最低倍率` に延長して解決（`private readonly` だがインスタンスフィールドのためリフレクションで書込可能）。
- **検証**: `dotnet build` 成功（警告 0）、ロジックテスト 6 件合格、ゲーム `Mods/` 配置完了。実ゲーム確認**未完了** — 既定倍率範囲（0.6～1.8）が適切かプレイ調整が必要。
- 詳細: `02-systems/NOTE_SYSTEM.ja.md`（「ノーツスピードカオス」節）、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`（6 節）

## 2026-07-27 追加: ノーツ揺れ演出（`NoteSway`）

- **追加内容**: ノーツが雪片のように左右へ揺れながら落ちてくる視覚効果。`Hooks/GameplayHooks.cs` の `NoteSwayHook` が `RG_NoteObject.CalculatePosition` Postfix で**ルート RectTransform** の x をずらす。config の `NoteSway` で有効化、既定はオフ。
- 子（`shortNote`/`holdMask`/`tailNote`）ではなくルートを動かす理由: ホールド本体は単一 RectTransform のため S 字に曲げられず、`holdMask` だけ動かすと `holdTexture` が相対的にずれて模様だけ逆に滑って見えるため。ルートを動かせばヘッド・本体・テールが一体で動く（最新ゲームバージョンの演出も硬い棒が丸ごと動く形であることをユーザーが確認）。
- 揺れは曲進行時間基準のサイン波で、位相は `Timing` をシードに分散（決定論的 — リトライしても軌跡が同じ）。減衰を有効にすると判定線付近で振幅が 0 に収束。
- 判定は `Note.timing` と時間のみを比較するため精度に影響しない。
- **検証**: `dotnet build` 成功（警告 0）、ロジックテスト 6 件合格、ゲーム `Mods/` 配置完了。実ゲーム確認**未完了** — `Lane` プレハブに `RectMask2D` があると振幅大のときノーツが切れる可能性があり、実画面を見ながら調整が必要。
- 詳細: `02-systems/NOTE_SYSTEM.ja.md`（「ノーツ揺れ演出」節）、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`（6 節）

## 2026-07-27 追加: 設定ファイルでのスコア上限指定

- **追加内容**: `SaveCustomKey/config.txt` の `MaxScore` 項目で満点基準値を指定可能に。新フック `JudgeScoreMaxHook`（`Hooks/GameplayHooks.cs`、Harmony Transpiler）が `RG_PS_Judgement.Update()` / `CalculateJudgeScore(float)` にリテラル埋め込みされた `1000000f` を置換。
- 定数を書き換えず `GetMaxScore()` 呼び出しに置換するため、設定読込とパッチ適用順に関わらず常に最新設定値を参照。`MaxScore` が既定値なら `Prepare()` が `false` を返しパッチ自体を当てない。
- 旧バージョンの `config.txt` に `MaxScore` が無ければ末尾へ自動追記。
- **検証**: `dotnet build` 成功（警告 0）、ロジックテスト 6 件合格、ゲーム `Mods/` 配置完了。実ゲームで上限が変わるかは**未確認** — 値を変えてのプレイ確認が必要。
- 詳細: `02-systems/SCORE_SYSTEM.ja.md`（「スコア上限設定」節）、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`（6 節）

## 2026-07-26 追加: プレイシーン キービューア（v0.1.4）

- **追加内容**: プレイシーン下部中央に 7 レーン（`LT LL L GATE R RR RT`）のリアルタイム入力状態を表示するオーバーレイ。新規ファイル `Features/KeyViewerFeature.cs`、`Main.OnUpdate()/OnGUI()` から呼び出し。
- キーラベルは `UserAccountModule.Instance.userData.keySetting.GetKeyFromLane()` から読むためゲーム内キーコンフィグをそのまま反映。入力検知は `Input.GetKey()` 直接ポーリング — ゲームの `ManagerPlay.LaneTouchStates` はポーズ中やゲート未開放時に更新されないためキービューア用途には不正確。
- `config.txt` の `EnableKeyViewer` は以前からパースだけされて消費コードが無かった死にフラグだったが、今回実際に動作するようにした。
- **検証**: `dotnet build` 成功（警告 0）、実ゲームで表示確認完了。
- 詳細: `02-systems/PLAY_OVERLAY.ja.md`、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`（6 節）

## 2026-07-26 修正: 判定バーが実際のゲーム判定とずれていた問題（v0.1.4）

- **症状**: 表示される ms 値自体は正しかったが、色とラベルが実際の判定グレードと一致していなかった。
- **原因**: 判定バーが `±30ms = Perfect`、`±70ms = Great` と**ハードコーディング**されていた。実際の判定範囲は `ManagerPlay.Set()` が難易度別 `JudgeBalancer.BalanceList[(int)lv]` を注入する構造のため、Comet 72ms / Nova 54ms / SuperNova・Quasar 36ms（BLUESTAR 基準）とすべて異なる。そのためどの難易度でも合わず、Comet で 50ms の BLUESTAR が判定バーでは FAST/SLOW 表示になっていた。
- **修正**:
  - ティック色を誤差から推定せず、`OnGetJudge` が渡す `EJudges` 値をそのまま使用（BLUESTAR 青 / WHITESTAR 白 / YELLOWSTAR 黄 / REDSTAR 赤）。
  - `JudgmentBar.RefreshJudgeRange()` が `RG_PS_Judgement.JudgeRange` を実行時に読み込み、背景ボックスとバー全体スケールを難易度に自動一致。
  - 誤差テキストを小数点以下 1 桁 + 判定グレード名に変更（`+32.4 ms · BLUESTAR (FAST)`）。従来の `F0` 丸め表示がゲーム画面の数値（`Mathf.Floor`）と 1ms ずれて見えた問題も解消。
- **未解決として残した点**: `OnGetJudge` は `WidgeInvoke` で全 `PlayWidget` にブロードキャストされ、`JudgeTextViewer` が 2 引数版をオーバーライドしていないため 1 ヒットが重複登録され得る。バー描画には影響しないが（同値が重なる）、リザルト統計集計を行うなら `RG_PS_Judgement.TryJudgeShortNote`（ノーツあたり 1 回）フックへ移す必要がある。
- **検証**: `dotnet build` 成功（警告 0）、実ゲームで判定グレード別の色が正常表示されることを確認完了。
- 詳細: `02-systems/PLAY_OVERLAY.ja.md`

## 2026-07-18 追加: InventoryPopup MOD のノーツスキン機能移植

- **背景**: 別リポジトリ `H:\source\repos\InventoryPopup` にあったカスタムノーツスプライト（スキン）差し替え機能を `sxtg2-mod` へ統合してほしいとの要望。
- **取り込んだもの**: `RhythmGame.NoteGenerator.Generate` フック → 生成された `RG_NoteObject` の `shortNote`/`tailNote`/`holdTexture` フィールドに `CustomNotes` フォルダの PNG スプライトを適用 → UI レンダラー強制更新。新規ファイル: `Loaders/CustomNoteSpriteLoader.cs`、`Hooks/Note/NoteSpriteHook.cs`、`Helpers/UI/NoteRendererRecovery.cs`。
- **取り込まなかったもの**: `InventoryPopup` にあった診断コード（全 public メソッドの無差別フックログ、`NoteAnalyzer`/`SceneAnalyzer`/`UIRendererAnalyzer`、`Setter_NoteSpeed` フック等）は機能ではなく分析ツールのため未移植。ハードコードされたゲームパス（`H:\Sixtar Gate STARTRAIL custom mode`）も `sxtg2` 慣例に従い `Application.dataPath` ベースの動的パスへ置換。
- **検証**: `dotnet build` 成功（警告 0）。実ゲーム動作確認はまだ — `CustomNotes` フォルダに PNG を入れてプレイ確認が必要。
- 詳細: `02-systems/NOTE_SYSTEM.ja.md`（「ノーツスキン」節）、`02-systems/HOOK_SYSTEM.ja.md`（`NoteSpriteHook`）、`01-user-guide/INSTALL_AND_LAYOUT.ja.md`（5 節、`CustomNotes` フォルダ規則）

## 2026-07-18 追加: SaveCustomKey フォルダ生成ロジック

- `{ゲームインストールフォルダ}\SaveCustomKey\` フォルダを MOD 初期化時に自動生成するロジックのみ追加（`Helpers/SaveCustomKeyFolderHelper.cs`）。まだこのフォルダを実際に読み書きする機能は無い — 今後のカスタムキープリセット保存／読込機能への準備段階。
- 詳細: `01-user-guide/INSTALL_AND_LAYOUT.ja.md`（6 節）

## 2026-07-18 修正: ゲーム終了時「シーン検知 MOD 整理中のエラー」

- **症状**: ゲーム終了のたびに `MelonLoader\Latest.log` に赤い ERROR 行で `Operation is not valid due to the current state of the object.` が出力された。
- **根本原因**: スタックトレースを追加して確認した結果、`System.MulticastDelegate.RemoveImpl` → `SceneManager.remove_sceneLoaded` で発生する `InvalidOperationException`。Unity が使う旧 Mono ランタイムで `OnApplicationQuit` 時に静的イベント購読を解除しようとすると出るランタイムレベルの特性であり、MOD ロジックのバグではない。
- **判断**: `SceneDetector.Cleanup()` は `Main.OnApplicationQuit()` 1 箇所のみから呼ばれており、プロセス終了時にイベント購読解除すること自体に意味が無い（以降 `sceneLoaded` が発火することはない）。つまり無意味に Mono の脆弱な内部経路を触っていただけ。
- **修正**: ログレベルを下げたり例外を握りつぶしたりせず、そもそも無意味だった `Main.OnApplicationQuit()` と `SceneDetector.Cleanup()` を完全に削除。

## 2026-07-18 修正: カスタム譜面スコア／クリアサウンドタイミングバグ

- **症状**: カスタム譜面プレイ中に曲が終わる前（または変なタイミング）で `Clear_FullCombo`/`Clear_Normal` サウンドが再生された。
- **根本原因**: `SXGTData.totalNotes`/`totalNoteWithTicks` がドナー（複製元）トラックのノーツ数のまま残っており、`CustomChartInjector` は `laneData`（ノーツリスト）だけ差し替えてこの数フィールドを更新していなかった。ゲームのスコア計算（`JudgeScore`）と曲終了判定（`elapsedNote >= totalNoteWithTicks`）がすべてこの値基準で動くため、実カスタム譜面とドナートラックのノーツ数が異なると判定がずれる。
- **既存の（効果が無かった）試み**: `maxScore`/`MaxScore` フィールドを -1 に変える補正があったが、そもそもスコア計算式が参照しないため無意味であり、クリアサウンドを `KeyBlue_Tam` に変える一時フックも症状を隠していただけだった。
- **修正**: `CustomChartInjector` がノーツをレーンへ実際に注入しながら成功したノーツ数を直接数え（レーン 9/10 除外、ホールドノーツは `tickLength` 分加算）、注入完了直後に `SXGTData.totalNotes`/`totalNoteWithTicks` を上書きするよう変更。実ゲームテストで確認完了。
- **後続**: 根本原因が直ったことで `Clear_FullCombo`/`Clear_Normal` を `KeyBlue_Tam` で隠していた応急処置が不要になったことを実ゲームで確認。`SoundObject.Play`/`PlayAndDestroy` をフックしていたクリアサウンド差し替えコードを削除し、起動初期の Resources 全スキャンも削除。
- 詳細: `02-systems/SCORE_SYSTEM.ja.md`、`01-user-guide/TROUBLESHOOTING.ja.md`（5 番項目）

## 最近の整理内容

- 未使用／非アクティブ C# ファイルの削除
  - `NumberInterpolatorHook`
  - `CustomAlbumManager`
  - `DictionaryHelper`、`InitReport`、`ResourceManagerHelper`
  - `NoteGroupProcessor`、`NoteMatcher`、`NoteDataExtractor`
  - `Models/*`、`Manipulators/*`
- 診断用フックの削除
  - `SXGTReaderHook.*`
  - `MusicSelectAnalyzer.Diagnostics`
  - `SXGTDataHook.Diagnostics`
- 初期診断スキャンの削除
  - `InitialMediaFileScanner`
- 重複責務の整理
  - `BmsFileResolver` 追加
  - BMS ファイル拡張子とファイル選択ルールの統合
- 不要警告の削除
  - `ManagerPlay.targetBestScore` 補正削除
- 2026-07-18 不要コード整理
  - `HighscoreMeterHook` および `SoundObjectClipAccessor` 削除
  - `SXGTDataHook.Score` の無効な `maxScore` 補正削除
  - ESC 強制ポーズ呼び出し／探索コード削除
  - 元の `PauseGame` 以降のカスタムジャケット適用のみ維持

## 現在のコアフロー

```text
MusicSelect
  -> TrackDataAnalyzer がカスタム TrackData を注入
  -> ManagerMusicSelectHook が選択トラック・サムネイル・プレビューを処理

PlayLoading / PlayStart
  -> TextHook または CustomPlayStartupFlow が BMS をロード
  -> BmsFileResolver が BMS ファイルを選択
  -> BmsParser がパース
  -> CustomChartInjector がノーツ生成準備

SXGTData / ManagerPlay
  -> SXGTDataHook が元のノーツを削除
  -> CustomChartInjector が laneData にカスタムノーツを注入
  -> BGAPlayerHook/BGMPlayerHook がメディアを差し替え
  -> BGABGMSyncHook が BGA/BGM を同期
```

## 残る注意点

- `TextHook` ベースの `"커스텀 차트"` テキスト検知はまだ広範囲のフックです。
- `MusicSelectAnalyzer` は依然としてシーン全体探索を一部実行します。
- `FindObjectsOfType` ベースの探索はモッディング特性上残っていますが、高頻度パスでないか継続確認が必要です。
- `02-systems/` の一部詳細ドキュメントには過去コードの説明が残っている場合があります。
