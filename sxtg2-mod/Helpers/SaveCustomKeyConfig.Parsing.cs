using System;
using System.Collections.Generic;
using System.Globalization;
using MelonLoader;
using UnityEngine;

namespace sxtg2.Helpers
{
    public static partial class SaveCustomKeyConfig
    {
        private static IEnumerable<KeyValuePair<string, string>> CurrentValues()
        {
            foreach (var section in Sections)
            {
                foreach (var setting in section.Settings)
                {
                    if (!setting.Legacy)
                        yield return new KeyValuePair<string, string>(setting.Key, setting.Format());
                }
            }
        }

        private static string Summary()
        {
            var parts = new List<string>();
            foreach (var section in Sections)
            {
                var values = new List<string>();
                foreach (var setting in section.Settings)
                {
                    if (!setting.Legacy)
                        values.Add($"{setting.Key}={setting.Format()}");
                }
                parts.Add($"[{section.Title}] {string.Join(", ", values)}");
            }
            return string.Join(" ", parts);
        }

        /// <summary>재로드 전후를 비교해 실제로 바뀐 항목만 로그로 남기기 위한 스냅샷.</summary>
        private static Dictionary<string, string> Snapshot()
        {
            var snapshot = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in CurrentValues())
                snapshot[entry.Key] = entry.Value;
            return snapshot;
        }

        private static void LogDiff(Dictionary<string, string> before, Dictionary<string, string> after, string reason)
        {
            var changes = new List<string>();
            foreach (var entry in after)
            {
                if (before.TryGetValue(entry.Key, out string old) && !string.Equals(old, entry.Value, StringComparison.Ordinal))
                    changes.Add($"{entry.Key}: {old} → {entry.Value}");
            }

            if (changes.Count == 0)
            {
                if (ModLog.Level == ModLogLevel.Verbose)
                    ModLog.Verbose($"[SaveCustomKey] 설정 재로드 #{_reloadCount} ({reason}) - 변경 없음");
                return;
            }

            MelonLogger.Msg($"[SaveCustomKey] 설정 재로드 #{_reloadCount} ({reason}) - {changes.Count}개 항목이 이번 플레이부터 적용됩니다");
            foreach (var change in changes)
                MelonLogger.Msg($"[SaveCustomKey]   · {change}");
        }

        private static string ColorText(Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);

        private static string NumText(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

        public static bool IsMaxScoreCustom => Math.Abs(MaxScore - DefaultMaxScore) > 0.001f;

        public static float ParseFloatSetting(string key, string val, float defaultValue, float min, float max)
        {
            if (string.IsNullOrEmpty(val))
                return defaultValue;

            if (!ConfigValueParser.TryParseNumber(val, out float parsed))
            {
                MelonLogger.Warning($"[SaveCustomKey] {key} 값을 숫자로 읽지 못했습니다: \"{val}\" → 기본값 {defaultValue:0.###} 유지");
                return defaultValue;
            }

            if (parsed < min || parsed > max)
            {
                MelonLogger.Warning($"[SaveCustomKey] {key}는 {min:0.###} ~ {max:0.###} 범위여야 합니다: {parsed:0.###} → 기본값 {defaultValue:0.###} 유지");
                return defaultValue;
            }

            return parsed;
        }

        public static string ParseSideSetting(string key, string val, string defaultValue)
        {
            if (string.IsNullOrEmpty(val))
                return defaultValue;

            var s = ConfigValueParser.ToHalfWidth(val).ToLowerInvariant();

            if (s == "left" || s == "l" || s == "왼쪽" || s == "좌" || s == "-1")
                return "Left";

            if (s == "right" || s == "r" || s == "오른쪽" || s == "우" || s == "1")
                return "Right";

            if (s == "center" || s == "c" || s == "중앙" || s == "가운데" || s == "default" || s == "기본" || s == "0")
                return "Center";

            MelonLogger.Warning($"[SaveCustomKey] {key} 값을 알 수 없습니다: \"{val}\" (Left/Right/Center 중 하나) → 기본값 {defaultValue} 유지");
            return defaultValue;
        }

        public static int ParseShapeSetting(string key, string val, int defaultValue, bool allowFollow = false)
        {
            if (string.IsNullOrEmpty(val))
                return defaultValue;

            if (ConfigValueParser.TryParseShapeSetting(val, allowFollow, out int shape))
                return shape;

            string allowed = allowFollow
                ? "-1=추종, 0=사각, 1=알약, 2=삼각"
                : "0=사각, 1=알약, 2=삼각";
            MelonLogger.Warning($"[SaveCustomKey] {key} 모양 설정 값을 알 수 없습니다: \"{val}\" ({allowed}) → 기본값 유지");
            return defaultValue;
        }

        public static Color ParseColorSetting(string key, string val, Color defaultColor)
        {
            if (string.IsNullOrEmpty(val))
                return defaultColor;

            string s = ConfigValueParser.ToHalfWidth(val).ToLowerInvariant();

            if (TryParseColorKeyword(s, out Color keywordColor))
                return keywordColor;

            string hexCandidate = s.StartsWith("#", StringComparison.Ordinal) ? s : "#" + s;
            if (ColorUtility.TryParseHtmlString(hexCandidate, out Color parsedColor))
                return parsedColor;

            if (TryParseCommaSeparatedColor(s, out Color rgbaColor))
                return rgbaColor;

            MelonLogger.Warning($"[SaveCustomKey] {key} 색상 값을 읽지 못했습니다: \"{val}\" → 기본값 유지");
            return defaultColor;
        }

        private static bool TryParseColorKeyword(string s, out Color color) => ColorKeywords.TryGetValue(s, out color);

        private static readonly Dictionary<string, Color> ColorKeywords = BuildColorKeywords(
            ("cyan 시안 청록 청록색 민트 민트색", new Color(0.15f, 0.75f, 0.85f, 0.85f)),
            ("magenta pink 마젠타 분홍 분홍색 핑 핫핑크", new Color(1.0f, 0.25f, 0.5f, 0.9f)),
            ("yellow 노랑 노란색 황색", new Color(1.0f, 0.85f, 0.20f, 0.9f)),
            ("red 빨강 빨간색 적색", new Color(0.95f, 0.25f, 0.25f, 0.9f)),
            ("blue 파랑 파란색 청색", new Color(0.20f, 0.50f, 0.85f, 0.9f)),
            ("green 초록 초록색 녹색", new Color(0.25f, 0.85f, 0.35f, 0.9f)),
            ("white 흰색 하양 백색", new Color(0.95f, 0.95f, 0.95f, 0.9f)),
            ("black 검정 검은색 흑색", new Color(0.08f, 0.08f, 0.08f, 0.85f)),
            ("orange 주황 주황색", new Color(1.0f, 0.55f, 0.15f, 0.9f)),
            ("purple violet 보라 보라색 자색", new Color(0.65f, 0.35f, 0.85f, 0.9f)),
            ("sky skyblue 하늘 하늘색", new Color(0.40f, 0.75f, 1.0f, 0.9f)));

        private static Dictionary<string, Color> BuildColorKeywords(params (string Names, Color Color)[] rows)
        {
            var table = new Dictionary<string, Color>(StringComparer.Ordinal);
            foreach (var (names, color) in rows)
            {
                foreach (string name in names.Split(' '))
                    table.Add(name, color);
            }
            return table;
        }

        private static bool TryParseCommaSeparatedColor(string s, out Color color)
        {
            color = default;
            var parts = s.Split(',');
            if (parts.Length != 3 && parts.Length != 4)
                return false;

            if (!TryParseColorComponent(parts[0], out float r) ||
                !TryParseColorComponent(parts[1], out float g) ||
                !TryParseColorComponent(parts[2], out float b))
            {
                return false;
            }

            float a = 1f;
            if (parts.Length == 4 && !TryParseColorComponent(parts[3], out a))
                return false;

            if (r > 1f || g > 1f || b > 1f || a > 1f)
            {
                r /= 255f;
                g /= 255f;
                b /= 255f;
                if (a > 1f)
                    a /= 255f;
            }

            color = new Color(
                Mathf.Clamp01(r),
                Mathf.Clamp01(g),
                Mathf.Clamp01(b),
                Mathf.Clamp01(a));
            return true;
        }

        private static bool TryParseColorComponent(string raw, out float value)
        {
            return ConfigValueParser.TryParseNumber(raw, out value);
        }

        public static bool ParseFlexibleBool(string val, bool defaultValue)
        {
            return ConfigValueParser.ParseFlexibleBool(val, defaultValue);
        }
    }
}
