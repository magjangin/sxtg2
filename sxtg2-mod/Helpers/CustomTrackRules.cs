using System;
using System.Collections.Generic;
using System.Globalization;

namespace sxtg2.Helpers
{
    /// <summary>
    /// 커스텀 트랙 ID·난이도 배열·앨범 폴더 필터용 순수 규칙.
    /// Unity/MelonLoader에 의존하지 않아 sxtg2.LogicTests에서 직접 검증할 수 있다.
    /// </summary>
    public static class CustomTrackRules
    {
        private const int LevelSlotCount = 4;
        private static readonly char[] PathSeparators = { '/', '\\' };

        public static bool IsIgnoredAlbumDirectoryName(string name)
        {
            return string.IsNullOrEmpty(name) ||
                   string.Equals(name, "__MACOSX", StringComparison.OrdinalIgnoreCase) ||
                   name.StartsWith("._", StringComparison.Ordinal);
        }

        /// <summary>
        /// "앨범 폴더명/파일명"을 대문자 기준으로 FNV-1a 64비트 해시해 안정적인 CUSTOM_ ID를 만든다.
        /// 호스트 OS와 무관하게 '/'와 '\\'를 모두 구분자로 처리한다.
        /// </summary>
        public static string BuildStableCustomId(string path)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;

            SplitAlbumAndFileName(path, out string albumName, out string fileName);
            string stablePath = albumName + "/" + fileName;
            foreach (char character in stablePath.ToUpperInvariant())
            {
                hash ^= character;
                hash *= prime;
            }

            return $"CUSTOM_{hash:X16}";
        }

        public static string[] BuildLevelArray(IReadOnlyList<int> difficulties, string[] fallback)
        {
            var levels = new string[LevelSlotCount];
            bool hasCustomLevels = difficulties != null && difficulties.Count > 0;

            for (int i = 0; i < levels.Length; i++)
            {
                int value = hasCustomLevels
                    ? difficulties[Math.Min(i, difficulties.Count - 1)]
                    : -1;
                if (value >= 0)
                {
                    levels[i] = value.ToString("D2", CultureInfo.InvariantCulture);
                }
                else if (fallback != null && i < fallback.Length && !string.IsNullOrEmpty(fallback[i]))
                {
                    levels[i] = fallback[i];
                }
                else
                {
                    levels[i] = "00";
                }
            }

            return levels;
        }

        private static void SplitAlbumAndFileName(string path, out string albumName, out string fileName)
        {
            albumName = string.Empty;
            fileName = string.Empty;
            if (string.IsNullOrEmpty(path))
                return;

            string trimmed = path.TrimEnd(PathSeparators);
            if (trimmed.Length == 0)
                return;

            int fileSep = trimmed.LastIndexOfAny(PathSeparators);
            if (fileSep < 0)
            {
                fileName = trimmed;
                return;
            }

            fileName = trimmed.Substring(fileSep + 1);
            string dir = trimmed.Substring(0, fileSep).TrimEnd(PathSeparators);
            if (dir.Length == 0)
                return;

            int dirSep = dir.LastIndexOfAny(PathSeparators);
            albumName = dirSep >= 0 ? dir.Substring(dirSep + 1) : dir;
        }
    }
}
