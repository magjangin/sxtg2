using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace sxtg2.Helpers
{
    /// <summary>
    /// Unity·MelonLoader에 의존하지 않는 설정/파일 도우미. 로직 테스트(sxtg2.LogicTests)가 이 파일을 그대로 링크해 검사한다.
    /// </summary>
    public static class ConfigValueParser
    {
        internal static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };

        /// <summary>커스텀 모드들이 같은 뜻으로 읽는 낱말. 한 모드의 config.txt에서 되던 낱말이 다른 모드에서 "알 수 없는 값"이 되지 않게 목록을 맞춘다.</summary>
        private static readonly HashSet<string> TrueWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1", "true", "t", "on", "yes", "y", "enable", "enabled", "켜기", "켜짐", "켬", "사용", "활성", "활성화", "참", "트루", "예", "是", "开", "开启", "启用", "对", "オン", "有効"
        };

        private static readonly HashSet<string> FalseWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "0", "false", "f", "off", "no", "n", "disable", "disabled", "끄기", "꺼짐", "끔", "미사용", "사용안함", "사용 안함", "사용 안 함", "비활성", "비활성화", "거짓", "폴스", "아니오", "아니요", "否", "关", "关闭", "禁用", "错", "オフ", "無効"
        };

        public static bool ParseFlexibleBool(string val, bool defaultValue)
        {
            if (string.IsNullOrEmpty(val))
                return defaultValue;

            var s = ToHalfWidth(val);
            if (TrueWords.Contains(s))
                return true;
            return !FalseWords.Contains(s) && defaultValue;
        }

        /// <summary>한글·일본어 입력 상태에서 전각으로 들어간 영문·숫자·기호("１", "ｏｎ")를 보통 글자로 바꾸고 앞뒤 공백을 뗀다.</summary>
        public static string ToHalfWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;
            char[] changed = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                char half = c >= '\uFF01' && c <= '\uFF5E' ? (char)(c - 0xFEE0) : c == '\u3000' ? ' ' : c == '\u2212' ? '-' : c;
                if (half == c)
                    continue;
                changed = changed ?? text.ToCharArray();
                changed[i] = half;
            }
            return (changed == null ? text : new string(changed)).Trim();
        }

        /// <summary>
        /// 설정의 숫자. 전각 숫자를 읽고, 마침표 없이 쉼표가 하나뿐이면 소수점으로 본다(쉼표 소수점 지역의 "1,5"). 다른 커스텀 모드의 config.txt와 같은 규칙이다.
        /// </summary>
        public static bool TryParseNumber(string text, out float value)
        {
            string half = ToHalfWidth(text);
            int comma = half.IndexOf(',');
            if (comma >= 0 && comma == half.LastIndexOf(',') && half.IndexOf('.') < 0)
                half = half.Replace(',', '.');
            return float.TryParse(half, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static readonly char[] KeyValueSeparators = { '=', ':', '＝', '：' };

        /// <summary>
        /// 설정 한 줄을 이름과 값으로 나눈다. 빈 줄·주석 줄·구분자가 없는 줄은 false.
        /// 값 뒤의 주석(공백 + # 또는 //)은 뗀다. 전에는 "AutoPlay=1 # 켜기"의 값이 "1 # 켜기"가 되어 기본값(꺼짐)으로 돌아갔고,
        /// "AutoPlay: 1"은 빠진 항목으로 보고 기본값으로 다시 써 버렸다.
        /// </summary>
        public static bool TrySplitSetting(string line, out string key, out string value)
        {
            key = value = null;
            string trimmed = line == null ? string.Empty : line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == '#' || trimmed.StartsWith("//", StringComparison.Ordinal))
                return false;

            int separator = trimmed.IndexOfAny(KeyValueSeparators);
            if (separator <= 0)
                return false;

            key = trimmed.Substring(0, separator).Trim();
            value = trimmed.Substring(separator + 1);
            for (int i = 1; i < value.Length; i++)
            {
                bool startsComment = value[i] == '#' || (value[i] == '/' && i + 1 < value.Length && value[i + 1] == '/');
                if (startsComment && char.IsWhiteSpace(value[i - 1]) && HasNonWhitespaceBefore(value, i))
                {
                    value = value.Substring(0, i);
                    break;
                }
            }
            value = value.Trim();
            return true;
        }

        private static bool HasNonWhitespaceBefore(string text, int endIndex)
        {
            for (int i = 0; i < endIndex; i++)
            {
                if (!char.IsWhiteSpace(text[i]))
                    return true;
            }
            return false;
        }

        public static bool TryParseShapeSetting(string val, bool allowFollow, out int shape)
        {
            shape = 0;
            if (string.IsNullOrEmpty(val))
                return false;

            var s = ToHalfWidth(val).ToLowerInvariant();
            int min = allowFollow ? ShapeFollow : 0;
            if (!ShapeNames.TryGetValue(s, out int parsed) &&
                !int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                return false;
            if (parsed < min || parsed > 2)
                return false;

            shape = parsed;
            return true;
        }

        /// <summary>판정바 모양을 따라가는 값(키뷰어 전용).</summary>
        private const int ShapeFollow = -1;

        private static readonly Dictionary<string, int> ShapeNames = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["rect"] = 0, ["rectangle"] = 0, ["square"] = 0, ["사각"] = 0, ["사각형"] = 0, ["false"] = 0, ["off"] = 0,
            ["capsule"] = 1, ["pill"] = 1, ["알약"] = 1, ["캡슐"] = 1, ["true"] = 1, ["on"] = 1,
            ["triangle"] = 2, ["diamond"] = 2, ["삼각"] = 2, ["삼각형"] = 2, ["다이아몬드"] = 2,
            ["same"] = ShapeFollow, ["default"] = ShapeFollow, ["기본"] = ShapeFollow, ["추종"] = ShapeFollow,
        };

        private static readonly Dictionary<string, string> SideNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["left"] = "Left", ["l"] = "Left", ["왼쪽"] = "Left", ["좌"] = "Left", ["-1"] = "Left",
            ["right"] = "Right", ["r"] = "Right", ["오른쪽"] = "Right", ["우"] = "Right", ["1"] = "Right",
            ["center"] = "Center", ["c"] = "Center", ["중앙"] = "Center", ["가운데"] = "Center",
            ["default"] = "Center", ["기본"] = "Center", ["0"] = "Center",
        };

        public static bool TryParseSideSetting(string val, out string side)
        {
            side = null;
            if (string.IsNullOrEmpty(val))
                return false;

            return SideNames.TryGetValue(ToHalfWidth(val), out side);
        }

        /// <summary>
        /// UnityWebRequest용 file:// URI를 세그먼트별 퍼센트 인코딩으로 만든다.
        /// new Uri(path).AbsoluteUri는 경로의 "%41" 같은 조각을 이스케이프로 풀어 버려 없는 파일을 요청할 수 있다.
        /// 드라이브(C:)와 UNC 호스트는 그대로 두고, 공백·한글·%·#·?를 안전하게 인코딩한다.
        /// </summary>
        public static string ToFileUri(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath))
                return string.Empty;

            string normalized = StripExtendedPrefix(fullPath.Replace('\\', '/'));
            var builder = new StringBuilder("file://", normalized.Length + 16);
            int restStart = AppendRoot(builder, normalized);
            int pos = restStart;
            int builderStartLen = builder.Length;
            while (pos < normalized.Length)
            {
                int slash = normalized.IndexOf('/', pos);
                int end = slash >= 0 ? slash : normalized.Length;
                if (end > pos)
                    builder.Append('/').Append(Uri.EscapeDataString(normalized.Substring(pos, end - pos)));

                if (slash < 0)
                    break;

                pos = slash + 1;
            }

            if (builder.Length == builderStartLen &&
                (normalized == "/" || (restStart == 2 && normalized.Length == 3 && normalized[2] == '/')))
            {
                builder.Append('/');
            }

            return builder.ToString();
        }

        /// <summary>Windows 확장 길이 경로 접두사(\\?\UNC\server\share..., \\?\C:\...)는 호스트가 '?'로 해석되지 않도록 벗긴다.</summary>
        private static string StripExtendedPrefix(string path)
        {
            if (path.StartsWith("//?/UNC/", StringComparison.OrdinalIgnoreCase))
                return "//" + path.Substring(8);
            return path.StartsWith("//?/", StringComparison.Ordinal) ? path.Substring(4) : path;
        }

        /// <summary>UNC 호스트나 드라이브 글자를 그대로 붙이고, 이어서 인코딩할 자리를 돌려준다.</summary>
        private static int AppendRoot(StringBuilder builder, string path)
        {
            if (path.StartsWith("//", StringComparison.Ordinal))
            {
                int hostEnd = path.IndexOf('/', 2);
                if (hostEnd < 0)
                    hostEnd = path.Length;
                builder.Append(path, 2, hostEnd - 2);
                return hostEnd;
            }

            bool hasDrive = path.Length >= 2 && path[1] == ':' &&
                            ((path[0] >= 'A' && path[0] <= 'Z') || (path[0] >= 'a' && path[0] <= 'z'));
            if (!hasDrive)
                return 0;
            builder.Append('/').Append(path, 0, 2);
            return 2;
        }

        public static bool IsPlaySceneName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return false;

            if (sceneName.IndexOf("loading", StringComparison.OrdinalIgnoreCase) >= 0)
                return false;

            return sceneName.IndexOf("play", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("rhythm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("game", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
