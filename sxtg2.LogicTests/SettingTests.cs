using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static partial class Program
{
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

    private static void Config_ReadsFullWidthAndCommaDecimal()
    {
        foreach (var (text, expected) in new[] { ("1.5", 1.5f), ("１．５", 1.5f), ("1,5", 1.5f), ("－３", -3f), ("\u22123", -3f), ("　30　", 30f) })
            Assert.True(ConfigValueParser.TryParseNumber(text, out float value) && value == expected, $"'{text}' → {value}");
        foreach (string text in new[] { "1,000.5", "1,2,3", "abc", "NaN", "", null })
            Assert.True(!ConfigValueParser.TryParseNumber(text, out _), $"'{text}'을(를) 숫자로 읽음");
        Assert.True(ConfigValueParser.ParseFlexibleBool("１", false) && !ConfigValueParser.ParseFlexibleBool("ＯＦＦ", true), "전각 켜기/끄기");
        Assert.True(ConfigValueParser.TryParseShapeSetting("２", true, out int shape) && shape == 2, "전각 모양 번호");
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

    private static void ConfigValueParser_TryParseSideSetting_HandlesAliasesAndFullWidth()
    {
        foreach (string v in new[] { "left", "LEFT", "l", "왼쪽", "좌", "-1", "　ＬＥＦＴ　", "－１" })
            Assert.True(ConfigValueParser.TryParseSideSetting(v, out string s) && s == "Left", $"'{v}' → '{s}'");

        foreach (string v in new[] { "right", "Right", "r", "오른쪽", "우", "1", "１" })
            Assert.True(ConfigValueParser.TryParseSideSetting(v, out string s) && s == "Right", $"'{v}' → '{s}'");

        foreach (string v in new[] { "center", "C", "중앙", "가운데", "default", "기본", "0", "０" })
            Assert.True(ConfigValueParser.TryParseSideSetting(v, out string s) && s == "Center", $"'{v}' → '{s}'");

        foreach (string v in new[] { null, "", "   ", "top", "2", "middle" })
            Assert.True(!ConfigValueParser.TryParseSideSetting(v, out _), $"잘못된 값 '{v}'이 허용됨");
    }

    private static void AssertBand(LaneCoverBand band, float nearEdge, float nearOpaque, float farOpaque, float farEdge)
    {
        bool Same(float a, float b) => Math.Abs(a - b) < 0.001f;
        Assert.True(Same(band.NearEdge, nearEdge) && Same(band.NearOpaque, nearOpaque) && Same(band.FarOpaque, farOpaque) && Same(band.FarEdge, farEdge),
            $"기대 {nearEdge}/{nearOpaque}/{farOpaque}/{farEdge}, 실제 {band.NearEdge}/{band.NearOpaque}/{band.FarOpaque}/{band.FarEdge}");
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

    private static void ConfigValueParser_ToFileUri_EncodesPlusAndUnicode()
    {
        string uri = ConfigValueParser.ToFileUri(@"H:\hwa\a+b\곡명.ogg");
        Assert.True(uri.StartsWith("file:///H:/hwa/a%2Bb/", StringComparison.Ordinal), $"+ 기호 인코딩 실패: {uri}");
        Assert.True(uri.EndsWith("%EA%B3%A1%EB%AA%85.ogg", StringComparison.Ordinal), $"유니코드 UTF-8 인코딩 실패: {uri}");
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

    private static void ConfigValueParser_IsPlaySceneName_CaseInsensitiveWithoutAlloc()
    {
        Assert.True(ConfigValueParser.IsPlaySceneName("PLAY"), "PLAY는 플레이 씬이어야 합니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("rHyThMgAmE"), "대소문자 혼합 RhythmGame은 플레이 씬이어야 합니다.");
        Assert.True(ConfigValueParser.IsPlaySceneName("MiniGame"), "MiniGame은 플레이 씬이어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName("LOADING_PLAY"), "LOADING 포함 씬은 제외되어야 합니다.");
        Assert.True(!ConfigValueParser.IsPlaySceneName(""), "빈 이름은 제외되어야 합니다.");
    }

    private static void ColorParser_ParsesKeywordsAndCommaSeparatedValues()
    {
        bool okCyan = ColorParser.TryParseKeyword("cyan", out var cyan);
        bool okCyanKr = ColorParser.TryParseKeyword("시안", out var cyanKr);
        Assert.True(okCyan && okCyanKr, "시안 키워드 파싱 실패");
        Assert.True(cyan.Equals(cyanKr), "영문/한글 시안 색상이 달라서는 안 됩니다.");
        Assert.True(!ColorParser.TryParseKeyword(null, out _) && !ColorParser.TryParseKeyword("unknown", out _), "잘못된 키워드는 거부해야 합니다.");

        Assert.True(ColorParser.TryParseCommaSeparated("255, 128, 0", out var orange), "0~255 RGB 파싱 실패");
        Assert.True(Math.Abs(orange.R - 1f) < 1e-4f && Math.Abs(orange.G - 128f / 255f) < 1e-4f && orange.B == 0f && orange.A == 1f, "0~255 RGB 정규화 오류");

        Assert.True(ColorParser.TryParseCommaSeparated("0.2, 0.5, 0.8, 0.9", out var normalized), "0~1 RGBA 파싱 실패");
        Assert.True(Math.Abs(normalized.A - 0.9f) < 1e-4f, "0~1 알파 값 오류");

        Assert.True(ColorParser.TryParseCommaSeparated("-10, 300, 0, 255", out var clamped), "범위 클램프 파싱 실패");
        Assert.True(clamped.R == 0f && clamped.G == 1f && clamped.A == 1f, "0~1 클램프 오류");

        Assert.True(!ColorParser.TryParseCommaSeparated("1,2", out _) && !ColorParser.TryParseCommaSeparated("1,2,3,4,5", out _), "잘못된 요소 개수는 거부해야 합니다.");
    }
}
