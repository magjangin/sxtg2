using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static class Program
{
    private static int Main()
    {
        var tests = new (string Name, Action Run)[]
        {
            ("ParseBmsFromText_ParsesBasicNotesAndLengths", ParseBmsFromText_ParsesBasicNotesAndLengths),
            ("ParseBmsFromText_UsesThreeCharacterNoteValuesForExtendedWavKeys", ParseBmsFromText_UsesThreeCharacterNoteValuesForExtendedWavKeys),
            ("ParseBmsFromText_UsesBpmRegardlessOfHeaderOrder", ParseBmsFromText_UsesBpmRegardlessOfHeaderOrder),
            ("ParseBmsFromText_PairsOpenAndCloseNotes", ParseBmsFromText_PairsOpenAndCloseNotes),
            ("ParseBmsFromText_PairsBackToBackGatesInAnyLineOrder", ParseBmsFromText_PairsBackToBackGatesInAnyLineOrder),
            ("ParseBmsFileWithStatistics_DetectsMissingAndOrphanEnd", ParseBmsFileWithStatistics_DetectsMissingAndOrphanEnd),
            ("ParseBmsFileWithStatistics_UsesCacheForSamePath", ParseBmsFileWithStatistics_UsesCacheForSamePath),
            ("ParseBmsFromText_AppliesHexBpmChange", ParseBmsFromText_AppliesHexBpmChange),
            ("ParseBmsFromText_AppliesExtendedBpmChange", ParseBmsFromText_AppliesExtendedBpmChange),
            ("ParseBmsFromText_AppliesMeasureLength", ParseBmsFromText_AppliesMeasureLength),
            ("ParseBmsFromText_AppliesStopWithThreeCharacterKeyInEvenLengthData", ParseBmsFromText_AppliesStopWithThreeCharacterKeyInEvenLengthData),
            ("ParseBmsFromText_IgnoresHeaderLinesThatLookLikeData", ParseBmsFromText_IgnoresHeaderLinesThatLookLikeData),
            ("ParseBmsFromText_HoldLengthSpansBpmChange", ParseBmsFromText_HoldLengthSpansBpmChange),
            ("ParseFlexibleBool_SupportsComprehensiveTrueFalseKeywords", ParseFlexibleBool_SupportsComprehensiveTrueFalseKeywords),
            ("LaneCoverBand_OffByDefault", LaneCoverBand_OffByDefault),
            ("LaneCoverBand_SuddenHiddenAreHardEdges", LaneCoverBand_SuddenHiddenAreHardEdges),
            ("LaneCoverBand_FadeInAndOutAlone", LaneCoverBand_FadeInAndOutAlone),
            ("LaneCoverBand_StricterEdgeWinsOnSameSide", LaneCoverBand_StricterEdgeWinsOnSameSide),
            ("LaneCoverBand_FadeEndsAreClampedToLane", LaneCoverBand_FadeEndsAreClampedToLane),
            ("ParseBmsFromText_ResolvesExtendedBpmDefinedAfterChannel08", ParseBmsFromText_ResolvesExtendedBpmDefinedAfterChannel08),
            ("ParseBmsFromText_ClampsExtremeLowBpm", ParseBmsFromText_ClampsExtremeLowBpm),
            ("ParseBmsFromText_TrimsNoteDataWhitespaceAndBreaksSameBeatTiesStably", ParseBmsFromText_TrimsNoteDataWhitespaceAndBreaksSameBeatTiesStably),
            ("IsPlaySceneName_ExcludesPlayLoading", IsPlaySceneName_ExcludesPlayLoading),
            ("TryParseShapeSetting_ValidatesJudgmentBarShapeRange", TryParseShapeSetting_ValidatesJudgmentBarShapeRange),
            ("ParseBmsFileWithStatistics_InvalidatesCacheWhenContentLengthChanges", ParseBmsFileWithStatistics_InvalidatesCacheWhenContentLengthChanges),
            ("ParseBmsFileWithStatistics_ReturnsNullOnInvalidPath", ParseBmsFileWithStatistics_ReturnsNullOnInvalidPath),
            ("AtomicFile_WriteAllText_CreatesAndReplacesWithoutLeavingTempFile", AtomicFile_WriteAllText_CreatesAndReplacesWithoutLeavingTempFile),
            ("BgaSyncMath_NonLoopingVideoPastEndIsLeftAlone", BgaSyncMath_NonLoopingVideoPastEndIsLeftAlone),
            ("BgaSyncMath_LoopingVideoWrapsExpectedTimeAndDifference", BgaSyncMath_LoopingVideoWrapsExpectedTimeAndDifference),
            ("BgaSyncMath_UnknownLengthFallsBackToBgmTime", BgaSyncMath_UnknownLengthFallsBackToBgmTime),
            ("BgaSyncMath_HandlesNegativeBgmTimeAndInfiniteLength", BgaSyncMath_HandlesNegativeBgmTimeAndInfiniteLength),
            ("ParseBmsFromText_SkipsNotesWithOverflowedTime", ParseBmsFromText_SkipsNotesWithOverflowedTime),
            ("ParseBmsFromText_WavCommandsDoNotWidenNoteValues", ParseBmsFromText_WavCommandsDoNotWidenNoteValues),
            ("ParseBmsFromText_ReturnsNullForEmptyAndIgnoresUnknownChannels", ParseBmsFromText_ReturnsNullForEmptyAndIgnoresUnknownChannels),
            ("ConfigValueParser_ToFileUri_PreservesPercentSequences", ConfigValueParser_ToFileUri_PreservesPercentSequences),
            ("ParseBmsFromText_DetectsThreeCharWavKeyWithColonSeparator", ParseBmsFromText_DetectsThreeCharWavKeyWithColonSeparator),
            ("JudgmentLabel_ZeroIsNeitherFastNorSlow", JudgmentLabel_ZeroIsNeitherFastNorSlow),
            ("HudMotion_PopStartsFullAndEndsAtZero", HudMotion_PopStartsFullAndEndsAtZero),
            ("HudMotion_KeyPressIsInstantAndReleaseFades", HudMotion_KeyPressIsInstantAndReleaseFades),
            ("OffsetTrend_FollowsTheMeanThenFades", OffsetTrend_FollowsTheMeanThenFades),
            ("SteadyGlow_BrightensOnlyWhileExact", SteadyGlow_BrightensOnlyWhileExact),
            ("HudMotion_TapStepsAndKeyMixAccent", HudMotion_TapStepsAndKeyMixAccent),
            ("OffsetTrend_TightnessAndReset", OffsetTrend_TightnessAndReset),
            ("SteadyGlowAndKeyGlow_ResetClearsState", SteadyGlowAndKeyGlow_ResetClearsState),
            ("ParseBmsFromText_IgnoresMalformedBpmAndStopKeys", ParseBmsFromText_IgnoresMalformedBpmAndStopKeys),
            ("ParseBmsFromText_IgnoresNegativeAndNonFiniteTimingValues", ParseBmsFromText_IgnoresNegativeAndNonFiniteTimingValues),
            ("ConfigValueParser_ToFileUri_EncodesPlusAndUnicode", ConfigValueParser_ToFileUri_EncodesPlusAndUnicode),
            ("ParseBmsFromText_IgnoresMalformedWavKeyAndSpacedHexBpm", ParseBmsFromText_IgnoresMalformedWavKeyAndSpacedHexBpm),
            ("ConfigValueParser_ToFileUri_StripsExtendedPathPrefix", ConfigValueParser_ToFileUri_StripsExtendedPathPrefix),
            ("ConfigValueParser_ToFileUri_HandlesExtendedUncPrefix", ConfigValueParser_ToFileUri_HandlesExtendedUncPrefix),
            ("ParseBmsFromText_SupportsStandaloneCarriageReturn", ParseBmsFromText_SupportsStandaloneCarriageReturn),
            ("ParseBmsFromText_IgnoresZeroTokensWhenChoosingDefinitionTokenWidth", ParseBmsFromText_IgnoresZeroTokensWhenChoosingDefinitionTokenWidth),
            ("TrackInfo_OtherCreditsDoNotReplaceTitleAndArtist", TrackInfo_OtherCreditsDoNotReplaceTitleAndArtist),
            ("TrackInfo_DifficultySlotsKeepTheirPlace", TrackInfo_DifficultySlotsKeepTheirPlace),
            ("TrackInfo_ReadsFullWidthColonAndCjkKeys", TrackInfo_ReadsFullWidthColonAndCjkKeys),
            ("LegacyTextDecoder_ReadsKoreanAndJapaneseFiles", LegacyTextDecoder_ReadsKoreanAndJapaneseFiles),
            ("ConfigValueParser_TrySplitSetting_AcceptsColonAndTrailingComment", ConfigValueParser_TrySplitSetting_AcceptsColonAndTrailingComment),
            ("ConfigFileText_KeepsKoreanInAnsiFile", ConfigFileText_KeepsKoreanInAnsiFile),
            ("SongFiles_AreReadWhileAnotherProgramKeepsThemOpen", SongFiles_AreReadWhileAnotherProgramKeepsThemOpen),
            ("ListSongFiles_SkipsMacSidecarFiles", ListSongFiles_SkipsMacSidecarFiles),
            ("Config_ReadsFullWidthAndCommaDecimal", Config_ReadsFullWidthAndCommaDecimal),
            ("TrackInfo_FromMacJoinsHangul", TrackInfo_FromMacJoinsHangul),
            ("Bms_ReadsOnlyOneBranch", Bms_ReadsOnlyOneBranch),
            ("SharedFile_IsReservedDeviceName_DetectsWindowsReservedNames", SharedFile_IsReservedDeviceName_DetectsWindowsReservedNames),
            ("AtomicFile_WriteAllText_CreatesParentDirectoryAndLeavesNoTempFiles", AtomicFile_WriteAllText_CreatesParentDirectoryAndLeavesNoTempFiles),
            ("TrackInfo_MatchesNfdAndNfcSearchKey", TrackInfo_MatchesNfdAndNfcSearchKey),
            ("TrackInfo_DecodesUtf16BomAndCp949Fallback", TrackInfo_DecodesUtf16BomAndCp949Fallback),
            ("ParseBmsFromText_HandlesLineOrderShufflingAndLineEndings", ParseBmsFromText_HandlesLineOrderShufflingAndLineEndings),
            ("ParseBmsFromText_HandlesMixedWidthBpmDefinitions", ParseBmsFromText_HandlesMixedWidthBpmDefinitions),
            ("ParseBmsFromText_StopAppliesOnlyAfterNoteAtSameBeat", ParseBmsFromText_StopAppliesOnlyAfterNoteAtSameBeat),
            ("ConfigValueParser_ToHalfWidth_ConvertsFullWidthAsciiSpacesAndMinus", ConfigValueParser_ToHalfWidth_ConvertsFullWidthAsciiSpacesAndMinus),
            ("ConfigValueParser_ToFileUri_HandlesUnixPaths", ConfigValueParser_ToFileUri_HandlesUnixPaths),
            ("BgaSyncMath_HandlesZeroAndNegativeLengths", BgaSyncMath_HandlesZeroAndNegativeLengths),
            ("SharedFile_IsReservedDeviceName_HandlesSubdirectoryPaths", SharedFile_IsReservedDeviceName_HandlesSubdirectoryPaths),
            ("SharedFile_ReadAllBytes_HandlesEmptyFile", SharedFile_ReadAllBytes_HandlesEmptyFile),
            ("AtomicFile_WriteAllText_RejectsEmptyPathAndHandlesRelativeOverwrite", AtomicFile_WriteAllText_RejectsEmptyPathAndHandlesRelativeOverwrite),
            ("ConfigValueParser_TrySplitSetting_HandlesInlineCommentsWithoutAllocating", ConfigValueParser_TrySplitSetting_HandlesInlineCommentsWithoutAllocating),
            ("ConfigValueParser_TryParseNumber_HandlesFullWidthCommaAndRejectsInvalid", ConfigValueParser_TryParseNumber_HandlesFullWidthCommaAndRejectsInvalid),
            ("TrackInfo_PrioritizesExactMatchWithNfdAndSkipsInvalidOnlyDifficulty", TrackInfo_PrioritizesExactMatchWithNfdAndSkipsInvalidOnlyDifficulty),
            ("BmsParser_ParseBmsFromLines_HandlesNullAndCommentOnly", BmsParser_ParseBmsFromLines_HandlesNullAndCommentOnly),
            ("ConfigValueParser_ParseFlexibleBool_HandlesFullWidthMultilingual", ConfigValueParser_ParseFlexibleBool_HandlesFullWidthMultilingual),
            ("ConfigValueParser_ToFileUri_PreservesRoots", ConfigValueParser_ToFileUri_PreservesRoots),
            ("ConfigFileText_Decode_HandlesNullAndEmpty", ConfigFileText_Decode_HandlesNullAndEmpty),
            ("AtomicFile_WriteAllText_RejectsNullEncoding", AtomicFile_WriteAllText_RejectsNullEncoding),
            ("ConfigValueParser_IsPlaySceneName_CaseInsensitiveWithoutAlloc", ConfigValueParser_IsPlaySceneName_CaseInsensitiveWithoutAlloc),
            ("TrackInfo_MatchesKeysCaseInsensitively", TrackInfo_MatchesKeysCaseInsensitively),
            ("AtomicFile_WriteAllText_OverwritesMultipleTimesCleanly", AtomicFile_WriteAllText_OverwritesMultipleTimesCleanly),
        };

        var failed = new List<string>();

        foreach (var test in tests)
        {
            try
            {
                test.Run();
                Console.WriteLine($"[PASS] {test.Name}");
            }
            catch (Exception ex)
            {
                failed.Add($"{test.Name}: {ex.Message}");
                Console.WriteLine($"[FAIL] {test.Name}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"총 {tests.Length}개 테스트, 실패 {failed.Count}개");

        if (failed.Count > 0)
        {
            foreach (var f in failed)
            {
                Console.WriteLine($" - {f}");
            }
            return 1;
        }

        return 0;
    }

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

    /// <summary>자동 재생처럼 오차가 0인 판정은 예전에 "+0.0 ms (FAST)"로 보였다.</summary>
    private static void JudgmentLabel_ZeroIsNeitherFastNorSlow()
    {
        foreach (var (ms, expected) in new[]
        {
            (0f, "0.0 ms · BLUESTAR"), (-0f, "0.0 ms · BLUESTAR"), (0.04f, "0.0 ms · BLUESTAR"), (-0.04f, "0.0 ms · BLUESTAR"),
            (3.21f, "+3.2 ms · BLUESTAR (FAST)"), (-12.5f, "-12.5 ms · BLUESTAR (SLOW)"),
        })
        {
            string got = sxtg2.Features.JudgmentLabel.Format(ms, "BLUESTAR");
            Assert.True(got == expected, $"{ms} → '{got}' (기대 '{expected}')");
        }
        var before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            string got = sxtg2.Features.JudgmentLabel.Format(3.21f, "X");
            Assert.True(got == "+3.2 ms · X (FAST)", $"독일어 Windows에서 '{got}'");
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = before; }
    }

    private static void HudMotion_PopStartsFullAndEndsAtZero()
    {
        Assert.True(HudMotion.Pop(0f) == 1f, "판정 순간은 100%여야 합니다.");
        Assert.True(HudMotion.Pop(HudMotion.PopSeconds) == 0f && HudMotion.Pop(9f) == 0f, "강조가 끝나지 않습니다.");
        Assert.True(HudMotion.Pop(-1f) == 0f && HudMotion.Pop(float.NaN) == 0f, "이상한 시각에 강조가 켜집니다.");
        Assert.True(HudMotion.Whiten(0.3f, 0f) == 0.3f && HudMotion.Whiten(0.3f, 1f) < 1f, "등급 색이 사라집니다.");
    }

    private static void HudMotion_KeyPressIsInstantAndReleaseFades()
    {
        var glow = new KeyGlow();
        Assert.True(glow.Step(false, 1d) == 0, "누르지 않은 키가 켜져 있습니다.");
        Assert.True(glow.Step(true, 1.01d) == HudMotion.TapSteps, "누른 순간 TapSteps가 아닙니다.");
        Assert.True(glow.Step(true, 1.01d + HudMotion.TapSeconds) == HudMotion.KeySteps, "TapSeconds 뒤 KeySteps로 가라앉지 않습니다.");
        Assert.True(glow.Step(false, 2d) == HudMotion.ReleaseStep && HudMotion.ReleaseStep < HudMotion.KeySteps, "뗀 순간 바로 어두워지지 않습니다.");
        int middle = glow.Step(false, 2d + HudMotion.ReleaseSeconds / 2);
        Assert.True(middle > 0 && middle < HudMotion.ReleaseStep, $"빠지는 중간 단계 {middle}");
        Assert.True(glow.Step(true, 2.07d) == HudMotion.TapSteps, "다시 누른 순간 TapSteps가 아닙니다.");
        glow.Step(false, 3d);
        Assert.True(glow.Step(false, 3d + HudMotion.ReleaseSeconds) == 0, "빛이 다 빠지지 않습니다.");
    }

    private static void HudMotion_TapStepsAndKeyMixAccent()
    {
        Assert.True(HudMotion.StepWhileHeld(0d) == HudMotion.TapSteps, "0초에는 TapSteps여야 합니다.");
        Assert.True(HudMotion.StepWhileHeld(-0.01d) == HudMotion.KeySteps, "음수는 KeySteps여야 합니다.");
        Assert.True(HudMotion.StepWhileHeld(double.NaN) == HudMotion.KeySteps, "NaN은 KeySteps여야 합니다.");
        Assert.True(HudMotion.StepWhileHeld(HudMotion.TapSeconds) == HudMotion.KeySteps, "TapSeconds 이상은 KeySteps여야 합니다.");
        int mid = HudMotion.StepWhileHeld(HudMotion.TapSeconds * 0.5d);
        Assert.True(mid >= HudMotion.KeySteps && mid <= HudMotion.TapSteps, $"중간 단계 범위 오류 {mid}");

        float normal = 0.2f, pressed = 0.9f;
        Assert.True(HudMotion.KeyMix(normal, pressed, 0) == normal, "0단계는 평소 색이어야 합니다.");
        Assert.True(HudMotion.KeyMix(normal, pressed, HudMotion.KeySteps) == pressed, "KeySteps는 눌린 색이어야 합니다.");
        float expectedTap = pressed + (1f - pressed) * 0.35f;
        Assert.True(Math.Abs(HudMotion.KeyMix(normal, pressed, HudMotion.TapSteps) - expectedTap) < 0.0001f, "TapSteps 흰빛 강조 오류.");
        Assert.True(Math.Abs(HudMotion.KeyMix(normal, pressed, HudMotion.TapSteps + 5) - expectedTap) < 0.0001f, "TapSteps 상한 오류.");
    }

    private static void OffsetTrend_TightnessAndReset()
    {
        var trend = new OffsetTrend();
        Assert.True(trend.Tightness == 0f, "초기 Tightness는 0이어야 합니다.");
        for (int i = 0; i < OffsetTrend.MinHits; i++)
            trend.Add(5f, 1d);
        Assert.True(trend.Tightness >= 0.95f && trend.Tightness <= 1f, $"고른 판정 Tightness 오류 {trend.Tightness}");

        for (int i = 0; i < 40; i++)
            trend.Add(i % 2 == 0 ? 40f : -40f, 2d);
        Assert.True(trend.Tightness >= 0f && trend.Tightness <= 0.2f, $"흔들리는 판정 Tightness 오류 {trend.Tightness}");

        trend.Reset();
        Assert.True(trend.Tightness == 0f && trend.Step(2d, out _) == 0f && trend.Equals(default(OffsetTrend)), "Reset 후 상태가 남았습니다.");
    }

    private static void SteadyGlowAndKeyGlow_ResetClearsState()
    {
        var sGlow = new SteadyGlow();
        for (int i = 0; i < 30; i++) sGlow.Add(true, 1d);
        sGlow.Reset();
        Assert.True(sGlow.Equals(default(SteadyGlow)) && sGlow.Step(1d) == 0f, "SteadyGlow.Reset 실패.");

        var kGlow = new KeyGlow();
        Assert.True(kGlow.Step(true, 1d) == HudMotion.TapSteps, "누른 직후 TapSteps 실패.");
        kGlow.Reset();
        Assert.True(kGlow.Equals(default(KeyGlow)) && kGlow.Step(false, 1.01d) == 0, "KeyGlow.Reset 실패.");
    }

    private static void OffsetTrend_FollowsTheMeanThenFades()
    {
        var trend = new OffsetTrend();
        for (int i = 0; i < OffsetTrend.MinHits; i++)
        {
            Assert.True(trend.Step(10d, out _) == 0f, "판정이 모자란데 평균 표시가 보입니다.");
            trend.Add(20f, 10d);
        }
        Assert.True(trend.Step(10d, out float at) == 1f && Math.Abs(at - 20f) < 0.001f, $"처음 자리 {at}");
        trend.Add(float.NaN, 10d);
        for (int i = 0; i < 200; i++) trend.Add(-30f, 10d);
        float last = at;
        for (int i = 1; i <= 120; i++)
        {
            Assert.True(trend.Step(10d + i / 120d, out at) == 1f && at <= last && at >= -30.001f, $"지나치거나 되돌아감 {last} → {at}");
            last = at;
        }
        Assert.True(at < -29f, $"평균까지 가지 못함 {at}");
        Assert.True(trend.Step(10d + OffsetTrend.HoldSeconds + OffsetTrend.FadeSeconds, out _) == 0f, "판정이 끊겨도 사라지지 않습니다.");
    }

    private static void SteadyGlow_BrightensOnlyWhileExact()
    {
        var glow = new SteadyGlow();
        double now = 10d;
        float last = 0f;
        for (int i = 0; i < 40; i++)
        {
            now += 0.1d;
            glow.Add(true, now);
            float alpha = glow.Step(now);
            Assert.True(i >= 5 || alpha == 0f, "몇 개 맞은 것만으로 켜졌습니다.");
            Assert.True(alpha >= last && alpha - last < 0.05f && alpha <= SteadyGlow.MaxAlpha, $"번쩍이거나 되돌아감 {last} → {alpha}");
            last = alpha;
        }
        Assert.True(last > SteadyGlow.MaxAlpha * 0.95f, $"다 밝아지지 않음 {last}");
        glow.Add(false, now);
        Assert.True(glow.Step(now + 0.3d) < last * 0.4f, "빗나가도 줄지 않습니다.");
        Assert.True(glow.Step(now + OffsetTrend.HoldSeconds + OffsetTrend.FadeSeconds) == 0f, "판정이 끊겨도 사라지지 않습니다.");
        glow.Add(true, now + 60d);
        Assert.True(glow.Step(now + 60d) == 0f, "쉬었다 치자마자 갑자기 켜졌습니다.");
    }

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

    private static void ConfigValueParser_TrySplitSetting_AcceptsColonAndTrailingComment()
    {
        foreach (string line in new[] { "AutoPlay=1", " AutoPlay = 1 # 켜기", "AutoPlay: 1 // 메모", "AutoPlay＝1", "AutoPlay：1" })
        {
            Assert.True(ConfigValueParser.TrySplitSetting(line, out string key, out string value), line);
            Assert.True(key == "AutoPlay" && value == "1", $"'{line}' → '{key}'='{value}'");
        }
        Assert.True(ConfigValueParser.TrySplitSetting("Color=#26BFD9D9", out _, out string color) && color == "#26BFD9D9", "색 값이 주석으로 잘림");
        Assert.True(ConfigValueParser.TrySplitSetting("Name =", out _, out string empty) && empty == "", "빈 값");
        foreach (string line in new[] { null, "", "  ", "# AutoPlay=1", "// AutoPlay=1", "AutoPlay", "=1" })
            Assert.True(!ConfigValueParser.TrySplitSetting(line, out _, out _), $"'{line}'을 설정으로 봄");
    }

    private static void ConfigFileText_KeepsKoreanInAnsiFile()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        const string text = "# 오토 플레이 (1 = 켜짐, 0 = 꺼짐)\r\nAutoPlay=켜짐\r\nCustomNotes=0\r\n";
        foreach (var encoding in new[] { System.Text.Encoding.GetEncoding(949), new System.Text.UTF8Encoding(false), new System.Text.UTF8Encoding(true), System.Text.Encoding.Unicode, System.Text.Encoding.BigEndianUnicode, System.Text.Encoding.UTF32 })
        {
            byte[] raw = encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
            string got = ConfigFileText.Decode(raw, out var writeAs);
            Assert.True(got == text, $"{encoding.WebName}: '{got}'");
            string again = ConfigFileText.Decode(writeAs.GetPreamble().Concat(writeAs.GetBytes(got)).ToArray(), out _);
            Assert.True(again == text, $"{encoding.WebName}로 읽어 고쳐 쓴 파일이 깨짐: '{again}'");
        }
        Assert.True(ConfigFileText.Decode(new byte[0], out _) == "", "빈 파일");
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

    private static void Config_ReadsFullWidthAndCommaDecimal()
    {
        foreach (var (text, expected) in new[] { ("1.5", 1.5f), ("１．５", 1.5f), ("1,5", 1.5f), ("－３", -3f), ("\u22123", -3f), ("　30　", 30f) })
            Assert.True(ConfigValueParser.TryParseNumber(text, out float value) && value == expected, $"'{text}' → {value}");
        foreach (string text in new[] { "1,000.5", "1,2,3", "abc", "NaN", "", null })
            Assert.True(!ConfigValueParser.TryParseNumber(text, out _), $"'{text}'을(를) 숫자로 읽음");
        Assert.True(ConfigValueParser.ParseFlexibleBool("１", false) && !ConfigValueParser.ParseFlexibleBool("ＯＦＦ", true), "전각 켜기/끄기");
        Assert.True(ConfigValueParser.TryParseShapeSetting("２", true, out int shape) && shape == 2, "전각 모양 번호");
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

    private static void ParseFlexibleBool_SupportsComprehensiveTrueFalseKeywords()
    {
        var trueCases = new[]
        {
            "true", "TRUE", "True", "트루", "참", "켜기", "켜짐", "활성화", "사용",
            "on", "ON", "1", "enable", "enabled", "y", "yes", "켬", "사용", "활성", "예", "开", "启用", "有効", "t"
        };

        var falseCases = new[]
        {
            "false", "FALSE", "False", "폴스", "거짓", "비활성화", "끄기", "꺼짐", "미사용",
            "off", "OFF", "0", "disable", "disabled", "n", "no", "끔", "사용안함", "사용 안 함", "미사용", "아니오", "关", "禁用", "無効", "f"
        };

        foreach (var tc in trueCases)
        {
            Assert.True(ConfigValueParser.ParseFlexibleBool(tc, false), $"'{tc}'가 true로 해석되지 않았습니다.");
        }

        foreach (var fc in falseCases)
        {
            Assert.True(!ConfigValueParser.ParseFlexibleBool(fc, true), $"'{fc}'가 false로 해석되지 않았습니다.");
        }

        Assert.True(ConfigValueParser.ParseFlexibleBool(null, true), "null 입력 시 defaultValue(true)가 반환되어야 합니다.");
        Assert.True(!ConfigValueParser.ParseFlexibleBool("", false), "빈 입력 시 defaultValue(false)가 반환되어야 합니다.");
        Assert.True(ConfigValueParser.ParseFlexibleBool("unknown_value", true), "알 수 없는 입력 시 defaultValue(true)가 반환되어야 합니다.");
    }

    private static void LaneCoverBand_OffByDefault()
    {
        // 기본값: 서든/히든 0, 페이드 꺼짐(위치·길이는 기본값이 들어 있어도 꺼져 있으면 영향 없음)
        var band = LaneCoverBand.From(0f, 0f, false, 100f, 20f, false, 20f, 20f);
        Assert.True(!band.Enabled, $"아무것도 안 켰는데 가림이 켜졌습니다: {band}");

        // 켜도 길이 0 + 화면 끝/판정선에서 시작하면 효과가 없다.
        band = LaneCoverBand.From(0f, 0f, true, 100f, 0f, true, 0f, 0f);
        Assert.True(!band.Enabled, $"효과 없는 페이드인데 가림이 켜졌습니다: {band}");
    }

    private static void LaneCoverBand_SuddenHiddenAreHardEdges()
    {
        var band = LaneCoverBand.From(30f, 20f, false, 100f, 20f, false, 20f, 20f);
        AssertBand(band, nearEdge: 20f, nearOpaque: 20f, farOpaque: 70f, farEdge: 70f);
        Assert.True(band.HasNear && band.HasFar, "서든/히든 경계가 둘 다 있어야 합니다.");
        Assert.True(!band.NearFades && !band.FarFades, "서든/히든만 켜면 페이드 구간이 없어야 합니다.");
    }

    private static void LaneCoverBand_FadeInAndOutAlone()
    {
        // 페이드 인: 화면 끝(100)에서 나타나기 시작해 20% 내려오면 완전히 보임
        var fadeIn = LaneCoverBand.From(0f, 0f, true, 100f, 20f, false, 20f, 20f);
        AssertBand(fadeIn, nearEdge: 0f, nearOpaque: 0f, farOpaque: 80f, farEdge: 100f);
        Assert.True(fadeIn.HasFar && fadeIn.FarFades && !fadeIn.HasNear, $"페이드 인만 켰을 때 결과가 다릅니다: {fadeIn}");

        // 페이드 아웃: 40%에서 흐려지기 시작해 10%에서 완전히 사라짐
        var fadeOut = LaneCoverBand.From(0f, 0f, false, 100f, 20f, true, 40f, 30f);
        AssertBand(fadeOut, nearEdge: 10f, nearOpaque: 40f, farOpaque: 100f, farEdge: 100f);
        Assert.True(fadeOut.HasNear && fadeOut.NearFades && !fadeOut.HasFar, $"페이드 아웃만 켰을 때 결과가 다릅니다: {fadeOut}");
    }

    private static void LaneCoverBand_StricterEdgeWinsOnSameSide()
    {
        // 페이드 인(50에서 시작)이 서든 경계(70)보다 많이 가린다 → 경계 50, 30부터 완전히 보임
        var band = LaneCoverBand.From(30f, 0f, true, 50f, 20f, false, 20f, 20f);
        AssertBand(band, nearEdge: 0f, nearOpaque: 0f, farOpaque: 30f, farEdge: 50f);

        // 페이드 인이 서든에 가려진 곳(90)에서 시작 → 서든 경계 70에서 투명하게 나와, 페이드 설정대로 60부터 완전히 보임
        band = LaneCoverBand.From(30f, 0f, true, 90f, 30f, false, 20f, 20f);
        AssertBand(band, nearEdge: 0f, nearOpaque: 0f, farOpaque: 60f, farEdge: 70f);

        // 페이드가 통째로 서든에 가려지면 칼같은 서든 경계만 남는다
        band = LaneCoverBand.From(30f, 0f, true, 100f, 20f, false, 20f, 20f);
        AssertBand(band, nearEdge: 0f, nearOpaque: 0f, farOpaque: 70f, farEdge: 70f);
        Assert.True(!band.FarFades, "서든에 가려진 페이드 인은 페이드 구간이 없어야 합니다.");

        // 히든(30)이 페이드 아웃 끝(0)보다 많이 가린다 → 경계 30, 페이드 아웃 시작 40까지 서서히
        band = LaneCoverBand.From(0f, 30f, false, 100f, 20f, true, 40f, 40f);
        AssertBand(band, nearEdge: 30f, nearOpaque: 40f, farOpaque: 100f, farEdge: 100f);
    }

    private static void LaneCoverBand_FadeEndsAreClampedToLane()
    {
        // 길이가 시작 위치보다 길면 판정선(0)에서 끝난다
        var band = LaneCoverBand.From(0f, 0f, true, 30f, 80f, true, 10f, 50f);
        AssertBand(band, nearEdge: 0f, nearOpaque: 10f, farOpaque: 0f, farEdge: 30f);
        Assert.True(Math.Abs(band.VisibleSpan - 30f) < 0.001f, $"보이는 구간 길이가 30이어야 합니다: {band}");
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

    private static void IsPlaySceneName_ExcludesPlayLoading()
    {
        Assert.True(!ConfigValueParser.IsPlaySceneName("PlayLoading"), "PlayLoading은 플레이 씬에서 제외되어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName("playloading"), "playloading(소문자)도 제외되어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName("MusicSelect"), "MusicSelect는 플레이 씬이 아닙니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName(null), "null은 플레이 씬이 아닙니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("Play"), "Play는 플레이 씬이어야 합니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("RhythmGame"), "RhythmGame은 플레이 씬이어야 합니다.");
    }

    private static void TryParseShapeSetting_ValidatesJudgmentBarShapeRange()
    {
        // JudgmentBarShape(allowFollow: false): 0..2만 허용, -1/추종은 거부
        Assert.True(ConfigValueParser.TryParseShapeSetting("0", allowFollow: false, out int s0) && s0 == 0, "0은 허용되어야 합니다.");
        Assert.True(ConfigValueParser.TryParseShapeSetting("1", allowFollow: false, out int s1) && s1 == 1, "1은 허용되어야 합니다.");
        Assert.True(ConfigValueParser.TryParseShapeSetting("2", allowFollow: false, out int s2) && s2 == 2, "2는 허용되어야 합니다.");
        Assert.True(!ConfigValueParser.TryParseShapeSetting("-1", allowFollow: false, out _), "JudgmentBarShape에서 -1은 거부되어야 합니다.");
        Assert.True(!ConfigValueParser.TryParseShapeSetting("추종", allowFollow: false, out _), "JudgmentBarShape에서 추종은 거부되어야 합니다.");
        Assert.True(!ConfigValueParser.TryParseShapeSetting("3", allowFollow: false, out _), "3은 거부되어야 합니다.");

        // JudgmentBarRangeShape(allowFollow: true): -1..2 허용
        Assert.True(ConfigValueParser.TryParseShapeSetting("-1", allowFollow: true, out int rf) && rf == -1, "RangeShape에서 -1은 허용되어야 합니다.");
        Assert.True(ConfigValueParser.TryParseShapeSetting("추종", allowFollow: true, out int rk) && rk == -1, "RangeShape에서 추종은 허용되어야 합니다.");
        Assert.True(!ConfigValueParser.TryParseShapeSetting("-2", allowFollow: true, out _), "RangeShape에서 -2는 거부되어야 합니다.");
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

    private static void AtomicFile_WriteAllText_CreatesAndReplacesWithoutLeavingTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_{Guid.NewGuid():N}.txt");
        try
        {
            AtomicFile.WriteAllText(path, "first", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "first", "최초 원자적 저장 내용이 다릅니다.");
            Assert.True(!File.Exists(path + ".tmp"), "최초 저장 후 .tmp 파일이 남아 있습니다.");

            AtomicFile.WriteAllText(path, "second", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "second", "덮어쓰기 원자적 저장 내용이 다릅니다.");
            Assert.True(!File.Exists(path + ".tmp"), "덮어쓰기 후 .tmp 파일이 남아 있습니다.");
        }
        finally
        {
            TryDelete(path);
            TryDelete(path + ".tmp");
        }
    }

    // 영상(60초)이 BGM보다 짧고 루프가 아니면 끝난 뒤 되감지 않는다(예전: 매 프레임 time=BGM, Play()).
    private static void BgaSyncMath_NonLoopingVideoPastEndIsLeftAlone()
    {
        Assert.True(!BgaSyncMath.IsPastEnd(30.0, 60.0, false), "영상 중간은 끝이 아닙니다.");
        Assert.True(BgaSyncMath.IsPastEnd(59.96, 60.0, false), "끝 여유(0.05초) 안은 끝으로 봐야 합니다.");
        Assert.True(BgaSyncMath.IsPastEnd(95.0, 60.0, false), "BGM이 영상보다 길면 끝으로 봐야 합니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(95.0, 60.0, true), "루프 영상은 끝이 없습니다.");
        Assert.True(Math.Abs(BgaSyncMath.ExpectedVideoTime(30.0, 60.0, false) - 30.0) < 1e-9, "루프가 아니면 BGM 시간 그대로입니다.");
    }

    // 루프 영상은 BGM 시간을 길이로 나눈 나머지를 목표로 하고, 이음매를 넘는 차이는 반 바퀴 안으로 접는다.
    private static void BgaSyncMath_LoopingVideoWrapsExpectedTimeAndDifference()
    {
        Assert.True(Math.Abs(BgaSyncMath.ExpectedVideoTime(130.0, 60.0, true) - 10.0) < 1e-9, "130초 BGM은 60초 루프 영상의 10초여야 합니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(59.9, 0.1, 60.0, true) - (-0.2)) < 1e-9, "이음매 직전 영상(59.9)과 목표(0.1)는 0.2초 늦은 것입니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(0.1, 59.9, 60.0, true) - 0.2) < 1e-9, "이음매 직후 영상(0.1)과 목표(59.9)는 0.2초 빠른 것입니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(10.3, 10.0, 60.0, true) - 0.3) < 1e-9, "같은 바퀴 안의 차이는 그대로입니다.");
    }

    // 길이를 아직 모르면(0, NaN) 끝 판정·나머지 계산을 하지 않고 예전처럼 BGM 시간을 쓴다.
    private static void BgaSyncMath_UnknownLengthFallsBackToBgmTime()
    {
        Assert.True(!BgaSyncMath.IsPastEnd(95.0, 0.0, false), "길이 0은 모르는 값입니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(95.0, double.NaN, false), "길이 NaN은 모르는 값입니다.");
        Assert.True(Math.Abs(BgaSyncMath.ExpectedVideoTime(95.0, 0.0, true) - 95.0) < 1e-9, "길이를 모르면 루프여도 BGM 시간 그대로입니다.");
        Assert.True(BgaSyncMath.ExpectedVideoTime(double.NaN, 60.0, false) == 0.0, "BGM 시간이 NaN이면 0입니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(70.0, 10.0, 0.0, true) - 60.0) < 1e-9, "길이를 모르면 차이를 접지 않습니다.");
    }

    private static void BgaSyncMath_HandlesNegativeBgmTimeAndInfiniteLength()
    {
        Assert.True(BgaSyncMath.ExpectedVideoTime(-5.0, 60.0, false) == 0.0, "음수 BGM 시간은 0으로 고정되어야 합니다.");
        Assert.True(BgaSyncMath.ExpectedVideoTime(double.PositiveInfinity, 60.0, true) == 0.0, "무한대 BGM 시간은 0으로 고정되어야 합니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(100.0, double.PositiveInfinity, false), "무한대 영상 길이는 모르는 값으로 취급해야 합니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(double.PositiveInfinity, 60.0, false), "무한대 BGM 시간은 끝으로 판정하지 않아야 합니다.");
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

    private static void AssertBand(LaneCoverBand band, float nearEdge, float nearOpaque, float farOpaque, float farEdge)
    {
        bool Same(float a, float b) => Math.Abs(a - b) < 0.001f;
        Assert.True(Same(band.NearEdge, nearEdge) && Same(band.NearOpaque, nearOpaque) && Same(band.FarOpaque, farOpaque) && Same(band.FarEdge, farEdge),
            $"기대 {nearEdge}/{nearOpaque}/{farOpaque}/{farEdge}, 실제 {band.NearEdge}/{band.NearOpaque}/{band.FarOpaque}/{band.FarEdge}");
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

    private static void ConfigValueParser_ToFileUri_PreservesPercentSequences()
    {
        Assert.True(ConfigValueParser.ToFileUri("") == "", "빈 경로");
        Assert.True(
            ConfigValueParser.ToFileUri(@"H:\hwa\a%41b\music.ogg") == "file:///H:/hwa/a%2541b/music.ogg",
            "%41이 A로 풀리지 않고 %2541로 유지되어야 한다");
        Assert.True(
            ConfigValueParser.ToFileUri(@"H:\hwa\test #1\song?a=1.wav") == "file:///H:/hwa/test%20%231/song%3Fa%3D1.wav",
            "공백·#·?가 인코딩되어야 한다");
        Assert.True(
            ConfigValueParser.ToFileUri(@"\\server\share\a%41b\demo.mp3") == "file://server/share/a%2541b/demo.mp3",
            "UNC 경로 호스트는 보존하고 세그먼트만 인코딩되어야 한다");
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

    private static void ConfigValueParser_ToFileUri_EncodesPlusAndUnicode()
    {
        string uri = ConfigValueParser.ToFileUri(@"H:\hwa\a+b\곡명.ogg");
        Assert.True(uri.StartsWith("file:///H:/hwa/a%2Bb/", StringComparison.Ordinal), $"+ 기호 인코딩 실패: {uri}");
        Assert.True(uri.EndsWith("%EA%B3%A1%EB%AA%85.ogg", StringComparison.Ordinal), $"유니코드 UTF-8 인코딩 실패: {uri}");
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

    private static void ConfigValueParser_ToFileUri_StripsExtendedPathPrefix()
    {
        string uri = ConfigValueParser.ToFileUri(@"\\?\H:\hwa\song #1\music.ogg");
        Assert.True(uri == "file:///H:/hwa/song%20%231/music.ogg", $"확장 길이 경로 URI 변환 실패: {uri}");
    }

    private static void ConfigValueParser_ToFileUri_HandlesExtendedUncPrefix()
    {
        string uri = ConfigValueParser.ToFileUri(@"\\?\UNC\server\share\song #1\music.ogg");
        Assert.True(uri == "file://server/share/song%20%231/music.ogg", $"확장 UNC 경로 URI 변환 실패: {uri}");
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

    private static void SharedFile_IsReservedDeviceName_DetectsWindowsReservedNames()
    {
        foreach (string reserved in new[] { "CON", "con.bms", "PRN.txt", "AUX", "NUL.png", "COM1.ogg", "com9", "LPT1.wav", "lpt9.mp4", "aux .txt", "con..bms" })
            Assert.True(SharedFile.IsReservedDeviceName(reserved), $"예약 장치 이름을 놓침: '{reserved}'");

        foreach (string normal in new[] { "", null, "CONCEPT.bms", "null.txt", "com10.txt", "lpt0.bms", "trackinfo.txt", "._chart.bms" })
            Assert.True(!SharedFile.IsReservedDeviceName(normal), $"정상 파일 이름을 예약 이름으로 오인: '{normal}'");
    }

    private static void AtomicFile_WriteAllText_CreatesParentDirectoryAndLeavesNoTempFiles()
    {
        string root = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_dir_{Guid.NewGuid():N}");
        string target = Path.Combine(root, "nested", "config.txt");
        try
        {
            AtomicFile.WriteAllText(target, "one", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(target, "two", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(target) == "two", "원자적 덮어쓰기 결과가 다릅니다.");
            string[] leftovers = Directory.GetFiles(Path.GetDirectoryName(target)!, "*.tmp");
            Assert.True(leftovers.Length == 0, $"임시 파일이 남았습니다: {string.Join(", ", leftovers)}");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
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

    private static void ConfigValueParser_ToHalfWidth_ConvertsFullWidthAsciiSpacesAndMinus()
    {
        Assert.True(ConfigValueParser.ToHalfWidth(null) == string.Empty, "null 변환 실패");
        Assert.True(ConfigValueParser.ToHalfWidth("　ＡＢＣ　１２３　") == "ABC 123", "전각 영숫자·공백 변환 실패");
        Assert.True(ConfigValueParser.ToHalfWidth("－５．５") == "-5.5", "전각 마이너스·소수점 변환 실패");
        Assert.True(ConfigValueParser.ToHalfWidth("\u221210") == "-10", "유니코드 마이너스 변환 실패");
    }

    private static void ConfigValueParser_ToFileUri_HandlesUnixPaths()
    {
        string uri = ConfigValueParser.ToFileUri("/tmp/song #1/a+b%20c.ogg");
        Assert.True(uri == "file:///tmp/song%20%231/a%2Bb%2520c.ogg", $"Unix 경로 URI 변환 실패: {uri}");
    }

    private static void BgaSyncMath_HandlesZeroAndNegativeLengths()
    {
        Assert.True(!BgaSyncMath.IsPastEnd(10.0, -5.0, false), "음수 영상 길이는 끝으로 판정하지 않아야 합니다.");
        Assert.True(Math.Abs(BgaSyncMath.ExpectedVideoTime(10.0, -5.0, true) - 10.0) < 1e-9, "음수 영상 길이는 BGM 시간 그대로여야 합니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(12.0, 10.0, -5.0, true) - 2.0) < 1e-9, "음수 영상 길이는 차이를 접지 않아야 합니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(0.0, BgaSyncMath.MinKnownLength, false), "MinKnownLength 이하 길이는 모르는 값으로 봐야 합니다.");
        Assert.True(BgaSyncMath.IsPastEnd(1.0 - BgaSyncMath.EndMargin, 1.0, false), "끝 여유 경계는 끝으로 판정해야 합니다.");
    }

    private static void SharedFile_IsReservedDeviceName_HandlesSubdirectoryPaths()
    {
        Assert.True(SharedFile.IsReservedDeviceName(@"sub\CON.txt"), @"sub\CON.txt 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName("sub/NUL.bms"), "sub/NUL.bms 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName(@"dir\aux.tar.gz"), "다중 확장자 aux 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName("COM9 .bms"), "끝 공백 COM9 예약명 감지 실패");
        Assert.True(!SharedFile.IsReservedDeviceName(@"sub\con_song.bms"), "일반 파일명 con_song 오탐");
        Assert.True(!SharedFile.IsReservedDeviceName("sub/"), "빈 파일명 오탐");
    }

    private static void SharedFile_ReadAllBytes_HandlesEmptyFile()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"sxtg2_empty_{Guid.NewGuid():N}.bin");
        try
        {
            File.WriteAllBytes(tempPath, Array.Empty<byte>());
            byte[] read = SharedFile.ReadAllBytes(tempPath);
            Assert.True(read.Length == 0, $"빈 파일 길이 0 기대, 실제 {read.Length}");
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private static void AtomicFile_WriteAllText_RejectsEmptyPathAndHandlesRelativeOverwrite()
    {
        bool threw = false;
        try
        {
            AtomicFile.WriteAllText("", "x", System.Text.Encoding.UTF8);
        }
        catch (ArgumentException)
        {
            threw = true;
        }
        Assert.True(threw, "빈 경로에 ArgumentException이 발생해야 합니다.");

        string oldCwd = Environment.CurrentDirectory;
        string tempDir = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_rel_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            Environment.CurrentDirectory = tempDir;
            AtomicFile.WriteAllText("config.txt", "first=1", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText("config.txt", "second=한글", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText("config.txt", System.Text.Encoding.UTF8) == "second=한글", "상대 경로 덮어쓰기 실패");
            Assert.True(Directory.GetFiles(tempDir, "*.tmp").Length == 0, "임시 파일이 남았습니다.");
        }
        finally
        {
            Environment.CurrentDirectory = oldCwd;
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void ConfigValueParser_TrySplitSetting_HandlesInlineCommentsWithoutAllocating()
    {
        Assert.True(ConfigValueParser.TrySplitSetting("Speed = 1.5 # 속도", out var k1, out var v1), "인라인 # 주석 분리 실패");
        Assert.True(k1 == "Speed" && v1 == "1.5", $"기대 Speed/1.5, 실제 {k1}/{v1}");

        Assert.True(ConfigValueParser.TrySplitSetting("Color：#FF00AA // 핑크", out var k2, out var v2), "전각 콜론+// 주석 분리 실패");
        Assert.True(k2 == "Color" && v2 == "#FF00AA", $"기대 Color/#FF00AA, 실제 {k2}/{v2}");

        Assert.True(ConfigValueParser.TrySplitSetting("Empty =   # 메모", out var k3, out var v3), "공백+주석 값 파싱 실패");
        Assert.True(k3 == "Empty" && v3 == "# 메모", $"기대 Empty/'# 메모', 실제 {k3}/'{v3}'");

        Assert.True(!ConfigValueParser.TrySplitSetting("   // 주석", out _, out _), "// 주석 줄은 무시해야 합니다.");
        Assert.True(!ConfigValueParser.TrySplitSetting("NoSeparator", out _, out _), "구분자 없는 줄은 무시해야 합니다.");
    }

    private static void ConfigValueParser_TryParseNumber_HandlesFullWidthCommaAndRejectsInvalid()
    {
        Assert.True(ConfigValueParser.TryParseNumber("１２．５", out float n1) && Math.Abs(n1 - 12.5f) < 1e-4f, "전각 소수 파싱 실패");
        Assert.True(ConfigValueParser.TryParseNumber("\u22120,75", out float n2) && Math.Abs(n2 - (-0.75f)) < 1e-4f, "유니코드 마이너스+쉼표 소수 파싱 실패");
        Assert.True(!ConfigValueParser.TryParseNumber("1,2,3", out _), "쉼표 여러 개 숫자는 거부해야 합니다.");
        Assert.True(!ConfigValueParser.TryParseNumber("NaN", out _), "NaN은 거부해야 합니다.");
        Assert.True(!ConfigValueParser.TryParseNumber("Infinity", out _), "Infinity는 거부해야 합니다.");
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

    private static void BmsParser_ParseBmsFromLines_HandlesNullAndCommentOnly()
    {
        Assert.True(BmsParser.ParseBmsFromLines(null) is null, "null 줄 배열은 null을 반환해야 합니다.");
        var empty = BmsParser.ParseBmsFromLines(new[] { "", "   ", "; comment" });
        Assert.NotNull(empty, "빈/주석 차트도 기본 결과를 반환해야 합니다.");
        Assert.True(empty!.Notes.Count == 0, "주석만 있는 차트는 노트가 0개여야 합니다.");
    }

    private static void ConfigValueParser_ParseFlexibleBool_HandlesFullWidthMultilingual()
    {
        Assert.True(ConfigValueParser.ParseFlexibleBool("　１　", false), "전각 1은 true여야 합니다.");
        Assert.True(!ConfigValueParser.ParseFlexibleBool("０", true), "전각 0은 false여야 합니다.");
        Assert.True(ConfigValueParser.ParseFlexibleBool("ＴＲＵＥ", false), "전각 TRUE는 true여야 합니다.");
        Assert.True(!ConfigValueParser.ParseFlexibleBool("ＯＦＦ", true), "전각 OFF는 false여야 합니다.");
        Assert.True(ConfigValueParser.ParseFlexibleBool("켜짐", false), "한글 켜짐은 true여야 합니다.");
        Assert.True(!ConfigValueParser.ParseFlexibleBool("無効", true), "일본어 無効는 false여야 합니다.");
        Assert.True(ConfigValueParser.ParseFlexibleBool("启用", false), "중국어 启用은 true여야 합니다.");
        Assert.True(ConfigValueParser.ParseFlexibleBool("unknown", true), "알 수 없는 값은 기본값 유지");
    }

    private static void ConfigValueParser_ToFileUri_PreservesRoots()
    {
        Assert.True(ConfigValueParser.ToFileUri("/") == "file:///", "루트 / 슬래시 보존 실패");
        Assert.True(ConfigValueParser.ToFileUri("C:/") == "file:///C:/", "드라이브 루트 C:/ 슬래시 보존 실패");
        Assert.True(ConfigValueParser.ToFileUri(@"C:\") == "file:///C:/", "드라이브 루트 C:\\ 슬래시 보존 실패");
    }

    private static void ConfigFileText_Decode_HandlesNullAndEmpty()
    {
        Assert.True(ConfigFileText.Decode(null!, out var nullEnc) == string.Empty && nullEnc != null, "null 입력은 빈 문자열과 UTF-8 인코딩을 반환해야 합니다.");
        Assert.True(ConfigFileText.Decode(Array.Empty<byte>(), out var emptyEnc) == string.Empty && emptyEnc != null, "빈 바이트는 빈 문자열과 UTF-8 인코딩을 반환해야 합니다.");
    }

    private static void AtomicFile_WriteAllText_RejectsNullEncoding()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_nullenc_{Guid.NewGuid():N}.txt");
        bool threw = false;
        try
        {
            AtomicFile.WriteAllText(path, "data", null!);
        }
        catch (ArgumentNullException)
        {
            threw = true;
        }
        Assert.True(threw, "null 인코딩은 ArgumentNullException을 던져야 합니다.");
        Assert.True(!File.Exists(path), "예외 시 대상 파일이 생성되면 안 됩니다.");
    }

    private static void ConfigValueParser_IsPlaySceneName_CaseInsensitiveWithoutAlloc()
    {
        Assert.True(ConfigValueParser.IsPlaySceneName("PLAY"), "PLAY는 플레이 씬이어야 합니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("rHyThMgAmE"), "대소문자 혼합 RhythmGame은 플레이 씬이어야 합니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("MiniGame"), "MiniGame은 플레이 씬이어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName("LOADING_PLAY"), "LOADING 포함 씬은 제외되어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName(""), "빈 이름은 제외되어야 합니다.");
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

    private static void AtomicFile_WriteAllText_OverwritesMultipleTimesCleanly()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_multi_{Guid.NewGuid():N}.txt");
        try
        {
            AtomicFile.WriteAllText(path, "v1", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(path, "v2-longer", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(path, "v3", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "v3", "연속 덮어쓰기 결과가 일치해야 합니다.");
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LogicTests] 임시 BMS 삭제 건너뜀: {ex.Message}");
        }
    }
}

internal static class Assert
{
    public static void True(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void NotNull(object value, string message)
    {
        if (value is null)
        {
            throw new InvalidOperationException(message);
        }
    }
}
