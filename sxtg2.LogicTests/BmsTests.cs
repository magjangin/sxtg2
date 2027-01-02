using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static partial class Program
{
    private static void ParseBmsFromText_ParsesBasicNotesAndLengths()
    {
        string bms = """
#BPM 150
#00111:0102
#00211:0003
""";

        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        Assert.True(result!.BaseBpm == 150f, $"예상 BPM 150, 실제 {result.BaseBpm}");
        Assert.True(result!.Notes.Count == 2, $"예상 노트 수 2, 실제 {result.Notes.Count}");

        var normal = result.Notes.SingleOrDefault(n => n.NoteType == BmsParser.NoteType.Normal);
        var longStart = result.Notes.SingleOrDefault(n => n.NoteType == BmsParser.NoteType.Long);

        Assert.NotNull(normal, "Normal 노트가 없습니다.");
        Assert.NotNull(longStart, "Long 시작 노트가 없습니다.");
        Assert.True(Math.Abs(normal!.Time - 1.6f) < 0.0001f, $"예상 첫 노트 시각 1.6, 실제 {normal.Time}");
        Assert.True(longStart!.Length > 0f, "Long 노트 길이가 계산되지 않았습니다.");
    }

    private static void ParseBmsFromText_UsesThreeCharacterNoteValuesForExtendedWavKeys()
    {
        string bms = """
#BPM 150
#WAV001 normal.wav
#WAV00A scratch.wav
#WAV010 accent.wav
#00111:001002
#00211:000003
""";

        var result = BmsParser.ParseBmsFromText(bms, "inline extended wav");
        Assert.NotNull(result, "결과가 null입니다.");
        Assert.True(result!.Notes.Count == 2, $"예상 노트 수 2, 실제 {result.Notes.Count}");

        var normal = result.Notes.SingleOrDefault(n => n.NoteType == BmsParser.NoteType.Normal);
        var longStart = result.Notes.SingleOrDefault(n => n.NoteType == BmsParser.NoteType.Long);

        Assert.NotNull(normal, "3글자 Normal 노트가 없습니다.");
        Assert.NotNull(longStart, "3글자 Long 시작 노트가 없습니다.");
        Assert.True(normal!.OriginalNoteValue == "001", $"Normal 원본 값 예상 001, 실제 {normal.OriginalNoteValue}");
        Assert.True(longStart!.OriginalNoteValue == "002", $"Long 원본 값 예상 002, 실제 {longStart.OriginalNoteValue}");
        Assert.True(longStart.Length > 0f, "3글자 Long 노트 길이가 계산되지 않았습니다.");
    }

    private static void ParseBmsFromText_ReadsHeadersSeparatedByFullWidthBlanks()
    {
        foreach (char blank in new[] { '\u3000', '\u00A0', '\t' })
        {
            var result = BmsParser.ParseBmsFromText($"#BPM{blank}160\n#BPM01{blank}240\n#00108:01\n#00211:01000100\n");
            Assert.True(result!.BaseBpm == 160f, $"U+{(int)blank:X4}: 예상 BPM 160, 실제 {result.BaseBpm}");
            Assert.True(result.Notes.Select(n => Math.Round(n.Time, 3)).SequenceEqual(new[] { 2.5, 3.0 }),
                $"U+{(int)blank:X4}: 예상 2.5·3.0초, 실제 {string.Join(", ", result.Notes.Select(n => n.Time))}");
        }
    }

    private static void ParseBmsFromText_UsesBpmRegardlessOfHeaderOrder()
    {
        string bms = """
#00111:0100
#BPM 120
""";

        var result = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(result, "결과가 null입니다.");
        Assert.True(result!.BaseBpm == 120f, $"예상 BPM 120, 실제 {result.BaseBpm}");
        Assert.True(Math.Abs(result.Notes.Single().Time - 2f) < 0.0001f,
            $"예상 노트 시각 2.0, 실제 {result.Notes.Single().Time}");
    }

    private static void ParseBmsFromText_PairsOpenAndCloseNotes()
    {
        string bms = """
#BPM 150
#00111:0400
#00211:0005
""";

        var result = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(result, "결과가 null입니다.");
        var open = result!.Notes.SingleOrDefault(
            note => note.NoteType == BmsParser.NoteType.Open);
        Assert.NotNull(open, "Open 노트가 없습니다.");
        Assert.True(open!.Lane == 9, $"예상 Open 레인 9, 실제 {open.Lane}");
        Assert.True(open.Length > 0f, "Open/Close 길이가 계산되지 않았습니다.");
        Assert.True(result.Statistics.CloseNotes == 1,
            $"예상 Close 통계 1, 실제 {result.Statistics.CloseNotes}");
    }

    private static void ParseBmsFromText_PairsBackToBackGatesInAnyLineOrder()
    {
        // 2마디 첫 박자에 앞 게이트가 닫히고(채널 13) 다른 채널(11)에서 다음 게이트가 열린다. 120 BPM이라 한 마디 2초.
        foreach (string bms in new[]
        {
            "#BPM 120\n#00113:04\n#00211:04\n#00213:05\n#00311:05\n",
            "#BPM 120\n#00113:04\n#00213:05\n#00211:04\n#00311:05\n",
        })
        {
            var result = BmsParser.ParseBmsFromText(bms);
            Assert.NotNull(result, "결과가 null입니다.");
            float[] lengths = result!.Notes
                .Where(note => note.NoteType == BmsParser.NoteType.Open)
                .OrderBy(note => note.Time)
                .Select(note => note.Length)
                .ToArray();
            Assert.True(lengths.Length == 2 && lengths.All(length => Math.Abs(length - 2f) < 0.0001f),
                $"예상 게이트 길이 2, 2초, 실제 {string.Join(", ", lengths)}");
            Assert.True(result.Statistics.MissingEndNotes.Count == 0 && result.Statistics.OrphanEndNotes.Count == 0,
                "짝이 맞는 게이트를 짝 없음으로 셌습니다.");
        }
    }

    private static void ParseBmsFileWithStatistics_DetectsMissingAndOrphanEnd()
    {
        string bms = """
#BPM 120
#00111:0200
#00112:0003
""";

        var path = WriteTempBms(bms);
        try
        {
            var result = BmsParser.ParseBmsFileWithStatistics(path);
            Assert.NotNull(result, "파일 파싱 결과가 null입니다.");

            Assert.True(result!.Statistics.MissingEndNotes.Count >= 1, "MissingEndNotes가 비어 있습니다.");
            Assert.True(result.Statistics.OrphanEndNotes.Count >= 1, "OrphanEndNotes가 비어 있습니다.");
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void ParseBmsFileWithStatistics_UsesCacheForSamePath()
    {
        string bms = """
#BPM 120
#00111:0100
""";

        var path = WriteTempBms(bms);
        try
        {
            var first = BmsParser.ParseBmsFileWithStatistics(path);
            var second = BmsParser.ParseBmsFileWithStatistics(path);

            Assert.NotNull(first, "첫 파싱 결과가 null입니다.");
            Assert.NotNull(second, "두 번째 파싱 결과가 null입니다.");
            Assert.True(ReferenceEquals(first, second), "같은 파일 경로 캐시 결과가 동일 참조가 아닙니다.");
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void ParseBmsFromText_AppliesHexBpmChange()
    {
        // 0마디 시작에서 150, 1마디 가운데에서 0xC8 = 200으로 바뀐다.
        string bms = """
#BPM 150
#00103:00C8
#00211:01
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        // 0~1.5마디(6박) @150 = 2.4초, 1.5~2마디(2박) @200 = 0.6초 → 3.0초
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 3.0f) < 0.0001f, $"예상 3.0초, 실제 {time}");
    }

    private static void ParseBmsFromText_AppliesExtendedBpmChange()
    {
        string bms = """
#BPM 120
#BPM01 240
#00108:01
#00211:01
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @240 = 1.0초 → 3.0초
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 3.0f) < 0.0001f, $"예상 3.0초, 실제 {time}");
        Assert.True(result.BaseBpm == 120f, $"#BPM01 정의가 기본 BPM으로 읽혔습니다: {result.BaseBpm}");
    }

    private static void ParseBmsFromText_AppliesMeasureLength()
    {
        // 0마디가 3/4박자(0.75) → 1마디 시작은 3박 = 1.2초 @150
        string bms = """
#BPM 150
#00002:0.75
#00111:01
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 1.2f) < 0.0001f, $"예상 1.2초, 실제 {time}");
    }

    private static void ParseBmsFromText_HoldLengthSpansBpmChange()
    {
        // 홀드 시작 1마디(1.6초 @150), 2마디 시작에서 0xC8 = 200으로 변속, 끝 3마디(3.2 + 1.2 = 4.4초)
        string bms = """
#BPM 150
#00203:C8
#00111:02
#00311:03
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        var hold = result!.Notes.Single();
        Assert.True(Math.Abs(hold.Time - 1.6f) < 0.0001f, $"예상 시작 1.6초, 실제 {hold.Time}");
        Assert.True(Math.Abs(hold.Length - 2.8f) < 0.0001f, $"예상 길이 2.8초, 실제 {hold.Length}");
    }

    private static void Bms_ReadsOnlyOneBranch()
    {
        // 예전에는 #RANDOM/#IF·#SWITCH의 모든 갈래 노트가 겹쳐 들어갔다(v1.10.8).
        var chart = BmsParser.ParseBmsFromText(string.Join("\n",
            "#BPM 120",
            "#RANDOM 2",
            "#IF 1",
            "#00116:01",
            "#ENDIF",
            "#IF 2",
            "#00111:01",
            "#ENDIF",
            "#ENDRANDOM",
            "#SWITCH 2",
            "#CASE 2",
            "#00111:01",
            "#SKIP",
            "#CASE 1",
            "#00112:01",
            "#SKIP",
            "#DEF",
            "#00111:01",
            "#ENDSW"));
        Assert.NotNull(chart, "결과가 null입니다.");
        string lanes = string.Join(",", chart!.Notes.Select(n => n.Lane).OrderBy(l => l));
        Assert.True(lanes == "0,2", $"한 갈래만 읽어야 합니다(기대 레인 0,2): 실제 {lanes}");
    }

    private static void ParseBmsFromText_ResolvesExtendedBpmDefinedAfterChannel08()
    {
        string bms = """
#BPM 120
#00108:01
#00211:01
#BPM01 240
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @240 = 1.0초 → 3.0초
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 3.0f) < 0.0001f, $"#mmm08 뒤에 정의된 #BPM01이 적용되지 않았습니다: 예상 3.0초, 실제 {time}");
    }

    private static void ParseBmsFromText_ClampsExtremeLowBpm()
    {
        string bms = """
#BPM 0.0001
#00111:01
#00112:02
#00212:03
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        Assert.True(result!.BaseBpm >= 1f, $"최저 BPM 하한(1.0)이 적용되지 않았습니다: {result.BaseBpm}");

        string extBms = """
#BPM 120
#BPM01 0.00001
#00108:01
#00211:01
""";
        var extResult = BmsParser.ParseBmsFromText(extBms, "inline");
        Assert.NotNull(extResult, "확장 BPM 결과가 null입니다.");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @1(하한 클램프) = 240.0초 → 242.0초
        float extTime = extResult!.Notes.Single().Time;
        Assert.True(Math.Abs(extTime - 242.0f) < 0.01f, $"확장 BPM 최저 하한 클램프 예상 242.0초, 실제 {extTime}");
    }

    private static void ParseBmsFromText_TrimsNoteDataWhitespaceAndBreaksSameBeatTiesStably()
    {
        string bms = """
#BPM 120
#BPM01 240
#00103: 78
#00108: 01
#00211: 0100
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        // 1마디 시작 같은 박자에 #00103:78(120) 뒤 #00108:01(240)이 오므로 240이 유지되어 2.0 + 1.0 = 3.0초
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 3.0f) < 0.0001f, $"공백 트림 또는 동일 박자 변속 타이브레이크 실패: 예상 3.0초, 실제 {time}");
    }

    private static void ParseBmsFromText_AppliesStopWithThreeCharacterKeyInEvenLengthData()
    {
        // #STOP001 = 192(온음표 하나), 120 BPM에서 2초. 데이터 "001000"은 길이 6이라 2·3글자 모두 나눠떨어진다.
        string bms = """
#BPM 120
#STOP001 192
#00009:001000
#00111:0100
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        float time = result!.Notes.Single().Time;
        Assert.True(Math.Abs(time - 4.0f) < 0.0001f, $"3글자 STOP 키 해석 실패: 예상 4.0초, 실제 {time}");
    }

    private static void ParseBmsFromText_IgnoresHeaderLinesThatLookLikeData()
    {
        string bms = """
#BPM 120
#TITLE Vol.11: 0101
#SUBTITLE Part 16: 0102
#00111:0100
""";
        var result = BmsParser.ParseBmsFromText(bms, "inline");
        Assert.NotNull(result, "결과가 null입니다.");
        Assert.True(result!.Notes.Count == 1, $"헤더 줄이 노트로 읽혔습니다: {result.Notes.Count}개");
    }

    private static void ParseBmsFileWithStatistics_InvalidatesCacheWhenContentLengthChanges()
    {
        var path = WriteTempBms("#BPM 120\n#00111:0100\n");
        try
        {
            var first = BmsParser.ParseBmsFileWithStatistics(path);
            Assert.NotNull(first, "첫 파싱 결과가 null입니다.");
            var originalWriteTime = File.GetLastWriteTimeUtc(path);

            // 수정 시각이 같더라도 길이가 바뀌면 캐시를 무효화하고 다시 읽어야 한다.
            File.WriteAllText(path, "#BPM 120\n#00111:01010101\n");
            File.SetLastWriteTimeUtc(path, originalWriteTime);

            var second = BmsParser.ParseBmsFileWithStatistics(path);
            Assert.NotNull(second, "수정 후 파싱 결과가 null입니다.");
            Assert.True(!ReferenceEquals(first, second), "길이가 바뀐 파일에 옛 캐시 참조가 반환되었습니다.");
            Assert.True(second!.Notes.Count == 4, $"수정 후 노트 수 예상 4, 실제 {second.Notes.Count}");
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void ParseBmsFileWithStatistics_ReturnsNullOnInvalidPath()
    {
        var result = BmsParser.ParseBmsFileWithStatistics("Z:\\nonexistent_dir\\bad\0path.bms");
        Assert.True(result == null, "잘못된 경로는 예외 대신 null을 반환해야 합니다.");
    }

    private static void ParseBmsFromText_ReturnsNullForEmptyAndIgnoresUnknownChannels()
    {
        Assert.True(BmsParser.ParseBmsFromText("", "empty") == null, "빈 텍스트는 null을 반환해야 합니다.");
        Assert.True(BmsParser.ParseBmsFromText(null, "null") == null, "null 텍스트는 null을 반환해야 합니다.");

        string bms = """
#BPM 120
#00199:0101
#00111:0000
""";
        var result = BmsParser.ParseBmsFromText(bms, "unknown-channel");
        Assert.NotNull(result, "알 수 없는 채널만 있어도 결과는 null이 아니어야 합니다.");
        Assert.True(result!.Notes.Count == 0, $"노트 수가 0이어야 합니다: 실제 {result.Notes.Count}");
    }

    private static string WriteTempBms(string content)
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_logic_{Guid.NewGuid():N}.bms");
        File.WriteAllText(path, content);
        return path;
    }

    private static void ParseBmsFromText_SkipsNotesWithOverflowedTime()
    {
        // 마디 2의 길이가 넘치면 그 뒤 노트만 빠지고 앞쪽 노트는 그대로 남아야 한다.
        var baseline = BmsParser.ParseBmsFromText("#BPM 120\n#00111:01\n#00511:01\n");
        var overflow = BmsParser.ParseBmsFromText("#BPM 120\n#00202:1e308\n#00111:01\n#00511:01\n");
        Assert.NotNull(baseline, "기준 차트 해석 실패");
        Assert.NotNull(overflow, "넘치는 차트 해석 실패");
        Assert.True(baseline.Notes.Count == 2, $"기준 노트 수 2 기대, 실제 {baseline.Notes.Count}");
        Assert.True(overflow.Notes.Count == 1, $"넘친 노트만 빠져 1 기대, 실제 {overflow.Notes.Count}");
        Assert.True(overflow.Notes[0].Time == baseline.Notes[0].Time, "넘치기 전 노트의 시각이 바뀌면 안 된다");
        Assert.True(overflow.Statistics.TotalNotes == 1, "통계도 남은 노트 수와 같아야 한다");
    }

    private static void ParseBmsFromText_WavCommandsDoNotWidenNoteValues()
    {
        // #WAVCMD·#WAVVOL·#WAVPAN을 3자리 키음 이름으로 세면 노트 줄을 세 글자씩 잘라 노트가 거의 다 사라진다.
        const string Body = "#BPM 120\n#WAV01 a.wav\n#00111:01000100\n#00212:0001\n";
        var baseline = BmsParser.ParseBmsFromText(Body);
        Assert.True(baseline.Notes.Count == 3, $"기준 노트 수 3 기대, 실제 {baseline.Notes.Count}");
        foreach (string command in new[] { "#WAVCMD 00 01 60", "#WAVVOL 100", "#wavpan 01 20" })
        {
            var chart = BmsParser.ParseBmsFromText(command + "\n" + Body);
            Assert.True(chart.Notes.Count == 3, $"{command}: 노트 수 3 기대, 실제 {chart.Notes.Count}");
            for (int i = 0; i < 3; i++)
                Assert.True(chart.Notes[i].Time == baseline.Notes[i].Time, $"{command}: {i}번째 노트 시각이 바뀌면 안 된다");
        }

        var extended = BmsParser.ParseBmsFromText("#BPM 120\n#WAVCMD 00 01 60\n#WAV001 a.wav\n#00111:001000001000\n");
        Assert.True(extended.Notes.Count == 2, $"3자리 차트 노트 수 2 기대, 실제 {extended.Notes.Count}");
    }

    private static void ParseBmsFromText_DetectsThreeCharWavKeyWithColonSeparator()
    {
        var chart = BmsParser.ParseBmsFromText("#BPM 120\n#WAV001:kick.wav\n#00111:001000001000\n");
        Assert.NotNull(chart, "결과가 null입니다.");
        Assert.True(chart!.Notes.Count == 2, $"콜론 구분 3자리 WAV 차트 노트 수 2 기대, 실제 {chart.Notes.Count}");
        Assert.True(chart.Notes[0].OriginalNoteValue == "001", $"원본 값 001 기대, 실제 {chart.Notes[0].OriginalNoteValue}");
    }

    private static void ParseBmsFromText_IgnoresMalformedBpmAndStopKeys()
    {
        string bms = """
#BPM 120
#BPM:1 240
#BPM-1 240
#STOP:1 192
#STOP-1 192
#00108::1
#00109::1
#00211:01
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "결과가 null입니다.");
        // 비-base36 키(:1, -1)는 무시되어 기본 BPM 120 기준으로 2마디 시작 = 4.0초여야 한다.
        Assert.True(Math.Abs(chart!.Notes.Single().Time - 4.0f) < 0.0001f, $"잘못된 키가 적용됨: 실제 {chart.Notes.Single().Time}");

        string validBms = """
#BPM 120
#BPM01 240
#STOP01 192
#00108:01
#00109:01
#00211:01
""";
        var validChart = BmsParser.ParseBmsFromText(validBms);
        Assert.NotNull(validChart, "정상 키 차트 해석 실패");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @240 = 1.0초, STOP01(192) @240 = 1.0초 → 4.0초
        Assert.True(Math.Abs(validChart!.Notes.Single().Time - 4.0f) < 0.0001f, $"정상 확장 BPM/STOP 예상 4.0초, 실제 {validChart.Notes.Single().Time}");
    }

    private static void ParseBmsFromText_IgnoresNegativeAndNonFiniteTimingValues()
    {
        string bms = """
#BPM -120
#BPM NaN
#BPM Infinity
#BPM 120
#BPM01 -60
#BPM02 NaN
#BPM03 Infinity
#STOP01 -192
#STOP02 NaN
#STOP03 Infinity
#00002:-0.5
#00002:NaN
#00002:Infinity
#00108:010203
#00109:010203
#00211:01
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "결과가 null입니다.");
        Assert.True(chart!.BaseBpm == 120f, $"기본 BPM 120 기대, 실제 {chart.BaseBpm}");
        Assert.True(Math.Abs(chart.Notes.Single().Time - 4.0f) < 0.0001f, $"음수/비유한 타이밍 값이 무시되어야 함: 실제 {chart.Notes.Single().Time}");
    }

    private static void ParseBmsFromText_IgnoresMalformedWavKeyAndSpacedHexBpm()
    {
        // 비-base36 6글자 #WAV-01은 3자리 키음으로 오인되지 않아야 하며, 공백이 낀 #00103:00 C8은 무시되어야 한다.
        string bms = """
#BPM 120
#WAV-01 bad.wav
#00103:00 C8
#00211:0100
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "결과가 null입니다.");
        Assert.True(chart!.Notes.Count == 1, $"잘못된 #WAV-01 때문에 노트 수가 어긋남: 실제 {chart.Notes.Count}");
        Assert.True(Math.Abs(chart.Notes[0].Time - 4.0f) < 0.0001f, $"공백 낀 16진 BPM이 적용됨: 실제 {chart.Notes[0].Time}");
    }

    private static void ParseBmsFromText_SupportsStandaloneCarriageReturn()
    {
        var chart = BmsParser.ParseBmsFromText("#BPM 120\r#00111:0100\r#00211:01");
        Assert.NotNull(chart, "단독 CR 줄바꿈 차트 해석 실패");
        Assert.True(chart!.Notes.Count == 2, $"단독 CR 줄바꿈 노트 수 2 기대, 실제 {chart.Notes.Count}");
    }

    private static void ParseBmsFromText_IgnoresZeroTokensWhenChoosingDefinitionTokenWidth()
    {
        string bms = """
#BPM 120
#BPM00 999
#BPM001 240
#00108:001000
#00211:01
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "결과가 null입니다.");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @240 = 1.0초 → 3.0초
        Assert.True(Math.Abs(chart!.Notes.Single().Time - 3.0f) < 0.0001f, $"00 휴지 토큰 때문에 3자리 BPM 폭이 왜곡됨: 실제 {chart.Notes.Single().Time}");
    }

    private static void ParseBmsFromText_HandlesLineOrderShufflingAndLineEndings()
    {
        string baselineText = string.Join("\n",
            "#BPM 120",
            "#00111:01",
            "#00112:04",
            "#00211:04",
            "#00212:05",
            "#00311:05");
        string shuffledText = string.Join("\r\n",
            "#00311:05",
            "",
            "#00211:04",
            "#00212:05",
            "#00112:04",
            "#TITLE Example",
            "#00111:01",
            "#BPM 120");

        var a = BmsParser.ParseBmsFromText(baselineText);
        var b = BmsParser.ParseBmsFromText(shuffledText);
        Assert.NotNull(a, "기준 차트 파싱 실패");
        Assert.NotNull(b, "섞인 차트 파싱 실패");
        Assert.True(a!.Notes.Count == b!.Notes.Count, "노트 수가 다릅니다.");

        var orderedA = a.Notes.OrderBy(n => n.Time).ThenBy(n => n.Lane).ThenBy(n => n.NoteType).ToList();
        var orderedB = b.Notes.OrderBy(n => n.Time).ThenBy(n => n.Lane).ThenBy(n => n.NoteType).ToList();
        for (int i = 0; i < orderedA.Count; i++)
        {
            Assert.True(
                orderedA[i].Lane == orderedB[i].Lane &&
                orderedA[i].NoteType == orderedB[i].NoteType &&
                Math.Abs(orderedA[i].Time - orderedB[i].Time) < 0.0001f &&
                Math.Abs(orderedA[i].Length - orderedB[i].Length) < 0.0001f,
                $"노트 #{i} 불일치");
        }
    }

    private static void ParseBmsFromText_HandlesMixedWidthBpmDefinitions()
    {
        string bms = """
#BPM 120
#BPM01 180
#BPM002 240
#00108:002000
#00211:01
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "혼합 폭 BPM 차트 파싱 실패");
        // 0~1마디(4박) @120 = 2.0초, 1~2마디(4박) @240 = 1.0초 → 3.0초
        Assert.True(Math.Abs(chart!.Notes.Single().Time - 3.0f) < 0.0001f,
            $"혼합 폭 BPM 예상 3.0초, 실제 {chart.Notes.Single().Time}");
    }

    private static void ParseBmsFromText_StopAppliesOnlyAfterNoteAtSameBeat()
    {
        string bms = """
#BPM 120
#STOP01 96
#STOP02 192
#00109:01
#00109:02
#00111:01
#00211:01
""";
        var chart = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(chart, "STOP 차트 파싱 실패");
        var times = chart!.Notes.OrderBy(n => n.Time).Select(n => n.Time).ToArray();
        Assert.True(times.Length == 2, $"노트 수 2 기대, 실제 {times.Length}");
        // 1마디 시작 노트(2.0초)는 정지 전, 2마디 시작 노트는 2.0 + 2.0(한 마디) + 2.0(STOP02=192 @120) = 6.0초
        Assert.True(Math.Abs(times[0] - 2.0f) < 0.0001f, $"정지 시각 노트 예상 2.0초, 실제 {times[0]}");
        Assert.True(Math.Abs(times[1] - 6.0f) < 0.0001f, $"정지 이후 노트 예상 6.0초, 실제 {times[1]}");
    }

    private static void BmsParser_ParseBmsFromLines_HandlesNullAndCommentOnly()
    {
        Assert.True(BmsParser.ParseBmsFromLines(null) is null, "null 줄 배열은 null을 반환해야 합니다.");
        var empty = BmsParser.ParseBmsFromLines(new[] { "", "   ", "; comment" });
        Assert.NotNull(empty, "빈/주석 차트도 기본 결과를 반환해야 합니다.");
        Assert.True(empty!.Notes.Count == 0, "주석만 있는 차트는 노트가 0개여야 합니다.");
    }

    private static void BmsControlFlow_HandlesPinnedNestedAndMismatchedBlocks()
    {
        // 제어 구문이 없으면 동일 참조를 돌려준다(불필요한 할당 없음).
        string[] plain = { "#BPM 120", "#00111:01" };
        Assert.True(ReferenceEquals(BmsControlFlow.Apply(plain, out var plainReport), plain), "제어 구문 없을 때 동일 배열 참조 유지 실패");
        Assert.True(!plainReport.HasControlFlow, "제어 구문 없음 보고 오류");

        // #SETRANDOM 2 + 중첩 #SETSWITCH 3(#DEF 폴백) + 닫히지 않은 #IF
        string[] nested =
        {
            "#BPM 120",
            "#SETRANDOM 2",
            "#IF 1",
            "#00111:01",
            "#ELSE",
            "#SETSWITCH 3",
            "#CASE 1",
            "#00112:01",
            "#SKIP",
            "#DEF",
            "#00113:01",
            "#ENDSW",
            "#ENDIF",
            "#ENDRANDOM",
            "#ENDIF"
        };
        string[] filtered = BmsControlFlow.Apply(nested, out var report);
        Assert.True(report.RandomBlocks == 1 && report.SwitchBlocks == 1, $"블록 집계 오류: R={report.RandomBlocks}, S={report.SwitchBlocks}");
        Assert.True(report.UnpinnedBlocks == 0, $"고정 블록이 unpinned로 집계됨: {report.UnpinnedBlocks}");
        Assert.True(report.Mismatches == 1, $"여분 #ENDIF 불일치 1 기대, 실제 {report.Mismatches}");
        Assert.True(filtered.Contains("#00113:01") && !filtered.Contains("#00111:01") && !filtered.Contains("#00112:01"),
            "중첩 분기 필터링 결과가 예상과 다릅니다.");

        // 닫히지 않은 #IF는 UnclosedBlocks와 Mismatches 모두에 잡혀야 한다.
        BmsControlFlow.Apply(new[] { "#RANDOM 2", "#IF 1", "#00111:01" }, out var unclosedReport);
        Assert.True(unclosedReport.UnclosedBlocks == 1 && unclosedReport.Mismatches == 1 && unclosedReport.UnpinnedBlocks == 1,
            $"미종료 블록 보고 오류: unclosed={unclosedReport.UnclosedBlocks}, mismatch={unclosedReport.Mismatches}, unpinned={unclosedReport.UnpinnedBlocks}");
    }

    private static void ParseBmsFromText_CombinesThreeCharWavBpmStopAndMeasureLength()
    {
        // 0마디 0.5배(2박) @120 = 1.0초 → 1마디 시작에서 BPM001(240) + STOP001(192 @240 = 1.0초) → 2마디 시작(1.0 + 1.0(4박@240) + 1.0(STOP) = 3.0초)
        string bms = """
#BPM 120
#WAV001 hit.wav
#BPM001 240
#STOP001 192
#00002:0.5
#00108:001
#00109:001
#00211:001
""";
        var result = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(result, "복합 3자리 차트 파싱 실패");
        var note = result!.Notes.Single();
        Assert.True(note.OriginalNoteValue == "001", $"3자리 원본 값 001 기대, 실제 {note.OriginalNoteValue}");
        Assert.True(Math.Abs(note.Time - 3.0f) < 0.0001f, $"예상 3.0초, 실제 {note.Time}");
    }

    private static void ParseBmsFromText_PairsThreeBackToBackGatesInAnyOrder()
    {
        string bms = string.Join("\n",
            "#BPM 120",
            "#00411:05",
            "#00311:04",
            "#00312:05",
            "#00212:04",
            "#00211:05",
            "#00111:04");
        var result = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(result, "연속 3개 게이트 파싱 실패");
        float[] lengths = result!.Notes.OrderBy(n => n.Time).Select(n => n.Length).ToArray();
        Assert.True(lengths.Length == 3 && lengths.All(l => Math.Abs(l - 2f) < 0.0001f),
            $"연속 3개 게이트 길이 2,2,2 기대, 실제 {string.Join(", ", lengths)}");
        Assert.True(result.Statistics.MissingEndNotes.Count == 0 && result.Statistics.OrphanEndNotes.Count == 0,
            "연속 3개 게이트에서 짝 누락이 발생했습니다.");
    }

    private static void ParseBmsFromText_HandlesMultipleHexBpmChangesInOneMeasure()
    {
        // 0마디 4박 @120 = 2.0초
        // 1마디 0~2박 @120 = 1.0초, 1마디 2~4박 @240(0xF0) = 0.5초 -> 2마디 시작 = 3.5초
        string bms = """
#BPM 120
#00103:78F0
#00211:01
""";
        var result = BmsParser.ParseBmsFromText(bms);
        Assert.NotNull(result, "한 마디 복수 16진 변속 파싱 실패");
        Assert.True(Math.Abs(result!.Notes.Single().Time - 3.5f) < 0.0001f, $"예상 3.5초, 실제 {result.Notes.Single().Time}");
    }
}
