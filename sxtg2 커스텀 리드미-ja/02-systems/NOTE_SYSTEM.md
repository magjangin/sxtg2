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

---

## 続き (Part 2)

- [NOTE_SYSTEM_PART2.md](NOTE_SYSTEM_PART2.md)
