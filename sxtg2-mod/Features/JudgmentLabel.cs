using System.Globalization;

namespace sxtg2.Features
{
    /// <summary>판정바 글자("+3.2 ms · BLUESTAR (FAST)")를 만든다. Unity를 쓰지 않아 단위 시험이 그대로 돌린다.</summary>
    internal static class JudgmentLabel
    {
        /// <summary>
        /// 화면에 0.0으로 보이는 오차(±0.05ms 미만)는 빠르지도 느리지도 않으므로 FAST/SLOW를 붙이지 않는다.
        /// 예전에는 자동 재생처럼 정확히 0인 판정도 "+0.0 ms (FAST)"였다(v1.7.0, 다른 네 모드와 같게).
        /// </summary>
        internal static string Format(float offsetMs, string judgeName)
        {
            float shown = offsetMs > -0.05f && offsetMs < 0.05f ? 0f : offsetMs;
            string sign = shown > 0f ? "+" : "";
            string tag = shown > 0f ? " (FAST)" : shown < 0f ? " (SLOW)" : "";
            return sign + shown.ToString("F1", CultureInfo.InvariantCulture) + " ms · " + judgeName + tag;
        }
    }
}
