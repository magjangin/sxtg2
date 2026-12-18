[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_PARSING.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_PARSING.md) · [日本語](BMS_PARSING.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/BMS_PARSING.md)

> このドキュメントは韓国語版の翻訳です。

# BMS ファイルパース詳細

このドキュメントは BMS ファイルのパース過程を詳しく説明します。*（注: v1.5.0/v1.6.0 で `BmsTimeline` により `#mmm02` 変拍子、`#mmm03`/`#mmm08` BPM 変化、`#STOPxx`/`#mmm09`、3 桁 `#BPMxxx` に対応する前のベースラインパーサ基準です。）*

## 目次

1. [初期化およびファイルスキャン](#初期化およびファイルスキャン)
2. [BMS ファイルパース詳細](#bms-ファイルパース詳細-1)
3. [Tick 計算](#tick-計算)
4. [時間計算ロジック](#時間計算ロジック)
5. [ホールドノーツ長さ計算](#ホールドノーツ長さ計算)
6. [パース結果保存](#パース結果保存)
7. [現在実装の制限事項](#現在実装の制限事項)

---

## 初期化およびファイルスキャン

**場所:** `sxtg2-mod/Main/Main.BmsBootstrap.cs`、`sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs`

### 1. `hwa` フォルダ準備（重要）

旧版の `sxtg2` 実装は **`hwa` フォルダを自動生成しません。**  
そのためユーザーがゲームインストールフォルダに直接 `hwa` フォルダを作成する必要があります（v1.6.2 以降は起動時に自動作成）。

- **パス**: `{ゲーム_インストール_フォルダ}/hwa`
- フォルダが無ければ `Main.ScanAndParseBmsFiles()` は静かに終了します（ログのみ出力）。

### 2. BMS ファイルスキャン（+ 既定譜面選択）

`Main.ScanAndParseBmsFiles()` は以下の場所から BMS ファイルを探します。

- **対応拡張子**: `*.bms`、`*.bme`、`*.bml`
- **検索範囲（重要）**:
  - `hwa` **ルートフォルダ**: `TopDirectoryOnly`
  - `hwa` 配下の **第 1 階層アルバムフォルダ群**: 各フォルダで `TopDirectoryOnly`
- **再帰検索は行いません。**（ただし `TextHook` の TrackId ベース検索は別ロジックを持ちます）

### 3. BMS ファイルパース（統計）および適用対象

`Main.ScanAndParseBmsFiles()` は見つかったすべての BMS に対して以下を実行します。

- 各 BMS ファイルを `BmsParser.ParseBmsFileWithStatistics(...)` でパース
- ノーツ統計（総ノーツ／通常／ホールド／オープンおよび終点ノーツ欠落）をログ出力
- **既定譜面**としては「最初に見つかったファイル」のパース結果を `CustomChartInjector.SetParsedBmsNotes(...)` にセット

そしてプレイ突入時点では以下が追加発生し得ます。

- `TextHook.LoadAndInjectBmsForTrack(trackId, displayName)` が現在のトラックに合う BMS を再探索してパースし、`CustomChartInjector.SetParsedBmsNotes(...)` を**上書き**する場合があります。

---

## BMS ファイルパース詳細

**場所:** `sxtg2-mod/Loaders/BmsParser.cs`

パース過程は 1 行ずつ読みながら 2 種類の行を処理します。

### ヘッダ行パース（スペースを含む行）

**形式:** `#KEY VALUE`（例: `#BPM 120`、`#BPM01 180`）

```csharp
if (line.Contains(' '))
{
    var split = line.Substring(1).Split(new[] { ' ' }, 2);
    if (split.Length >= 2)
    {
        var key = split[0];
        var value = split[1];
        
        if (key.Contains("BPM"))
        {
            // BPM 情報抽出
        }
    }
}
```

**処理内容:**

- `#BPM`: 基本 BPM 設定
  - `bpmDict["00"]` に保存
  - `dataList` に `BpmData` オブジェクトを追加（`Tick=0`、`Freq=60/BPM`）
- `#BPMXX`: 特定 BPM インデックス定義（旧版では保存のみで未使用）
  - `bpmDict[XX]` に保存

**参考:** 旧ベースライン実装では **BPM 変化チャンネル（03, 04, 08）を検知しません**。ヘッダの `#BPMXX` のみパースし、実際の BPM 変化はノーツデータチャンネルから処理されませんでした。*（v1.5.0 以降は `BmsTimeline` で対応。）*

### ノーツデータ行パース（コロンを含む行）

**形式:** `#MMMCC:データ` または `#CC:データ`
- `MMM`: Measure（小節）番号（3 桁、任意）
- `CC`: Channel（チャンネル）番号（2 桁）
- `データ`: 16 進数ノーツデータ（2 桁ずつペアで読む）

**パース過程:**

1. **Measure と Channel 抽出**
   ```csharp
   // 5 桁以上: measure + channel（例: 00116）
   if (channel.Length >= 5)
   {
       var measureStr = channel.Substring(0, channel.Length - 2);
       var channelNum = channel.Substring(channel.Length - 2);
       if (int.TryParse(measureStr, out int m))
       {
           measure = m;
       }
   }
   // 2 桁: channel のみ（measure 無し、measure=0 として処理）
   else if (channel.Length >= 2)
   {
       var channelNum = channel.Substring(channel.Length - 2);
       measure = 0;
   }
   ```

2. **チャンネルフィルタリング（重要）**
   - 対応チャンネル: 11, 12, 13, 14, 15, 16, 18
   - **例外的にチャンネル 04, 05 行も処理**します。
   - その他のチャンネル（旧版基準では BPM 変化チャンネル 03, 08 含む）はベースライン実装では無視されます。
   - ノーツ値 04, 05 は**（処理対象行内で）** OPEN/CLOSE ノーツとして認識されレーン 9 に変換されます。

3. **ノーツデータパース**（`ParseNoteData()`）
   - データを 2 桁ずつ読んでノーツ値を抽出
   - `00` は空スロットとして無視
   - 各ノーツについて:
     - **Tick 計算**: `tick = measure + (i / objLength)`
     - **時間計算**: `CalculateTime(tick, dataList)` 呼び出し
     - **ノーツタイプ確認**: `NoteTypeMapping` でノーツ値（01, 02, 03, 04, 05）を `NoteType` に変換
     - **レーンマッピング**: `LaneMapping` を使い BMS チャンネルをゲームレーンに変換
     - **OPEN/CLOSE ノーツ**: レーン 9 に強制設定

**レーンマッピング:**
```text
BMS チャンネル -> ゲームレーン
16 -> 0
11 -> 1
12 -> 2
13 -> 3
14 -> 4
15 -> 5
18 -> 6
ノーツ値 04/05 -> 9（オープン／クローズノーツ: 処理対象チャンネルのみ）
```

**ノーツタイプマッピング:**
```text
BMS ノーツ値 -> NoteType
01 -> Normal（通常ノーツ）
02 -> Long（ホールド開始）
03 -> HoldEnd（ホールド終了）
04 -> Open（オープンノーツ）
05 -> Close（クローズノーツ）
```

---

## Tick 計算

**場所:** `BmsParser.ParseNoteData()`

```csharp
// tick 計算: measure + measure 内位置 (0.0 ~ 1.0)
var tick = (float)measure + ((float)(i / 2) / objLength);
```

**説明:**
- `measure`: 小節番号（整数）
- `i`: データ文字列内インデックス（2 桁ずつ読むため `i / 2` がスロットインデックス）
- `objLength`: measure の総スロット数（データ長 / 2）
- `tick`: measure 単位の実数値
  - 例: measure 1 の最初スロット = `1.0`
  - 例: measure 1 の中間スロット = `1.5`
  - 例: measure 2 の最後スロット = `2.999...`

---

## 時間計算ロジック

**場所:** `BmsParser.CalculateTime()`

BMS ファイルのノーツ位置（`tick`）を実時間（秒）に変換するコアロジックです。

### 基本概念

- BMS ではノーツ位置を `measure`（小節）と `measure 内位置` で表現します
- `tick = measure + (measure 内位置 / measure 長さ)`
- 例: measure 1 の中間地点 = `1.5` tick
- **1 measure = 4 beats**（4/4 拍子基準）

### BPM 処理

```csharp
// 基本 BPM 設定（#BPM ヘッダ）
var bpm = float.Parse(value);
var freq = 60f / bpm; // 4 分音符 1 拍基準（式内で 4f 倍して小節長に換算）
```

**重要:** この式では `freq` は 1 拍の長さ（`60f / bpm`）であり、小節単位への換算時に `4f` を掛けています。

### 時間計算アルゴリズム

**1. BPM データが無い場合:**
```csharp
if (dataList.Count == 0)
{
    return tick * 0.4f; // 既定時間計算（1 measure = 4 beats）
}
```

**2. BPM 変化が無い場合:**
```csharp
var data = dataList.FindAll(d => d.Tick < tick);
if (data.Count == 0)
{
    // BPM 変化が無ければ最初の BPM を使用
    var firstBpm = dataList[0];
    time = tick * 4f * firstBpm.Freq; // 1 measure = 4 beats
    return time;
}
```

**3. BPM 変化がある場合:**

ベースライン実装では以下のアルゴリズムを使用します:

```csharp
// 現在の tick より小さい BPM 変化を探す
var data = dataList.FindAll(d => d.Tick < tick);

// 逆順に走査しながら各 BPM 区間ごとの時間を累積
for (var j = data.Count - 1; j >= 0; j--)
{
    var obj = data[j];
    var offset = 0f;
    var freq = obj.Freq;
    
    // 前の BPM 変化地点との offset 計算
    if (j - 1 >= 0)
    {
        var prevObj = data[j - 1];
        offset = prevObj.Tick - obj.Tick;
    }
    
    // 最後の区間は現在の tick まで
    else
    {
        offset = tick - obj.Tick;
    }
    
    // offset を拍単位に換算して時間計算
    time += offset * 4f * freq;
}
```

**具体的な例（基準値）:**
```text
基本 BPM: BASE_BPM (freq = 60/BASE_BPM)
途中 BPM: FAST_BPM (freq = 60/FAST_BPM)

ノーツが measure 3.5 にある場合:
- 序盤区間: base BPM 区間の累積時間
- 以降区間: 変更後 BPM 区間の累積時間
- 合計時間: 各区間時間を合算
```

**参考:** この旧ベースライン実装では BPM 変化が measure 単位のみで処理され、ノーツデータチャンネル（03, 04, 08）での BPM 変化は検知しませんでした。

---

## ホールドノーツ長さ計算

**場所:** `BmsParser.CalculateHoldNoteLengths()`

パース完了後、ホールドノーツの長さを計算します。

### 通常ホールドノーツ（02-03 ペア）

1. レーン別にノーツをグループ化
2. 時間順にソート
3. 各レーンで:
   - `02`（ホールド開始）ノーツを見つけると
   - 同じレーンで次の `03`（ホールド終了）ノーツを探索
   - 長さ = `endNote.Time - note.Time`
   - `note.Length` に保存
   - `03` ノーツは後で削除

**重要:** `09` ノーツはホールドとして処理されません。`02-03` ペアのみがホールドとして扱われます。

### イベントホールドノーツ（04-05 ペア）

1. レーン 9 のみで処理（OPEN/CLOSE ノーツはすべてレーン 9）
2. `04`（OPEN）ノーツを見つけると
3. 同じレーンで次の `05`（CLOSE）ノーツを探索
4. 長さ = `closeNote.Time - openNote.Time`
5. `openNote.Length` に保存
6. `05` ノーツは後で削除

### 終点ノーツ削除

```csharp
// 長さ計算後 HoldEnd と Close ノーツを削除（ゲームに表示されないように）
notes.RemoveAll(n => n.NoteType == NoteType.HoldEnd || n.NoteType == NoteType.Close);
```

ホールド終点ノーツ（`03`、`05`）は長さ計算にのみ使われ、実際のゲームには表示されません。

---

## パース結果保存

**場所:** `sxtg2-mod/Main/Main.BmsBootstrap.cs` → `ScanAndParseBmsFiles()`、`sxtg2-mod/Hooks/Text/TextHook.BmsLoader.cs` → `ParseAndInjectBms(...)`

```csharp
// カスタム譜面注入のためパース済みノーツを保存
sxtg2.Processors.CustomChartInjector.SetParsedBmsNotes(parsedNotes);
```

パース済みノーツリストは `CustomChartInjector` に保存され、後でゲームの `SXGTData` に注入されます。

**`ParsedNote` 構造:**
```csharp
public class ParsedNote
{
    public float Time { get; set; }        // 時間（秒）
    public int Lane { get; set; }          // ゲームレーン (0-6, 9)
    public NoteType NoteType { get; set; } // ノーツタイプ
    public float Length { get; set; }      // ホールドノーツ長（秒）
    public string OriginalNoteValue { get; set; } // 元ノーツ値 (01, 02, 03 等)
}
```

---

## 現在実装の制限事項

*（v1.5.0/v1.6.0 以前の履歴上の制限事項）*

### 1. BPM 変化チャンネル未対応
- チャンネル 03, 04, 08（BPM 変化チャンネル）を検知しない
- ヘッダの `#BPMXX` のみパースするが、実際は基本 BPM のみ使用
- measure 単位の BPM 変化は未対応

### 2. 単一 BMS ファイルのみ使用
- 初期化時点（`Main.ScanAndParseBmsFiles`）では**最初に見つかった BMS が「既定譜面」**としてセットされます。
- ただし実際のプレイでは `TextHook/ManagerPlayHook` 経路で**トラックベースの BMS を再探索／再パースして上書き**できます。
  - すなわち「常に最初のファイルだけ」ではなく、**最終的にはプレイ突入時に選択されたトラックによって変わり得ます。**

### 3. スキャン範囲が限定される
- 初期化時点のスキャンは `hwa` ルート + 第 1 階層アルバムフォルダまでしか `TopDirectoryOnly` で探しません（再帰ではない）。
- TrackId ベース検索（`TextHook`）は別方式でより広く探せますが、こちらも「正確なファイル名（`trackId.*`）優先 + フォールバック」ロジックです。

### 4. BMS 拡張機能未対応
- STOP チャンネル、BGA チャンネル等は処理しない
- ノーツチャンネルのみ処理

### 5. ファイルエンコーディング
- 特別なエンコーディング処理を行わない（新版は UTF-8 明示）
- UTF-8 または Shift-JIS 推奨
- ハングルファイル名やコメントがある場合は旧版ではエンコーディング問題が起こり得る

---

## 関連ドキュメント

- [GAME_LOGIC.md](GAME_LOGIC.md): ゲームロジック分析およびノーツ生成過程
- [IMPLEMENTATION.md](../03-development/IMPLEMENTATION.md): 実装詳細およびフック過程
- [DOCUMENTATION.md](../00-overview/DOCUMENTATION.md): 総合参照ドキュメント
