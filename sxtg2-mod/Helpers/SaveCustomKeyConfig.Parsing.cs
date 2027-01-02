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

            if (ConfigValueParser.TryParseSideSetting(val, out string side))
                return side;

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

            if (ColorParser.TryParseKeyword(s, out ColorRgba keywordColor))
                return ToUnityColor(keywordColor);

            string hexCandidate = s.StartsWith("#", StringComparison.Ordinal) ? s : "#" + s;
            if (ColorUtility.TryParseHtmlString(hexCandidate, out Color parsedColor))
                return parsedColor;

            if (ColorParser.TryParseCommaSeparated(s, out ColorRgba rgbaColor))
                return ToUnityColor(rgbaColor);

            MelonLogger.Warning($"[SaveCustomKey] {key} 색상 값을 읽지 못했습니다: \"{val}\" → 기본값 유지");
            return defaultColor;
        }

        private static Color ToUnityColor(ColorRgba rgba) => new Color(rgba.R, rgba.G, rgba.B, rgba.A);

        public static bool ParseFlexibleBool(string val, bool defaultValue)
        {
            return ConfigValueParser.ParseFlexibleBool(val, defaultValue);
        }
    }
}
