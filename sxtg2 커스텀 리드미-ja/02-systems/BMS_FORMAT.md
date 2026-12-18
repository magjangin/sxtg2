[한국어](../../sxtg2%20커스텀%20리드미/02-systems/BMS_FORMAT.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/BMS_FORMAT.md) · [日本語](BMS_FORMAT.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/BMS_FORMAT.md)

> このドキュメントは韓国語版の翻訳です。

# 📄 BMS ファイルフォーマット

**BMS ファイル形式詳細仕様**

---

## ファイル構成

```bms
#PLAYER 1
#GENRE Dance
#TITLE Sample Song
#ARTIST Test Artist
#BPM 120
#PLAYLEVEL 5

#WAV01 kick.wav
#WAV02 snare.wav
#BMP01 bg.bmp

#00111:01010000
#00112:00020300
#00116:01000100
```

---

## ヘッダコマンド

### メタデータ

```bms
#PLAYER 1          # プレイヤー数（1 または 2）
#GENRE Dance       # ジャンル
#TITLE Song Name   # 曲タイトル
#ARTIST Artist     # アーティスト
#PLAYLEVEL 5       # 難易度
```

### BPM 設定

```bms
#BPM 120           # 基本 BPM
#BPM01 180         # BPM インデックス 01 = 180
#BPM02 140         # BPM インデックス 02 = 140
```

**実装:**
```csharp
if (key == "BPM")
{
    if (value.Length == 2) // #BPMXX
    {
        var index = value.Substring(0, 2);
        var bpm = float.Parse(value.Substring(2));
        bpmDict[index] = bpm;
    }
    else // #BPM
    {
        var bpm = float.Parse(value);
        bpmDict["00"] = bpm;
        
        // dataList に追加
        dataList.Add(new BpmData 
        { 
            Tick = 0, 
            Freq = 60f / bpm 
        });
    }
}
```

### リソース定義

```bms
#WAV01 kick.wav    # 音源 01
#WAV02 snare.wav   # 音源 02
#WAVZZ bass.wav    # 音源 ZZ（36 進数）

#BMP01 bg.bmp      # 画像 01
#BMP02 layer.bmp   # 画像 02
```

**参考:** `sxtg2` はリソース定義を無視します。

---

## データ行

### 基本形式

```text
#MMMCC:データ

MMM: Measure（小節番号、3 桁、省略可）
CC:  Channel（チャンネル番号、2 桁）
データ: 16 進数値（2 桁ずつ）
```

### 例

```bms
#00111:01010000
  ^^^   ^^^^^^^^
  │││   └─ データ（01, 01, 00, 00）
  ││└─ チャンネル 11
  └┴─ Measure 001

#16:0203
 ^  ^^^^
 │  └─ データ（02, 03）
 └─ チャンネル 16（Measure 省略 = 000）
```

---

## チャンネル定義

### ノーツチャンネル（対応）

```text
11: P1 レーン 1 -> ゲームレーン 1
12: P1 レーン 2 -> ゲームレーン 2
13: P1 レーン 3 -> ゲームレーン 3
14: P1 レーン 4 -> ゲームレーン 4
15: P1 レーン 5 -> ゲームレーン 5
16: P1 レーン 6 -> ゲームレーン 0
18: P1 レーン 7 -> ゲームレーン 6
```

**実装:**
```csharp
private static readonly Dictionary<int, int> LaneMapping = new Dictionary<int, int>
{
    { 16, 0 },
    { 11, 1 },
    { 12, 2 },
    { 13, 3 },
    { 14, 4 },
    { 15, 5 },
    { 18, 6 }
};
```

### BGA チャンネル（無視）

```text
01: BGA ベース
02: BGA レイヤー 1
03: BGA レイヤー 2
04: BGA Poor
```

### BPM 変化チャンネル（過去未対応 — v1.5.0 以降は `BmsTimeline` で対応）

```text
03: BPM 変化（16 進数）
08: Extended BPM 変化
```

### STOP チャンネル（過去未対応 — v1.6.0 以降は `BmsTimeline` で対応）

```text
09: STOP シーケンス
```

---

## ノーツ値

### 通常ノーツ

```text
01: 通常ノーツ -> SHORT
00: 空スロット
```

### ホールドノーツ

```text
02: ホールド開始 -> HOLD
03: ホールド終了（削除）
```

**例:**
```bms
#00111:02000300
        ^    ^
        │    └─ ホールド終了（スロット 2）
        └─ ホールド開始（スロット 0）
```

### オープン／クローズノーツ

```text
04: OPEN -> HOLD（レーン 9）
05: CLOSE（削除）
```

**例:**
```bms
#00104:04000500
        ^    ^
        │    └─ CLOSE（スロット 2）
        └─ OPEN（スロット 0）
```

---

## Tick 計算

```text
tick = measure + (スロットインデックス / 総スロット数)
```

**例:**
```bms
#00116:01020304
```

- Measure: `001`
- データ長: `8`（4 個の値 × 2 桁）
- 総スロット: `4`

```text
スロット 0 (01): tick = 1 + (0 / 4) = 1.000
スロット 1 (02): tick = 1 + (1 / 4) = 1.250
スロット 2 (03): tick = 1 + (2 / 4) = 1.500
スロット 3 (04): tick = 1 + (3 / 4) = 1.750
```

**実装:**
```csharp
var objLength = data.Length / 2; // 総スロット数

for (int i = 0; i < data.Length; i += 2)
{
    var noteValue = data.Substring(i, 2);
    if (noteValue == "00") continue;
    
    var slotIndex = i / 2;
    var tick = (float)measure + ((float)slotIndex / objLength);
    
    // ...
}
```

---

## 時間計算

```text
time = tick × 4 × (60 / BPM)
```

**例:**
```text
BPM: 120
tick: 1.25

time = 1.25 × 4 × (60 / 120)
     = 1.25 × 4 × 0.5
     = 2.5秒
```

**実装:**
```csharp
private static float CalculateTime(float tick, List<BpmData> dataList)
{
    if (dataList.Count == 0)
        return tick * 0.4f;
    
    var data = dataList.FindAll(d => d.Tick < tick);
    if (data.Count == 0)
    {
        var firstBpm = dataList[0];
        return tick * 4f * firstBpm.Freq;
    }
    
    float time = 0f;
    for (var j = data.Count - 1; j >= 0; j--)
    {
        var obj = data[j];
        var offset = (j == 0) ? tick - obj.Tick : data[j - 1].Tick - obj.Tick;
        time += offset * 4f * obj.Freq;
    }
    
    return time;
}
```

---

## ファイル例

### シンプルな BMS

```bms
#BPM 120
#TITLE Simple Song

#00111:01010000
#00112:00020300
#00116:01000100
```

### ホールドノーツを含む例

```bms
#BPM 140
#TITLE Hold Test

#00111:02000000
#00111:00000300
#00112:01010101
```

### オープン／クローズを含む例

```bms
#BPM 160
#TITLE Open Test

#00104:04000000
#00104:00000500
#00111:01010101
```

---

## パース順序

```text
1. ファイル読み込み
   ↓
2. 行別処理
   ├─ ヘッダ？ -> BPM / メタデータ保存
   └─ データ？ -> ノーツパース
   ↓
3. ノーツソート（時間順）
   ↓
4. ホールドノーツ照合
   ↓
5. 終点ノーツ削除
   ↓
6. 検証および統計
```

**実装:**
```csharp
public static List<ParsedNote> ParseBmsFile(string filePath)
{
    var lines = File.ReadAllLines(filePath);
    var notes = new List<ParsedNote>();
    var bpmDict = new Dictionary<string, float>();
    var dataList = new List<BpmData>();
    
    // 1. 行別パース
    foreach (var line in lines)
    {
        if (line.StartsWith("#"))
        {
            if (line.Contains(" "))
                ParseHeader(line, bpmDict, dataList);
            else if (line.Contains(":"))
                ParseNoteData(line, notes, dataList, bpmDict);
        }
    }
    
    // 2. ソート
    notes = notes.OrderBy(n => n.Time).ToList();
    
    // 3. ホールド照合
    CalculateHoldNoteLengths(notes);
    
    // 4. 統計
    LogStatistics(notes);
    
    return notes;
}
```
