using System;
using System.Collections.Generic;

namespace sxtg2.Helpers
{
    /// <summary>
    /// Unity KeyCode 이름 문자열을 키뷰어 표시 라벨로 바꾼다.
    /// UnityEngine에 의존하지 않는 순수 로직이라 sxtg2.LogicTests가 직접 링크해 검증한다.
    /// </summary>
    public static class KeyLabelFormatter
    {
        private static readonly Dictionary<string, string> NamedLabels =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Space", "SPC" },
                { "LeftShift", "LSFT" },
                { "RightShift", "RSFT" },
                { "LeftControl", "LCTL" },
                { "RightControl", "RCTL" },
                { "LeftAlt", "LALT" },
                { "RightAlt", "RALT" },
                { "Semicolon", ";" },
                { "Quote", "'" },
                { "Comma", "," },
                { "Period", "." },
                { "Slash", "/" },
                { "Backslash", "\\" },
                { "LeftBracket", "[" },
                { "RightBracket", "]" },
                { "Minus", "-" },
                { "Equals", "=" },
                { "UpArrow", "↑" },
                { "DownArrow", "↓" },
                { "LeftArrow", "←" },
                { "RightArrow", "→" },
            };

        public static string Format(string keyName)
        {
            if (string.IsNullOrEmpty(keyName) || string.Equals(keyName, "None", StringComparison.Ordinal))
                return "-";

            if (keyName.StartsWith("Alpha", StringComparison.Ordinal) && keyName.Length == 6)
                return keyName.Substring(5);
            if (keyName.StartsWith("Keypad", StringComparison.Ordinal))
                return "#" + keyName.Substring(6);

            if (NamedLabels.TryGetValue(keyName, out string label))
                return label;

            return keyName.Length <= 4 ? keyName : keyName.Substring(0, 4);
        }
    }
}
