using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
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

            var s = val.Trim().ToLowerInvariant();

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

            string s = val.Trim().ToLowerInvariant();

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

        private static bool TryParseColorKeyword(string s, out Color color)
        {
            switch (s)
            {
                case "cyan": case "시안": case "청록": case "청록색": case "민트": case "민트색":
                    color = new Color(0.15f, 0.75f, 0.85f, 0.85f); return true;
                case "magenta": case "pink": case "마젠타": case "분홍": case "분홍색": case "핑": case "핫핑크":
                    color = new Color(1.0f, 0.25f, 0.5f, 0.9f); return true;
                case "yellow": case "노랑": case "노란색": case "황색":
                    color = new Color(1.0f, 0.85f, 0.20f, 0.9f); return true;
                case "red": case "빨강": case "빨간색": case "적색":
                    color = new Color(0.95f, 0.25f, 0.25f, 0.9f); return true;
                case "blue": case "파랑": case "파란색": case "청색":
                    color = new Color(0.20f, 0.50f, 0.85f, 0.9f); return true;
                case "green": case "초록": case "초록색": case "녹색":
                    color = new Color(0.25f, 0.85f, 0.35f, 0.9f); return true;
                case "white": case "흰색": case "하양": case "백색":
                    color = new Color(0.95f, 0.95f, 0.95f, 0.9f); return true;
                case "black": case "검정": case "검은색": case "흑색":
                    color = new Color(0.08f, 0.08f, 0.08f, 0.85f); return true;
                case "orange": case "주황": case "주황색":
                    color = new Color(1.0f, 0.55f, 0.15f, 0.9f); return true;
                case "purple": case "violet": case "보라": case "보라색": case "자색":
                    color = new Color(0.65f, 0.35f, 0.85f, 0.9f); return true;
                case "sky": case "skyblue": case "하늘": case "하늘색":
                    color = new Color(0.40f, 0.75f, 1.0f, 0.9f); return true;
                default:
                    color = default; return false;
            }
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
            return float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) &&
                   !float.IsInfinity(value);
        }

        public static bool ParseFlexibleBool(string val, bool defaultValue)
        {
            return ConfigValueParser.ParseFlexibleBool(val, defaultValue);
        }
    }
}
