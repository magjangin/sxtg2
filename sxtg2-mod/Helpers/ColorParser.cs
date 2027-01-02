using System;
using System.Collections.Generic;

namespace sxtg2.Helpers
{
    /// <summary>Unity <c>Color</c>에 의존하지 않는 RGBA 값.</summary>
    public readonly struct ColorRgba
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;

        public ColorRgba(float r, float g, float b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    /// <summary>
    /// 설정 파일 색상 문자열의 키워드·쉼표 RGBA 순수 파서.
    /// sxtg2.LogicTests에서 Unity 없이 직접 검증한다.
    /// </summary>
    public static class ColorParser
    {
        private static readonly Dictionary<string, ColorRgba> ColorKeywords = BuildColorKeywords(
            ("cyan 시안 청록 청록색 민트 민트색", new ColorRgba(0.15f, 0.75f, 0.85f, 0.85f)),
            ("magenta pink 마젠타 분홍 분홍색 핑 핫핑크", new ColorRgba(1.0f, 0.25f, 0.5f, 0.9f)),
            ("yellow 노랑 노란색 황색", new ColorRgba(1.0f, 0.85f, 0.20f, 0.9f)),
            ("red 빨강 빨간색 적색", new ColorRgba(0.95f, 0.25f, 0.25f, 0.9f)),
            ("blue 파랑 파란색 청색", new ColorRgba(0.20f, 0.50f, 0.85f, 0.9f)),
            ("green 초록 초록색 녹색", new ColorRgba(0.25f, 0.85f, 0.35f, 0.9f)),
            ("white 흰색 하양 백색", new ColorRgba(0.95f, 0.95f, 0.95f, 0.9f)),
            ("black 검정 검은색 흑색", new ColorRgba(0.08f, 0.08f, 0.08f, 0.85f)),
            ("orange 주황 주황색", new ColorRgba(1.0f, 0.55f, 0.15f, 0.9f)),
            ("purple violet 보라 보라색 자색", new ColorRgba(0.65f, 0.35f, 0.85f, 0.9f)),
            ("sky skyblue 하늘 하늘색", new ColorRgba(0.40f, 0.75f, 1.0f, 0.9f)));

        private static Dictionary<string, ColorRgba> BuildColorKeywords(params (string Names, ColorRgba Color)[] rows)
        {
            var table = new Dictionary<string, ColorRgba>(StringComparer.Ordinal);
            foreach (var (names, color) in rows)
            {
                foreach (string name in names.Split(' '))
                    table.Add(name, color);
            }
            return table;
        }

        public static bool TryParseKeyword(string normalizedLower, out ColorRgba color)
        {
            if (string.IsNullOrEmpty(normalizedLower))
            {
                color = default;
                return false;
            }
            return ColorKeywords.TryGetValue(normalizedLower, out color);
        }

        public static bool TryParseCommaSeparated(string text, out ColorRgba color)
        {
            color = default;
            if (string.IsNullOrEmpty(text))
                return false;

            var parts = text.Split(',');
            if (parts.Length != 3 && parts.Length != 4)
                return false;

            if (!ConfigValueParser.TryParseNumber(parts[0], out float r) ||
                !ConfigValueParser.TryParseNumber(parts[1], out float g) ||
                !ConfigValueParser.TryParseNumber(parts[2], out float b))
            {
                return false;
            }

            float a = 1f;
            if (parts.Length == 4 && !ConfigValueParser.TryParseNumber(parts[3], out a))
                return false;

            if (r > 1f || g > 1f || b > 1f || a > 1f)
            {
                r /= 255f;
                g /= 255f;
                b /= 255f;
                if (a > 1f)
                    a /= 255f;
            }

            color = new ColorRgba(Clamp01(r), Clamp01(g), Clamp01(b), Clamp01(a));
            return true;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
