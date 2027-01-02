using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static partial class Program
{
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

    private static void BgaSyncMath_HandlesZeroAndNegativeLengths()
    {
        Assert.True(!BgaSyncMath.IsPastEnd(10.0, -5.0, false), "음수 영상 길이는 끝으로 판정하지 않아야 합니다.");
        Assert.True(Math.Abs(BgaSyncMath.ExpectedVideoTime(10.0, -5.0, true) - 10.0) < 1e-9, "음수 영상 길이는 BGM 시간 그대로여야 합니다.");
        Assert.True(Math.Abs(BgaSyncMath.Difference(12.0, 10.0, -5.0, true) - 2.0) < 1e-9, "음수 영상 길이는 차이를 접지 않아야 합니다.");
        Assert.True(!BgaSyncMath.IsPastEnd(0.0, BgaSyncMath.MinKnownLength, false), "MinKnownLength 이하 길이는 모르는 값으로 봐야 합니다.");
        Assert.True(BgaSyncMath.IsPastEnd(1.0 - BgaSyncMath.EndMargin, 1.0, false), "끝 여유 경계는 끝으로 판정해야 합니다.");
    }

    private static void BgaSyncMath_ComputeTargetPlaybackSpeed_FollowsHysteresis()
    {
        // 오차가 작으면 속도 1.0 유지
        Assert.True(!BgaSyncMath.ComputeTargetPlaybackSpeed(1.0f, 0.03f, out _), "0.03초 오차는 속도를 바꾸지 않아야 합니다.");
        // 오차가 0.05초 초과이면 ±2% 보정
        Assert.True(BgaSyncMath.ComputeTargetPlaybackSpeed(1.0f, 0.07f, out float slow) && Math.Abs(slow - 0.98f) < 1e-5f, $"빠른 영상 보정 오류: {slow}");
        Assert.True(BgaSyncMath.ComputeTargetPlaybackSpeed(1.0f, -0.07f, out float fast) && Math.Abs(fast - 1.02f) < 1e-5f, $"느린 영상 보정 오류: {fast}");
        // 오차가 0.10초 초과이면 ±5% 보정
        Assert.True(BgaSyncMath.ComputeTargetPlaybackSpeed(1.0f, 0.15f, out float slowBig) && Math.Abs(slowBig - 0.95f) < 1e-5f, $"큰 오차 감속 오류: {slowBig}");
        Assert.True(BgaSyncMath.ComputeTargetPlaybackSpeed(0.98f, -0.15f, out float fastBig) && Math.Abs(fastBig - 1.05f) < 1e-5f, $"큰 오차 가속 오류: {fastBig}");
        // 이미 보정 중일 때는 0.01초 이하로 들어와야 1.0으로 복귀(히스테리시스)
        Assert.True(!BgaSyncMath.ComputeTargetPlaybackSpeed(0.98f, 0.03f, out _), "보정 중 0.03초 오차는 기존 보정 속도를 유지해야 합니다.");
        Assert.True(BgaSyncMath.ComputeTargetPlaybackSpeed(0.98f, 0.005f, out float reset) && Math.Abs(reset - 1.0f) < 1e-5f, $"안정 시 1.0 복귀 오류: {reset}");
        // 비유한 입력은 무시
        Assert.True(!BgaSyncMath.ComputeTargetPlaybackSpeed(float.NaN, 0.2f, out _), "NaN 현재 속도는 무시해야 합니다.");
        Assert.True(!BgaSyncMath.ComputeTargetPlaybackSpeed(1.0f, float.PositiveInfinity, out _), "무한대 차이는 무시해야 합니다.");
    }

    private static void KeyLabelFormatter_FormatsSpecialDigitsAndTruncates()
    {
        foreach (var (keyName, expected) in new[]
        {
            (null, "-"), ("", "-"), ("None", "-"),
            ("Alpha0", "0"), ("Alpha9", "9"), ("Alpha12", "Alph"),
            ("Keypad1", "#1"), ("KeypadEnter", "#Enter"),
            ("Space", "SPC"), ("LeftShift", "LSFT"), ("RightControl", "RCTL"),
            ("Semicolon", ";"), ("UpArrow", "↑"), ("LeftBracket", "["),
            ("A", "A"), ("F12", "F12"), ("Home", "Home"), ("Escape", "Esca"),
        })
        {
            string got = KeyLabelFormatter.Format(keyName);
            Assert.True(got == expected, $"{keyName ?? "(null)"} → '{got}' (기대 '{expected}')");
        }
    }

    private static void CustomNoteRules_ExtractsTypeAndOrdersCandidates()
    {
        Assert.True(CustomNoteRules.ExtractNoteType(null) == null, "null 이름은 null이어야 합니다.");
        Assert.True(CustomNoteRules.ExtractNoteType("") == null, "빈 이름은 null이어야 합니다.");
        Assert.True(CustomNoteRules.ExtractNoteType("Default_Blue(Clone)") == "Blue", "_Blue 판별 실패");
        Assert.True(CustomNoteRules.ExtractNoteType("_red") == "Red", "_red 판별 실패");
        Assert.True(CustomNoteRules.ExtractNoteType("Skin_GATE(Clone)") == "Gate", "_GATE 판별 실패");
        Assert.True(CustomNoteRules.ExtractNoteType("Default_White(Clone)") == null, "알 수 없는 타입은 null이어야 합니다.");

        Assert.True(string.Join(",", CustomNoteRules.GetNoteSpriteCandidates(null)) == "", "null 타입 후보가 비어 있어야 합니다.");
        Assert.True(string.Join(",", CustomNoteRules.GetNoteSpriteCandidates("Red")) == "Red", "Red 후보 오류");
        Assert.True(string.Join(",", CustomNoteRules.GetNoteSpriteCandidates("Gate")) == "Gate,Blue", "Gate는 Blue 폴백을 포함해야 합니다.");

        Assert.True(
            string.Join(",", CustomNoteRules.GetPrioritizedSpriteCandidates("Red", "Tail", "TailNote")) == "RedTail,TailRed,Tail,TailNote",
            "RedTail 우선순위 오류");
        Assert.True(
            string.Join(",", CustomNoteRules.GetPrioritizedSpriteCandidates(null, "Hold", "HoldTexture")) == "Hold,HoldTexture",
            "타입 없는 Hold 우선순위 오류");
    }
}
