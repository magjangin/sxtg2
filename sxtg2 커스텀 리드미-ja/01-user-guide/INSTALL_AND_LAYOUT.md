[한국어](../../sxtg2%20커스텀%20리드미/01-user-guide/INSTALL_AND_LAYOUT.md) · [English](../../sxtg2%20커스텀%20리드미-en/01-user-guide/INSTALL_AND_LAYOUT.md) · [日本語](INSTALL_AND_LAYOUT.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/01-user-guide/INSTALL_AND_LAYOUT.md)

> このドキュメントは韓国語版の翻訳です。

# インストール／フォルダ構成ガイド（sxtg2 基準）

このドキュメントは「どこに何を置くべきか」を **最小限のルール + 実際のコード探索範囲** を基準に説明します。

## 1) インストール（Mods）

- ビルド成果物: `sxtg2-mod\bin\Debug\sxtg2.dll`
- インストール先: `{ゲームインストールフォルダ}\Mods\sxtg2.dll`
- `build.bat` は既定で上記パスへのコピーまで実行します（ゲームパスが異なる場合は先頭の `GAME_PATH` のみ修正。リポジトリパスはバッチファイル位置から自動取得）。

## 2) `hwa` フォルダ（必須）

現在 `sxtg2` は `hwa` フォルダを自動生成しません（新しいビルドでは `Main.OnInitializeMelon` が起動時に作成しますが、無ければ手動作成してください）。  
以下のパスに直接フォルダを作成してください。

- `{ゲームインストールフォルダ}\hwa\`

## 3) 推奨フォルダ構成（アルバムフォルダ）

`sxtg2` は `hwa` 配下の **第 1 階層サブフォルダを「アルバムフォルダ」** として扱い、トラックの `DisplayName`/`trackId` ベースの照合に使用します。

例:

```text
{ゲームインストールフォルダ}\hwa\
  \Album_A\
    trackinfo.txt
    <trackId>.bms
    demo.ogg
    music.ogg
    thumb.png
    bg.mp4
  \Album_B\
    ...
  \(root files - optional)\
    any.bms
    any.mp4
    any.ogg
```

## 4) リソースファイルルール（要約）

### BMS

- 拡張子: `.bms`、`.bme`、`.bml`
- 初期スキャン（統計／既定値セット）は `hwa` ルート + アルバムフォルダ（1 階層）までしか検査しません。
- プレイ時点ではトラックベースの探索でアルバムフォルダ優先照合を試みます。

### BGA

- 拡張子: `.mp4`
- アルバムフォルダ優先、無ければ `hwa` ルート

### BGM

- 拡張子: `.ogg`、`.mp3`、`.wav`
- 優先順位: OGG → MP3 → WAV（フォルダ内の最初のファイル）

### Preview（プレビュー再生）

- `demo.ogg` 優先、無ければ `music.ogg`（拡張子別のフォールバックも存在）
- 関連実装は `ManagerMusicSelectHook.Preview.cs` を基準とします。

### TrackInfo（txt）

- トラックタイトル／アーティスト／難易度などのメタデータをアルバムフォルダ単位で提供できます。
- 関連実装は `sxtg2-mod/Loaders/TrackInfoParser.cs`、`sxtg2-mod/Features/TrackDataAnalyzer.cs` を参照してください。

## 5) `CustomNotes` フォルダ（任意、カスタムノーツスキン）

- パス: `{ゲームインストールフォルダ}\CustomNotes\`
- フォルダが無ければ MOD 初期化時に自動生成されます（`Loaders/CustomNoteLoaders.cs` の `CustomNoteSpriteLoader`）。
- `config.txt` の `CustomNotes=0` でオフにできます（PNG を消さなくてもゲーム標準ノーツに戻ります）。6 節参照。
- **ゲーム内インベントリから選ぶ**（v1.4.0）: ノーツ PNG が 1 つでもあれば、インベントリ → ノーツ設定 → ノーツスキン一覧の末尾にカスタムノーツ項目が表示されます。カーソルを合わせると装備され（`CustomNotes=1`）、別のスキンへ移ると解除されます（`CustomNotes=0`）。MOD が `config.txt` の `CustomNotes` 行を自動で書き換えます。
  - カスタムノーツは **`Default` スキンの上に** 上書きされます。PNG が無いノーツ（例: 白ノーツ）やヒットエフェクトは `Default` のものが表示されます。
  - ゲームセーブ（`noteSkin`）には常に `Default` が保存されるため、MOD を削除してもゲームが壊れません。
  - `Thumbnail.png` を入れると一覧スロット画像として使われます（正方形推奨、ノーツ画像としては使われません）。無ければハテナアイコン。
  - 従来通り `config.txt` で `CustomNotes=1` だけオンにして現在装備中のスキンの上に重ねる動作もそのまま残っています。
- ファイル名ルール（大文字・小文字無視、PNG のみ）:
  - `Blue.png`、`Red.png` — メインノーツ。無ければゲーム標準スプライトを維持（フォールバック無し）
  - `Gate.png` — ゲートノーツ。無ければ `Blue.png` にフォールバック
  - 終点ノーツ（ホールド末尾）: `RedTail`/`TailRed`、`BlueTail`/`TailBlue`、`GateTail`/`TailGate` 優先、無ければ共用 `Tail`/`TailNote` の順で探索。すべて無ければ適用しない（フォールバック無し）
  - ホールド本体: `RedHold`/`HoldRed`、`BlueHold`/`HoldBlue`、`GateHold`/`HoldGate` 優先、無ければ共用 `Hold`/`HoldTexture` の順で探索。すべて無ければ適用しない（フォールバック無し）
- 関連実装: `Loaders/CustomNoteLoaders.cs`（`CustomNoteSpriteLoader`、`NoteRendererRecovery`）、`Hooks/GameplayHooks.cs`（`NoteSpriteHook`）、`Features/CustomNoteSkinFeature.cs`（インベントリ項目）
- 詳細なフローは `02-systems/NOTE_SYSTEM.md` の「ノーツスキン（カスタムスプライト）」節を参照。

## 6) `SaveCustomKey` フォルダ（MOD 設定ファイル）

- パス: `{ゲームインストールフォルダ}\SaveCustomKey\config.txt`
- MOD 初期化時に `SaveCustomKeyConfig.Initialize()`（`Helpers/ModHelpers.cs`）がフォルダと設定ファイルを自動生成して読み込みます。設定はゲーム起動時および**プレイシーンに入るたびに**再読み込みされるため、ゲームを起動したまま値を変えて保存すれば次の曲（リトライ含む）から反映されます。1 曲のプレイ途中には変わりません。
- 値形式は柔軟です: `1`/`0`、`true`/`false`、`on`/`off`、`켜짐`/`꺼짐` すべて認識します。`#` または `//` で始まる行はコメントです。数値項目は末尾に `%` を付けても構いません。
- **ファイルはカテゴリセクション（`# ===== [名前] =====`）に分かれています**（v1.4.0）。旧バージョンの 1 行リスト形式の場合はゲーム起動時に値を保ったままセクション形式へ再整理し、元ファイルは `config.txt.bak` として残します。セクション形式でも項目が抜けていれば同様の方法で不足項目を既定値で埋めて書き直します（起動時のみ — 曲ごとの再読込時はファイルを書き換えません）。手動コメントは `.bak` にのみ残ります。
- 未知の設定名は無視して警告ログを出力します。許容範囲外や数値として読めない値も警告ログを出力し既定値を維持します。

### [プレイ]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `AutoPlay` | `0` | オートプレイ |
| `AllPerfect` | `0` | すべての判定を BLUESTAR に強制 |
| `BlockSave` | `1` | ベストスコア／ランキング保存をブロック |
| `MaxScore` | `1000000` | スコア上限（満点基準値）。別名 `ScoreLimit`。1000000 以外のときのみ IL パッチを適用（`02-systems/SCORE_SYSTEM.md`「スコア上限設定」） |

### [判定バー]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `EnableJudgmentBar` | `1` | リアルタイム判定バー表示。別名 `JudgmentBar` |
| `JudgmentBarVertical` | `1` | 判定バー向き（1 = 縦、0 = 横） |
| `JudgmentBarShape` | `0` | 判定バー形状（0 = 四角、1 = カプセル、2 = 三角）。旧 `JudgmentBarCapsule=1` もカプセルとして解釈 |
| `JudgmentBarRangeShape` | `-1` | 内側範囲ボックス形状（-1 = 判定バー形状に追従） |
| `JudgmentBarSide` | `Center` | 左右配置（`Left`/`Right`/`Center`）。別名 `JudgmentBarPosition` |

### [キービューア]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `EnableKeyViewer` | `1` | リアルタイムキービューア表示。別名 `KeyViewer` |
| `KeyViewerPressedColor` | `#26BFD9D9` | 押下時の色。`#RRGGBB`、`#RRGGBBAA`、`R,G,B,A`、韓国語色名（`시안`、`마젠타` 等）対応 |
| `KeyViewerNormalColor` | `#141414A6` | 未押下時の色 |
| `KeyViewerGatePressedColor` | `#FF4080E6` | GATE キー（中央 4 番）押下時の色 |

### [ノーツ揺れ] / [ノーツスピードカオス]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `NoteSway` | `0` | ノーツが雪片のように左右へ揺れながら落ちてくる演出。別名 `EnableNoteSway` |
| `NoteSwayAmplitude` | `12` | 揺れ幅（ピクセル） |
| `NoteSwaySpeed` | `0.8` | 揺れ速度（1 秒あたりの往復回数） |
| `NoteSwayDamping` | `1` | 判定線に近づくと揺れを収束させる |
| `NoteSwayDampingTime` | `0.4` | 判定線到達何秒前から収束させるか（秒） |
| `NoteSpeedChaos` | `0` | [チャレンジ] ノーツごとに落下速度をバラバラにする。別名 `EnableNoteSpeedChaos` |
| `NoteSpeedChaosMin` | `0.6` | 速度倍率の最小値（1 = 元速度） |
| `NoteSpeedChaosMax` | `1.8` | 速度倍率の最大値（Min より小さければ両者を入れ替え） |
| `NoteSpeedChaosPerLane` | `0` | 1 = レーンごと、0 = ノーツごとに速度が異なる |

`NoteSway` と `NoteSpeedChaos` は判定に一切影響しません（判定は時間のみを見る）。詳細は `02-systems/NOTE_SYSTEM.md` の「ノーツ揺れ演出」／「ノーツスピードカオス」節を参照。

### [カスタムノーツスキン]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `CustomNotes` | `1` | `CustomNotes` フォルダ PNG でノーツスキン差し替え（0 = ゲーム標準ノーツ）。別名 `EnableCustomNotes`。インベントリでカスタムノーツを選ぶと自動切替（5 節） |

### [サドゥン / ヒドゥン]

位置はすべて **判定線 = 0%、ノーツが出現する画面端 = 100%** 基準です。

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `Sudden` | `0` | [チャレンジ] 上側をくっきり隠す割合（%、0～90）。ノーツが遅れて見える。別名 `SuddenPlus` |
| `Hidden` | `0` | [チャレンジ] 判定線側をくっきり隠す割合（%、0～90）。ノーツが叩く直前に消える。別名 `HiddenPlus` |
| `LaneCoverSoftness` | `24` | 隠した境界を少しぼかす幅（ピクセル、0 = くっきり） |

- `Sudden + Hidden` が 90 を超えると `Hidden` を減らします。

### [フェードイン / フェードアウト]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `FadeIn` | `0` | [チャレンジ] フェードイン: 落ちてくるノーツが徐々に現れる（1 = オン） |
| `FadeInStart` | `100` | 現れ始める位置（%）。100 = 画面端から |
| `FadeInLength` | `20` | この長さ（%）だけ降りる間に透明 → 不透明 |
| `FadeOut` | `0` | [チャレンジ] フェードアウト: 判定線に近づくノーツが徐々に消える（1 = オン） |
| `FadeOutStart` | `20` | 消え始める位置（%） |
| `FadeOutLength` | `20` | この長さ（%）だけ降りる間に不透明 → 透明。既定値（20, 20）なら判定線で完全に消える |

- 例: `FadeIn=1`、`FadeInStart=70`、`FadeInLength=30` → 上 30%（70～100%）は見えず、70% から透明に現れて 40% の高さから完全に見える。`FadeOut=1`、`FadeOutStart=40`、`FadeOutLength=30` → 40% の高さから薄くなり 10% の高さで完全に消える。
- 同じ側にサドゥン（またはヒドゥン）も有効な場合、**より多く隠す側の境界**が使われます。例: `Sudden=30`（70% より上を隠す）+ `FadeInStart=90`、`FadeInLength=30` → ノーツは 70% で透明に現れ 60% から完全に見える。
- 長さが開始位置より長い場合、判定線（0%）で終了します。
- サドゥン・ヒドゥン・フェードを合わせて見える区間が 10% より狭い場合、警告とともにフェードイン／アウトを無効にします。フェードインが終わる前にフェードアウトが始まる場合（ノーツが最後まで完全に濃くならない）は警告のみ残します。

### [カスタム楽曲マラソン] / [診断]

| キー | 既定値 | 説明 |
| --- | --- | --- |
| `CustomMarathon` | `0` | カスタム楽曲マラソン: リザルト画面の Enter で次のカスタム曲を即座に開始し、すべて 1 回ずつ回るとリストへ（7 節）。別名 `EnableCustomMarathon` |
| `CustomMarathonAutoNext` | `0` | マラソン中のリザルト画面でこの秒数経過後に自動で次の曲へ（0 = Enter を押したときのみ） |
| `LaneCoverDebug` | `0` | サドゥン／ヒドゥン／フェードの計算線を画面に描画（赤 = 判定線、水色 = 隠し境界、黄緑 = フェード終了位置） |
| `SmokeTest` | `0` | 無人チェック。1 にしてゲームを起動すると、無音のままカスタム曲を 1 曲プレイしてリザルト画面まで進み、ログに `[SmokeTest] PASS`/`FAIL` を残す。記録は保存されない。終わったら 0 に戻すこと（ゲーム起動時のみ読み込み） |

- **`Sudden`/`Hidden`/`FadeIn`/`FadeOut` はゲームを起動するたびに 0（オフ）に戻ります。** MOD ロード時にメモリ値と `config.txt` の該当行を 0 に書き換えます（他の行・コメント・エンコーディング・改行はそのまま）。フェードの位置・長さ（`FadeInStart` 等）はそのまま残るため、ゲーム起動後に `FadeIn=1` だけ変えれば次の曲からそのセッション中適用されます。
- 判定バー／キービューアの表示ルールと動作は `02-systems/PLAY_OVERLAY.md` を参照してください。
- ゲーム自体のカスタムキー設定は `UserAccountModule.Instance.userData.customKeySetting`（セーブデータ内部、`GameSetting/KeyPresetSetting.cs`）で管理されており、このフォルダとは別です。キープリセットのファイル書き出し／読み込み機能はまだありません。

## 7) カスタム楽曲マラソン（`CustomMarathon=1`）

カスタム曲をリザルト画面 → 曲リスト → 次曲選択なしで**ちょうど 1 回ずつ**連続でプレイするモードです。

1. `config.txt` に `CustomMarathon=1` を入れ、曲リストから任意のカスタム曲を開始します。
2. リザルト画面上部に進捗と次の曲名が出ます。**Enter = 次の曲をすぐ開始**、**Esc = 中断してリストへ戻る**。
3. **順番はランダム**です。最初に選んだ曲が 1 番目で、残りのカスタム曲はマラソン開始のたびに新しくシャッフルされ重複なく続きます（リザルト画面に次の曲とその先 2 曲をプレビュー表示）。全カスタム曲を 1 回ずつプレイすると最終リザルト画面に完走表示が出て、Enter を押すとリストに戻ります。
4. 難易度（Comet～Quasar）とプレイスタイルは最初に選んだ値が最後まで維持されます。

- リトライは同じ曲をやり直すため順番は進みません。
- プレイ中にポーズメニューからリストに戻るとマラソンはその場で終了します。
- `CustomMarathonAutoNext=5` のように秒数を入れると、リザルト画面から 5 秒後に自動で次の曲へ移ります（最終曲除く）。
- 公式曲を開始した場合はマラソンは始まりません。実装: `Features/CustomMarathonFeature.cs`。

---

## 技術スタックおよび DLL 参照

### プロジェクト設定

- **ターゲットフレームワーク**: .NET Framework 4.7.2
- **プロジェクトファイル**: `sxtg2-mod/sxtg2.csproj`

### アセンブリ属性

```csharp
[assembly: MelonInfo(typeof(sxtg2.Main), "sxtg2", "1.0.0", "Meowzter")]
[assembly: MelonGame("Lyrebird Studio", "Sixtar Gate STARTRAIL")]
[assembly: MelonColor(128, 0, 255, 255)] // Purple (R, G, B, A)
```

**場所**: `sxtg2-mod/Main/`（エントリー: `Main.cs`）

### DLL 参照

#### MelonLoader 関連
- **MelonLoader.dll**: `{ゲームインストールフォルダ}\MelonLoader\net35\MelonLoader.dll`
- **0Harmony.dll**: `{ゲームインストールフォルダ}\MelonLoader\net35\0Harmony.dll`

#### Unity Engine 関連
すべての Unity DLL は `{ゲームインストールフォルダ}\Sixtar Gate STARTRAIL_Data\Managed\` パスにあります。

- **UnityEngine.dll**: Unity エンジンコア
- **UnityEngine.CoreModule.dll**: Unity コアモジュール
- **UnityEngine.AudioModule.dll**: オーディオモジュール（BGM 差し替え）
- **UnityEngine.VideoModule.dll**: ビデオモジュール（BGA 差し替え）
- **UnityEngine.UnityWebRequestModule.dll**: Web リクエストモジュール
- **UnityEngine.UnityWebRequestAudioModule.dll**: オーディオ Web リクエストモジュール（BGM ストリーミング）
- **UnityEngine.UnityWebRequestTextureModule.dll**: テクスチャ Web リクエストモジュール（サムネイル読込）
- **UnityEngine.InputLegacyModule.dll**: 入力モジュール（ESC キー検知）
- **UnityEngine.ImageConversionModule.dll**: 画像変換モジュール（サムネイル読込）
- **UnityEngine.UI.dll**: Unity UI モジュール（テキストフック）

**プロジェクトファイル参照**: `sxtg2-mod/sxtg2.csproj`
