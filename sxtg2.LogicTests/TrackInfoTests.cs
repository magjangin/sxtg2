using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static partial class Program
{
    private static TrackInfoParser.TrackInfo ReadInfo(byte[] bytes)
    {
        string dir = Path.Combine(Path.GetTempPath(), "sxtg2-info-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllBytes(Path.Combine(dir, "info.txt"), bytes);
            return TrackInfoParser.ParseTrackInfo(dir, "info");
        }
        finally { Directory.Delete(dir, true); }
    }

    private static TrackInfoParser.TrackInfo ReadInfo(params string[] lines) => ReadInfo(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", lines)));

    /// <summary>같은 항목은 마지막 값을 쓰므로, 뒤에 적은 원곡·BGA·자켓·앨범 크레딧이 곡 제목·아티스트를 덮어썼다.</summary>
    private static void TrackInfo_OtherCreditsDoNotReplaceTitleAndArtist()
    {
        foreach (string other in new[] { "BGA 아티스트", "BGA artist", "원곡 아티스트", "Original Artist", "자켓 아티스트", "Jacket Artist", "앨범 아티스트", "Album Artist", "원곡 제목", "Original Title", "Album Title", "부제" })
        {
            var info = ReadInfo("제목 : A", "아티스트 : B", other + " : C");
            Assert.True(info.Title == "A" && info.Artist == "B", $"{other}: 제목={info.Title} 아티스트={info.Artist}");
        }
    }

    /// <summary>읽지 못한 칸을 버리면 뒤 난이도가 앞으로 당겨졌다("3, 6, -, 12" → 3/6/12/12).</summary>
    private static void TrackInfo_DifficultySlotsKeepTheirPlace()
    {
        foreach (var (text, expected) in new[]
        {
            ("3, 6, -, 12", "3 6 -1 12"), ("3, 6, 9+, 12", "3 6 9 12"), ("Lv.3, Lv.6", "3 6"), ("3/6/9/12", "3 6 9 12"),
            ("３，６，９，１２", "3 6 9 12"), ("3 6 9 12", "3 6 9 12"), ("3, 6,, 9,", "3 6 9"), ("1, -5, 7", "1 -1 7"), ("0, 4", "0 4"),
            ("comet, nova", ""), ("99999999999", ""),
        })
        {
            string got = string.Join(" ", ReadInfo("난이도 : " + text).Difficulties);
            Assert.True(got == expected, $"'{text}' → '{got}' (기대 '{expected}')");
        }
    }

    private static void TrackInfo_ReadsFullWidthColonAndCjkKeys()
    {
        foreach (var lines in new[]
        {
            new[] { "제목：A", "아티스트：B", "난이도：1, 4" },
            new[] { "歌名：A", "曲师：B", "难度：1, 4" },
            new[] { "曲名: A", "作曲: B", "難易度: 1, 4" },
            new[] { "제목 = A", "artist=B", "난이도＝1, 4" },
        })
        {
            var info = ReadInfo(lines);
            Assert.True(info.Title == "A" && info.Artist == "B" && string.Join(" ", info.Difficulties) == "1 4", $"{lines[0]}: {info.Title}/{info.Artist}/{string.Join(" ", info.Difficulties)}");
        }
    }

    /// <summary>게임 Mono에는 한국어·일본어 코드 페이지가 없다. 두 인코딩은 서로의 바이트를 오류 없이 읽어 내므로 내용으로 고른다.</summary>
    private static void LegacyTextDecoder_ReadsKoreanAndJapaneseFiles()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        foreach (bool preferJapanese in new[] { false, true })
        {
            foreach (string title in new[] { "봄날", "하얀 그리움", "ㅋㅋㅋ 노래", "제목 : 별" })
                Check(949, title, preferJapanese);
            foreach (string title in new[] { "あ", "どりーむもーど", "桜の季節", "①②③のうた" })
                Check(932, title, preferJapanese);
        }
        Assert.True(LegacyTextDecoder.Decode(null, true) == null && LegacyTextDecoder.Decode(new byte[0], false) == null, "빈 입력");

        byte[] damaged = System.Text.Encoding.UTF8.GetBytes("제목 : 하얀 그리움과 봄날의 노래");
        damaged[damaged.Length - 1] = 0x20;
        Assert.True(LegacyTextDecoder.Decode(damaged, false) == null, "끝이 깨진 UTF-8을 옛 인코딩으로 읽음");

        static void Check(int codePage, string text, bool preferJapanese)
        {
            string got = LegacyTextDecoder.Decode(System.Text.Encoding.GetEncoding(codePage).GetBytes(text), preferJapanese);
            Assert.True(got == text, $"{codePage} '{text}' → '{got}'");
        }
    }

    private static void SongFiles_AreReadWhileAnotherProgramKeepsThemOpen()
    {
        string path = Path.Combine(Path.GetTempPath(), "sxtg2-" + Guid.NewGuid().ToString("N") + ".bms");
        try
        {
            File.WriteAllText(path, "#BPM 120\n#00111:01\n");
            using var editor = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            Assert.True(SharedFile.ReadAllBytes(path).Length == new FileInfo(path).Length, "바이트 수가 다름");
            Assert.True(BmsParser.ParseBmsFileWithStatistics(path)?.Notes.Count == 1, "열려 있는 채보를 읽지 못함");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void TrackInfo_FromMacJoinsHangul()
    {
        string folder = Path.Combine(Path.GetTempPath(), "sxtg2-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "info.txt"), "\u110C\u1166\u1106\u1169\u11A8 : \u1107\u1161\u1105\u1161\u11B7\n");
            string title = TrackInfoParser.ParseTrackInfo(folder, null)?.Title;
            Assert.True(title == "바람", $"제목 '{title}'");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static void ListSongFiles_SkipsMacSidecarFiles()
    {
        string folder = Path.Combine(Path.GetTempPath(), "sxtg2-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllBytes(Path.Combine(folder, "._chart.bms"), new byte[4096]);
            File.WriteAllText(Path.Combine(folder, "chart.bms"), "#BPM 120\n");
            File.WriteAllText(Path.Combine(folder, "b.bms"), "#BPM 120\n");
            File.WriteAllBytes(Path.Combine(folder, "._info.txt"), new byte[4096]);
            File.WriteAllText(Path.Combine(folder, "readme2.txt"), "곡 제목 : 진짜\n");
            string[] names = Array.ConvertAll(SharedFile.ListSongFiles(folder, "*.bms"), Path.GetFileName);
            Assert.True(string.Join("|", names) == "b.bms|chart.bms", "골라진 파일: " + string.Join("|", names));
            Assert.True(TrackInfoParser.ParseTrackInfo(folder, null)?.Title == "진짜", "부속 파일을 곡 정보로 읽음");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static void TrackInfo_MatchesNfdAndNfcSearchKey()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"sxtg2_nfc_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            string nfcName = "바람";
            string nfdName = "\u1107\u1161\u1105\u1161\u11B7";
            File.WriteAllText(Path.Combine(dir, "info.txt"), "제목 : 일반\n");
            File.WriteAllText(Path.Combine(dir, nfcName + ".txt"), "제목 : 정답\n");

            var info = TrackInfoParser.ParseTrackInfo(dir, nfdName);
            Assert.True(info.Title == "정답", $"NFD 검색 키가 NFC 파일명과 매칭되지 않음: '{info.Title}'");
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void TrackInfo_DecodesUtf16BomAndCp949Fallback()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        const string content = "제목 : 별빛\n아티스트 : 화영왕\n난이도 : 4, 8\n";
        foreach (var encoding in new[]
        {
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            System.Text.Encoding.Unicode,
            System.Text.Encoding.BigEndianUnicode,
            System.Text.Encoding.GetEncoding(949)
        })
        {
            byte[] bytes = encoding.GetPreamble().Concat(encoding.GetBytes(content)).ToArray();
            var info = ReadInfo(bytes);
            Assert.True(info.Title == "별빛" && info.Artist == "화영왕" && string.Join(",", info.Difficulties) == "4,8",
                $"{encoding.WebName} 디코딩 실패: {info.Title}/{info.Artist}/{string.Join(",", info.Difficulties)}");
        }
    }

    private static void TrackInfo_PrioritizesExactMatchWithNfdAndSkipsInvalidOnlyDifficulty()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"sxtg2_ti_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            string nfdBase = "가을".Normalize(System.Text.NormalizationForm.FormD);
            string nfcBase = "가을".Normalize(System.Text.NormalizationForm.FormC);
            File.WriteAllText(Path.Combine(tempDir, "info.txt"), "Title: Fallback\nDifficulty: 1,2", System.Text.Encoding.UTF8);
            File.WriteAllText(Path.Combine(tempDir, nfdBase + ".txt"), "제목　：　봄\n아티스트 : 화영왕\n난이도 : comet, nova", System.Text.Encoding.UTF8);

            var info = TrackInfoParser.ParseTrackInfo(tempDir, nfcBase);
            Assert.True(info.Title == "봄" && info.Artist == "화영왕", $"NFD 일치 파일 우선 선택 실패: {info.Title}/{info.Artist}");
            Assert.True(info.Difficulties.Count == 0, $"이름만 있는 난이도 줄은 비워야 합니다: {info.Difficulties.Count}");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void TrackInfo_MatchesKeysCaseInsensitively()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "sxtg2-case-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(Path.Combine(tempDir, "info.txt"), "TITLE: UpperTitle\nSUBTITLE: IgnoreMe\nARTIST: UpperArtist\nDIFFICULTY: 5, 10\n", System.Text.Encoding.UTF8);
            var info = TrackInfoParser.ParseTrackInfo(tempDir, null);
            Assert.True(info.Title == "UpperTitle", $"TITLE 대소문자 무시 실패: {info.Title}");
            Assert.True(info.Artist == "UpperArtist", $"ARTIST 대소문자 무시 실패: {info.Artist}");
            Assert.True(info.Difficulties.Count == 2 && info.Difficulties[0] == 5 && info.Difficulties[1] == 10, "DIFFICULTY 파싱 실패");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void TrackInfo_PreservesColonsAndEqualsInValues()
    {
        var info = ReadInfo("제목 : Song: Part 2 = Remix", "아티스트 = A:B", "# 주석 : ignored", "// 주석 = ignored", "제목 : ");
        Assert.True(info.Title == "Song: Part 2 = Remix", $"제목 내 구분자 보존 실패: '{info.Title}'");
        Assert.True(info.Artist == "A:B", $"아티스트 내 구분자 보존 실패: '{info.Artist}'");
    }

    private static void TrackInfo_HandlesMissingFolderAndEmptyInfo()
    {
        var missing = TrackInfoParser.ParseTrackInfo(Path.Combine(Path.GetTempPath(), "sxtg2-missing-" + Guid.NewGuid().ToString("N")), "song");
        Assert.True(missing.Title == "" && missing.Artist == "" && missing.Difficulties.Count == 0, "없는 폴더는 빈 TrackInfo여야 합니다.");

        var empty = ReadInfo("", "   ", "# comment", "// comment");
        Assert.True(empty.Title == "" && empty.Artist == "" && empty.Difficulties.Count == 0, "주석/빈 파일은 빈 TrackInfo여야 합니다.");
    }

    private static void CustomTrackRules_BuildsStableIdsAndLevelsCrossPlatform()
    {
        string winId = CustomTrackRules.BuildStableCustomId(@"H:\hwa\AlbumA\song.bms");
        string unixId = CustomTrackRules.BuildStableCustomId("/mnt/hwa/albuma/SONG.BMS");
        Assert.True(winId == unixId && winId.StartsWith("CUSTOM_", StringComparison.Ordinal) && winId.Length == 23,
            $"OS/대소문자별 커스텀 ID 불일치: '{winId}' vs '{unixId}'");

        Assert.True(CustomTrackRules.BuildStableCustomId(null) == CustomTrackRules.BuildStableCustomId(string.Empty),
            "빈 경로 ID가 일치하지 않습니다.");

        Assert.True(CustomTrackRules.IsIgnoredAlbumDirectoryName("__MACOSX"), "__MACOSX는 무시해야 합니다.");
        Assert.True(CustomTrackRules.IsIgnoredAlbumDirectoryName("._Album"), "._ 접두 폴더는 무시해야 합니다.");
        Assert.True(CustomTrackRules.IsIgnoredAlbumDirectoryName(string.Empty), "빈 이름은 무시해야 합니다.");
        Assert.True(!CustomTrackRules.IsIgnoredAlbumDirectoryName("MyAlbum"), "일반 앨범 폴더는 허용해야 합니다.");

        string[] filled = CustomTrackRules.BuildLevelArray(new[] { 3, -1, 12 }, new[] { "01", "05", "09", "15" });
        Assert.True(string.Join(",", filled) == "03,05,12,12", $"난이도 배열 조합 오류: {string.Join(",", filled)}");

        string[] fallbackOnly = CustomTrackRules.BuildLevelArray(null, new[] { "02", null });
        Assert.True(string.Join(",", fallbackOnly) == "02,00,00,00", $"폴백 난이도 배열 오류: {string.Join(",", fallbackOnly)}");
    }
}
