[한국어](../../sxtg2%20커스텀%20리드미/02-systems/NOTE_SYSTEM.md) · [English](../../sxtg2%20커스텀%20리드미-en/02-systems/NOTE_SYSTEM.md) · [日本語](NOTE_SYSTEM.md) · [简体中文](../../sxtg2%20커스텀%20리드미-zh-CN/02-systems/NOTE_SYSTEM.md)

> このドキュメントは韓国語版の翻訳です。

# 🎵 ノーツシステム

**ノーツ生成、変換、注入、スキンおよび視覚演出システム**

---

## ノーツタイプ

```csharp
// ParsedNote (BMS -> 中間形式)
public class ParsedNote
{
    public float Time { get; set; }        // 秒単位
    public int Lane { get; set; }          // 0-9
    public NoteType NoteType { get; set; } // Normal, Long, Open
    public float Length { get; set; }      // ホールド長さ
}

// ゲームノーツ
RhythmGame.ShortNote  // 通常ノーツ
RhythmGame.HoldNote   // ホールドノーツ
```

---

## ノーツ生成

### `ShortNote` 生成

```csharp
public static object CreateShortNote(ParsedNote parsed)
{
    var type = TypeCache.ShortNoteType;
    var constructor = type.GetConstructor(new[] { typeof(float), typeof(int) });
    
    // 生成
    var note = constructor.Invoke(new object[] { 
        parsed.Time, 
        parsed.Lane 
    });
    
    // フィールド設定
    SetField(note, "nType", GetEnumValue("NoteType", "SHORT"));
    SetField(note, "nColor", GetNoteColor(parsed.Lane));
    SetField(note, "targetLane", parsed.Lane);
    SetField(note, "timing", parsed.Time);
    
    return note;
}
```

### `HoldNote` 生成

```csharp
public static object CreateHoldNote(ParsedNote parsed)
{
    var type = TypeCache.HoldNoteType;
    
    // コンストラクタ探索（duration を受け取る版）
    var constructor = type.GetConstructor(new[] { 
        typeof(float),  // timing
        typeof(object), // nType
        typeof(object), // nColor
        typeof(int),    // targetLane
        typeof(float)   // duration
    });
    
    // 生成
    var note = constructor.Invoke(new object[] { 
        parsed.Time,
        GetEnumValue("NoteType", "HOLD"),
        GetNoteColor(parsed.Lane),
        parsed.Lane,
        parsed.Length
    });
    
    // tickTime 生成
    var tickTime = GenerateTickTimeArray(parsed.Time, parsed.Length);
    SetField(note, "tickTime", tickTime);
    SetField(note, "tickLength", tickTime.Length);
    SetField(note, "tickJudge", new bool[tickTime.Length]);
    SetField(note, "isFinished", false);
    SetField(note, "isHeadJudged", false);
    SetField(note, "elapsedTick", 0);
    
    return note;
}
```

---

## `tickTime` 生成

```csharp
public static float[] GenerateTickTimeArray(float timing, float duration)
{
    const float FIRST_TICK_OFFSET = 0.188f;
    const float TICK_INTERVAL = 0.094f;
    
    var tickList = new List<float>();
    var endTime = timing + duration;
    var currentTime = timing + FIRST_TICK_OFFSET;
    
    while (currentTime < endTime)
    {
        tickList.Add(currentTime);
        currentTime += TICK_INTERVAL;
    }
    
    return tickList.ToArray();
}

// 例
// timing = 91.5, duration = 1.5
// tickTime = [91.688, 91.782, 91.876, ..., 92.813]
```

---

## ノーツカラー規則

```csharp
public static object GetNoteColor(int lane)
{
    // OPEN/CLOSE（レーン 9）
    if (lane == 9)
        return GetEnumValue("NoteColor", "OPEN");
    
    // RED（レーン 4, 5）
    if (lane == 4 || lane == 5)
        return GetEnumValue("NoteColor", "RED");
    
    // BLUE（残り）
    return GetEnumValue("NoteColor", "BLUE");
}
```

---

## ノーツ注入

```csharp
public static void InjectBmsNotesToLaneData(object sxgtData)
{
    if (_parsedBmsNotes == null || _parsedBmsNotes.Count == 0)
        return;
    
    var laneDataField = sxgtData.GetType().GetField("laneData");
    var laneData = laneDataField.GetValue(sxgtData);
    
    // レーン別グループ化
    var notesByLane = _parsedBmsNotes
        .GroupBy(n => n.Lane)
        .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Time).ToList());
    
    // 各レーンに注入
    foreach (var kvp in notesByLane)
    {
        int lane = kvp.Key;
        var notes = kvp.Value;
        
        var laneList = laneData[lane];
        laneList.Clear();
        
        foreach (var parsed in notes)
        {
            object gameNote;
            
            if (parsed.NoteType == NoteType.Normal)
                gameNote = CreateShortNote(parsed);
            else
                gameNote = CreateHoldNote(parsed);
            
            laneList.Add(gameNote);
        }
        
        MelonLogger.Msg($"レーン {lane}: {notes.Count} 個のノーツを注入");
    }
}
```

---

## ノーツ照合（ホールド）

```csharp
public static void MatchHoldNotes(List<ParsedNote> notes)
{
    var notesByLane = notes.GroupBy(n => n.Lane);
    
    foreach (var laneGroup in notesByLane)
    {
        var laneNotes = laneGroup.OrderBy(n => n.Time).ToList();
        
        for (int i = 0; i < laneNotes.Count; i++)
        {
            var note = laneNotes[i];
            
            // ホールド開始 (02)
            if (note.NoteType == NoteType.Long)
            {
                // 次の HoldEnd (03) 探索
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var endNote = laneNotes[j];
                    
                    if (endNote.NoteType == NoteType.HoldEnd)
                    {
                        // 長さ計算
                        note.Length = endNote.Time - note.Time;
                        
                        // 終点ノーツ削除
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
            
            // OPEN (04)
            else if (note.NoteType == NoteType.Open)
            {
                // 次の CLOSE (05) 探索
                for (int j = i + 1; j < laneNotes.Count; j++)
                {
                    var closeNote = laneNotes[j];
                    
                    if (closeNote.NoteType == NoteType.Close)
                    {
                        note.Length = closeNote.Time - note.Time;
                        laneNotes.RemoveAt(j);
                        break;
                    }
                }
            }
        }
    }
    
    // HoldEnd, Close ノーツ削除
    notes.RemoveAll(n => 
        n.NoteType == NoteType.HoldEnd || 
        n.NoteType == NoteType.Close
    );
}
```

---

## ノーツ検証

```csharp
public static bool ValidateNote(ParsedNote note)
{
    // 時間検証
    if (note.Time < 0)
    {
        MelonLogger.Warning($"不正な時間: {note.Time}");
        return false;
    }
    
    // レーン検証
    if (note.Lane < 0 || note.Lane > 9)
    {
        MelonLogger.Warning($"不正なレーン: {note.Lane}");
        return false;
    }
    
    // ホールド長検証
    if ((note.NoteType == NoteType.Long || note.NoteType == NoteType.Open) 
        && note.Length <= 0)
    {
        MelonLogger.Warning($"不正なホールド長: {note.Length}");
        return false;
    }
    
    return true;
}
```

---

## ノーツソート

```csharp
public static void SortNotes(List<ParsedNote> notes)
{
    // 時間 -> レーン順でソート
    notes.Sort((a, b) =>
    {
        int timeCompare = a.Time.CompareTo(b.Time);
        if (timeCompare != 0)
            return timeCompare;
        
        return a.Lane.CompareTo(b.Lane);
    });
}
```

---

## ノーツ統計

```csharp
public static void LogNoteStatistics(List<ParsedNote> notes)
{
    var total = notes.Count;
    var normal = notes.Count(n => n.NoteType == NoteType.Normal);
    var hold = notes.Count(n => n.NoteType == NoteType.Long);
    var open = notes.Count(n => n.NoteType == NoteType.Open);
    
    MelonLogger.Msg($"=== ノーツ統計 ===");
    MelonLogger.Msg($"総ノーツ: {total}");
    MelonLogger.Msg($"通常: {normal}");
    MelonLogger.Msg($"ホールド: {hold}");
    MelonLogger.Msg($"オープン: {open}");
    
    // レーン別統計
    var byLane = notes.GroupBy(n => n.Lane);
    foreach (var group in byLane.OrderBy(g => g.Key))
    {
        MelonLogger.Msg($"レーン {group.Key}: {group.Count()} 個");
    }
}
```

---

## ノーツデバッグ

```csharp
public static void LogNoteDetails(object note)
{
    var type = note.GetType();
    
    MelonLogger.Msg($"=== {type.Name} ===");
    
    // 主要フィールド
    var timing = GetField(note, "timing");
    var lane = GetField(note, "targetLane");
    var nType = GetField(note, "nType");
    var nColor = GetField(note, "nColor");
    
    MelonLogger.Msg($"Timing: {timing}");
    MelonLogger.Msg($"Lane: {lane}");
    MelonLogger.Msg($"Type: {nType}");
    MelonLogger.Msg($"Color: {nColor}");
    
    // ホールドノーツ追加情報
    if (type.Name.Contains("HoldNote"))
    {
        var duration = GetField(note, "duration");
        var tickTime = GetField(note, "tickTime") as float[];
        
        MelonLogger.Msg($"Duration: {duration}");
        MelonLogger.Msg($"TickTime Length: {tickTime?.Length}");
        
        if (tickTime != null && tickTime.Length > 0)
        {
            MelonLogger.Msg($"First Tick: {tickTime[0]}");
            MelonLogger.Msg($"Last Tick: {tickTime[tickTime.Length - 1]}");
        }
    }
}
```

---

## ノーツスキン（カスタムスプライト）

上記が BMS データをゲームノーツオブジェクトへ変換／注入するフローである一方、この節はすでに生成されたノーツの**視覚的スキン**を差し替える別機能です（元は `InventoryPopup` MOD から移植、`H:\source\repos\InventoryPopup`）。

### フック地点

`RhythmGame.NoteGenerator.Generate(LaneIndex, Note)` の Postfix で返された `RG_NoteObject` を受け取って処理します。プロジェクトから `Assembly-CSharp` を直接参照しないため `object` で受け取り、リフレクションで `RectTransform` フィールドにアクセスします。

```csharp
// RhythmGame.RG_NoteObject の実フィールド（デコンパイル基準）
[SerializeField] private RectTransform shortNote;    // メインノーツ本体
[SerializeField] private RectTransform holdTexture;   // ホールド本体
[SerializeField] private RectTransform tailNote;      // ホールド末尾
```

### 処理順序（`Hooks/GameplayHooks.cs` の `NoteSpriteHook`）

`config.txt` の `CustomNotes=0` なら以下の処理をすべてスキップします（レンダラー復元の `SetNativeSize` も行わないため元と完全に同一）。設定はプレイシーン突入時に再読込されるため次曲から反映されます。

1. `Generate` の戻り値（`RG_NoteObject`）から `gameObject` 名（例: `_Blue(Clone)`、`Default_Blue(Clone)`）を読み、ノーツタイプ（`Blue`/`Red`/`Gate`）を抽出します（`CustomNoteSpriteLoader.ExtractNoteType`）。末尾に `(Clone)` が付くためアンダースコア位置で切らず `_blue`/`_red`/`_gate` 含有（大文字小文字無視）で判別します。
2. `shortNote`/`tailNote`/`holdTexture` フィールドをリフレクションで取得し `Image.sprite` を差し替えます。
   - `shortNote`: フォールバック無し（Gate のみ Blue へフォールバック）
   - `tailNote`/`holdTexture`: `[Type][Suffix]` → `[Suffix][Type]` → `[Suffix]` → 共用名の順で探索、無ければ適用しない
3. `NoteRendererRecovery.RecoverNoteRenderer` で `Image.SetNativeSize()` + `SetAllDirty()` を呼び出し、スプライト差し替え直後に UI が更新されない問題を解消します。

### スプライトソース

`CustomNoteSpriteLoader` が `{ゲームインストールフォルダ}\CustomNotes\*.png` を読み `Sprite.Create` で変換し、ファイル名基準（大文字小文字無視）でキャッシュします。フォルダ規則は `01-user-guide/INSTALL_AND_LAYOUT.md` 5 節参照。`Thumbnail.png` はノーツ照合から除外しインベントリ一覧スロット画像にのみ使います。

サンプル画像は [`note-skins/`](../../sxtg2%20커스텀%20리드미/02-systems/note-skins/) にあります。`blue.png`/`red.png` は基本ヘッド画像で、`눈송이`・`왓카`・`컬러풀` は完成スキン例（レッド／ブルー 1 対）です。

### インベントリノーツスキン項目（`Features/CustomNoteSkinFeature.cs`、2026-10-12 追加）

ゲームのノーツスキンは `InventoryItem` CSV から読んだ `Util.items["NoteSkin"]` 一覧であり、選ぶと `userData.noteSkin` に ID が入ります。プレイではその ID でノーツプレハブフォルダ（`Util.GetNoteSkinDir` → `Rhythm Game Part/PlayScene/NoteSkin/{ID}/`）とヒットエフェクト（`Lane.PlayShortEffect(noteSkinName)` → アニメーター状態名）を探します。そのため実在しないスキン ID が `userData.noteSkin` に残るとプレハブが null になりエフェクトも出なくなります。MOD を削除した後も同様です。

- **項目追加**: `Setter_NoteSkin.OnInitialize` Prefix でノーツ PNG があれば一覧末尾に ID `sxtg2Custom` 項目を追加。名前／説明は `CSVParser.GetLocalizedString` Prefix が `NoteSkin_sxtg2Custom_*` キーのみに応答（KR/JP/EN）。サムネイルは `InventoryItemInfo.GetThumbnailSprite` Prefix（`Thumbnail.png`、無ければ元のハテナアイコン）。
- **装備状態は config が記憶**: カーソルがカスタムに来ると元処理が `userData.noteSkin = "sxtg2Custom"` を入れますが、`ChangeCursorDelta` Finalizer が即座にベーススキン `Default` に戻し `CustomNotes=1` を `config.txt` に書き込みます。別スキンに移ると `CustomNotes=0`。そのためセーブには常に本物のスキン ID のみが残ります。安全装置として `UserAccountModule.SaveUserData` Prefix と `Util.GetNoteSkinDir` Prefix もカスタム ID を `Default` に変換します。
- **再度開くとき**: 元の `OnInitialize` は `userData.noteSkin`（= `Default`）位置にカーソルを合わせます。このとき `ChangeCursorDelta(0)` が呼ばれても `CustomNotes` は触らず（初期化中フラグ）、Postfix でカスタムが装備中なら元と同じ手順（`SelectIndex` → `ChangeCursorDelta(0)`）でカーソルをカスタム項目へ移します。
- **プレビュー**: `InventoryPopup.RefreshNoteGenerate(string)` Prefix がカスタム ID を `Default` に変えてプレハブを読み込ませ、そのインベントリの `currentGear` 配下で `RG_NoteObject.SetTiming` が呼ばれたノーツのみに `NoteSpriteHook.ApplyCustomSkin` を適用します（プレイノーツと同一関数）。インベントリを開くとき（引数なし呼び出し）はカスタム装備中ならカスタムで表示します。
- **選曲確認画面**: `ConfirmWindow.RefreshItemInfo` Postfix がカスタム装備時にノーツ欄と名前をカスタムに差し替えて表示します。
- ベーススキンが `Default` なので PNG が無いノーツ（白ノーツ等）とヒットエフェクトは `Default` のものが使われます。従来通り `config.txt` で `CustomNotes=1` のみをオンにし別スキンを装備した状態（インベントリを経由しない場合）ではそのスキンの上に重ねて表示します。

---

## ノーツ揺れ演出（`NoteSway`、2026-07-27 追加）

ノーツが雪片のように左右へ揺れながら落ちてくる純粋な視覚効果です。`SaveCustomKey/config.txt` の `NoteSway` 項目でオンにします（既定オフ）。実装は `Hooks/GameplayHooks.cs` の `NoteSwayHook`。

### なぜルートを揺らすのか

元の `RG_NoteObject.CalculatePosition(curTime)` は **x を常に 0 固定** にしたまま子要素の y のみをセットします。

```csharp
shortNote.anchoredPosition = new Vector3(0f, num, 0f);
if (Duration != 0f)
{
    holdMask.sizeDelta        = (x, num2 - num);           // 長さ = テールy - ヘッドy
    holdMask.anchoredPosition = (0, num + (num2-num)/2);   // 中心
    holdTexture.anchoredPosition = (0, -holdMask.y + 450); // マスク移動を相殺
    tailNote.anchoredPosition = (0, num2);
}
```

ホールド本体は**単一 RectTransform 長方形**なので S 字に曲げられません。よって子ではなく `RG_NoteObject` の**ルート RectTransform** を丸ごと動かす方式を採用しています。

- ヘッド・本体・テールが一体（硬い棒）として動きます（最新ゲームバージョンの演出もこの形態であることをユーザーが確認済み）。
- `holdMask` だけ x 方向に動かすと内部の `holdTexture` が相対的にずれて模様だけ逆に滑って見えます（元コードが y 軸でまさにその補正を行っている）。ルートを動かせばマスクとテクスチャが一緒に動くためこの問題が起きません。
- ルートの x はゲーム側が触りません。`ForceSetPosition` が唯一ルートに触れるメソッドですが現行ビルドでは**呼び出し箇所がありません**。そのため初回観測時の x を基準点（`BaseX`）としてキャプチャしても安全です。

### 揺れの式

```text
offset = amplitude * sin(curTime * speed * 2π + phase)
```

- `curTime` は曲進行時間（`Time.time` ではない）なのでポーズすると揺れも止まります。
- `phase` は `Mathf.Repeat(Timing * 12.9898f, 2π)` — ノーツごとに位相を散らしバラバラに揺れるようにします。`Timing` ベースで決定論的なのでリトライしても同じ軌跡になります。
- `NoteSwayDamping` がオンなら判定線到達 `NoteSwayDampingTime` 秒前から振幅が 0 へ収束します。画面上部ではひらひら揺れ、叩くときは定位置に戻るため精度に影響しません。

### 判定との関係

判定は `RG_PS_Judgement.TryJudgeShortNote` が `Note.timing` と時間のみを比較し画面位置を見ません。そのため振幅をどれだけ大きくしても**判定に一切影響しません**。

### 注意

`Lane` プレハブに `RectMask2D` が付いていると、振幅が大きいときにレーン外へ出たノーツが切れます。プレハブ設定のためコードからは確認できず、既定値（`12px`）から始めて実画面を見ながら調整してください。

状態（`BaseX`/`Phase`）はノーツインスタンス ID ごとにキャッシュし、シーン遷移時に `NoteSwayHook.Reset()` でクリアします。

---

## ノーツスピードカオス（`NoteSpeedChaos`、2026-07-27 追加）

ノーツごとに落下速度倍率を変える**チャレンジ用**機能です。`SaveCustomKey/config.txt` の `NoteSpeedChaos` でオンにします（既定オフ）。実装は `Hooks/GameplayHooks.cs` の `NoteSpeedChaosHook`。

### なぜ「チャレンジ用」なのか

元の位置式は全ノーツが同じ `noteSpeed` を使います。

```csharp
y = Max((Timing - curTime) * noteSpeed * 2.5f, 0f)
```

ここで倍率をノーツごとに変えると**ノーツ同士が互いに追い越します**。たとえば 10 秒のノーツに倍率 1.8、12 秒のノーツに倍率 0.6 を与えると後から叩くノーツが画面上より下に描かれます。視認難度を上げる目的の意図された動作ですが、**正常な SV（スクロール速度変化）とは別物**である点に注意してください。

本来の SV はノーツ別倍率ではなく曲全体で 1 つの累積距離関数 `F(t)` を作り、`y = (F(Timing) - F(curTime)) * 2.5f` で計算します。`F` が単調増加なので順序が絶対逆転せず、傾き 0 で STOP、負で逆スクロールになります。カスタム曲で BPM 変化を使っていなかったため未実装としています。

### ホールド処理

元処理が `holdMask.sizeDelta.y` に `テールy - ヘッドy` を入れているため、ヘッドと長さに同倍率を掛け、テールを `ヘッド + 長さ` で再計算します。速いホールドは細長く、遅いホールドは短く見えます。マスクを動かしたため `holdTexture` オフセット補正（`-holdMask.y + holdTextureYOffset`）も元と同じ式で掛け直し、模様が逆にずれないようにします。

### ノーツ先行生成時間の調整

`NoteGenerator.CheckNoteGenerate` は**速度と無関係に**固定時間基準でノーツを生成します。

```csharp
private readonly float notePreGenerateTime = 3f;
if (_curTime + notePreGenerateTime >= note.timing) { Generate(...); }
```

倍率 1 未満（遅い）ノーツは生成時点で既に画面内側に居るべきなのに、そのままだと虚空から飛び出します。そのため `NoteGenerator.Start` Postfix で `notePreGenerateTime` を `3 / 最低倍率` に伸ばします。`private readonly` ですがインスタンスフィールドのためリフレクション `SetValue` が動作します。

### 倍率決定

- `NoteSpeedChaosPerLane=0`: `Timing` をシードにノーツごとに異なる倍率（完全カオス）
- `NoteSpeedChaosPerLane=1`: 親 `NoteGroup`（レーン）のインスタンス ID をシードにレーンごとに異なる倍率。同一レーン内では順序が維持されるため視認可能です。

シードベースで決定論的なのでリトライしても同じパターンになります。`Min > Max` で書いておくと設定読込時に両者を入れ替えます。

### 判定との関係

`NoteSway` 同様、判定は `Note.timing` と時間のみを比較するため**精度自体には影響しません**。難しく感じるのは純粋に視認難度のためです。

---

## サドゥン / ヒドゥン（`LaneCover`、2026-10-11 追加）

`config.txt` の `Sudden`（上部隠し %）・`Hidden`（判定線側隠し %）で有効にするチャレンジ機能です。両方 0 なら何もしません。実装は `Hooks/GameplayHooks.cs` の `LaneCoverHook`（`NoteGenerator.Generate` Postfix）。

### なぜアルファではなくクリッピングなのか

ノーツを透明度で丸ごと隠すとホールド本体が隠し境界に掛かった際「境界外半分だけ」隠すことができません。そこで生成されたノーツルートごとに `RectMask2D` を付け、`padding` で見える帯（横は無制限、縦は [ヒドゥン境界, サドゥン境界]）だけを残します。ホールド本体の既存マスク（`holdMask`）とは Unity が積集合で処理します。`softness`（= `LaneCoverSoftness`）で境界をぼかします。Unity 2020.3 のため `RectMask2D.padding`/`softness` が使えます。

### 境界計算

- `CalculatePosition` は子の y を `(Timing - curTime) * noteSpeed * 2.5` とするためノーツルートローカル `y = 0` が判定線です。正確には `shortNote` のアンカー基準点（`rect.yMin + rect.height * Lerp(anchorMin.y, anchorMax.y, pivot.y)`）。
- 割合（%）は**実際の画面ピクセル**で測ります: 判定線～ノーツが降ってくる画面端が 100%。ギアが `ScreenSpaceCamera` キャンバス内でカメラ手前奥深く（`Gear Layer` z = 1256、`Lane Group` スケール 2.5）に透視投影されるため、キャンバス座標で測ると 100% が画面端ではなく画面 y 約 206px で終わってしまいました（サドゥン 30% が実際は画面レーンの約 57% を隠す）。現在はカメラで投影した画面 y が目標値になるレーン上の距離を二分探索で求めます（レーンごとにフレームあたり 1 回、`TryGetLaneDistances`）。
- `RectMask2D` はパディングをルートキャンバス座標系で適用するため（`Clipping.FindCullAndClipWorldRect`）、境界もその座標系へ変換して計算します。レーンが縦向きでなければ（横成分が大きければ）適用せず警告を 1 回出します。
- **パディングは毎フレーム再計算します**（`RG_NoteObject.CalculatePosition` Postfix、値が実際に変わったときのみ代入）。最初は生成時 1 回のみ計算していましたが、最初のノーツは曲開始 3 秒前のレーン展開アニメーション途中に生成されるため判定線が最終位置よりずっと下（キャンバス y 約 -435、実際約 -180）で測定され、その帯がノーツに固定されてノーツが丸ごと見えなくなりました（2026-10-11 実ゲーム）。計算に失敗したフレームは「隠さない」状態にします（見えないより良いため）。
- 判定線はアンカー基準点ではなく**「現在の `shortNote` 画像中心 − まだ残っている落下距離（`anchoredPosition.y`）」**で測ります。このゲームのノーツプレハブはアンカー基準点（キャンバス y 約 -435、レーン底部）と実際に合う位置（約 -180）が異なります。
- **ノーツルート矩形を縦に伸ばします**（`TryExpandRootRect`）。`RectMask2D.PerformClipping` はクリップ帯がマスクオブジェクト自身の矩形と重ならないと子要素を**すべてカリング**します（`UnityEngine.UI` デコンパイルで確認）。ノーツルートの矩形はレーン底部の小さな点であるため帯と重ならずノーツが丸ごと消えました（「ブラインド」の真因）。高さを 20000 に伸ばしつつピボットを `アンカー - (旧高さ/新高さ)×(アンカー - 旧ピボット)` に移して子のアンカー基準点をそのままにします。ルート・子アンカーが縦ストレッチされているかルート自体が描画する場合は伸ばさず隠しも適用しません。それでも帯と矩形が重ならないフレームは隠しません。
- ノーツをコンテナへ移す方式は使いません: ゲートが開くときゲームが GATE レーン `NoteGroup` の直系子ごとに `GetComponent<Animator>().Play("Note Appearance")` を呼ぶためです（`RG_PS_Judgement`）。
- `LaneCoverDebug=1` なら計算した判定線（赤）・旧アンカー判定線（黄）・隠し境界（水色）・フェード終了箇所（黄緑）を画面に線で描きます。

### フェードイン / フェードアウト（`FadeIn*` / `FadeOut*`、2026-10-12 追加）

設定はオン + 開始位置 + 長さ（`FadeIn`/`FadeInStart`/`FadeInLength`、`FadeOut`/`FadeOutStart`/`FadeOutLength`）であり、サドゥン／ヒドゥンと合成してレーン上の 4 つの位置へ変換する規則は `Helpers/LaneCoverBand.cs` に分離しています（Unity 非依存のため `sxtg2.LogicTests` で検証）。位置は判定線 = 0%、画面端 = 100%。

```text
100 ── FarEdge     これより上は見えない（サドゥン境界 / フェードイン開始のうち低い方）
       FarOpaque   ここまで降りる間に透明 -> 不透明 (FadeInStart - FadeInLength)
       （完全に見える区間）
       NearOpaque  ここから不透明 -> 透明 (FadeOutStart)
0 ──── NearEdge    これより下は見えない（ヒドゥン境界 / フェードアウト終了のうち高い方）
```

- 同じ側にサドゥンとフェードインを同時にオンにすると、より多く隠す側が境界となり、完全に見え始める場所はフェード設定に従います（フェードインがサドゥンに隠れた箇所から始まる場合はサドゥン境界で透明から現れます）。ヒドゥンとフェードアウトも同様です。
- フェードは同じ `RectMask2D` の `softness` で作ります。Unity 2020.3 の `UI/Default` シェーダはクリップ境界から内側へ距離 d の地点のアルファに `saturate(2d / (softness + 4*ピクセル))` を掛けるため、境界から **`softness/2`** 内側までアルファが 0 → 1 に上がります。よってフェード区間長（マスクキャンバス単位）の 2 倍を `softness` に与えます。
- フェード終了位置も境界と同じ方法（画面ピクセル割合 → 二分探索）でレーン上の距離を求めます（`LaneDistances.NearOpaque`/`FarOpaque`）。
- `softness` は上下境界に**同じ値**で掛かるため境界ごとに別々に指定できません。マスクがノーツごとにあるためノーツ頭（`shortNote` 中心）が近い側の境界幅をそのノーツに使います。頭は一度に片方の境界付近にしか居ないため頭が現れたり消えたりする見た目は正確です。両境界に同時に掛かるほど長いホールド本体は遠い側のぼかし幅が異なる場合があります（頭がレーン中央を通過するときにそちらのぼかしが変わります）。
- フェードが無い境界は従来通り `LaneCoverSoftness`。`Apply` はパディングと `softness` をそれぞれ変わったときだけ代入します。
- 透視投影のため同じ % でも上側（遠い側）の方がキャンバス単位でずっと長くなります。`softness` は 20000 で上限を設けます。
- 設定検証（`SaveCustomKeyConfig.Validate`）: 見える区間（`FarEdge - NearEdge`）が 10% より狭いとフェードイン／アウトを無効にします。`FarOpaque < NearOpaque`（フェードイン終了前にフェードアウト開始）は警告のみ出します。

### 判定との関係 / 確認方法

判定は時間のみを見るため精度への影響はありません。最初のノーツに適用される際に `[LaneCover]` ログ（判定線、境界・フェード終了の画面 y、ノーツシェーダを含む）が 1 回出力され、判定線が大きく動くとシーンごとに最大 4 行ログが出ます。ノーツシェーダが UI クリップ非対応のカスタムシェーダであればログが出ても画面上では切れない場合があります。
