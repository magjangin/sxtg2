using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MelonLoader;
using sxtg2.Helpers;

namespace sxtg2.Loaders
{
    public static partial class BmsParser
    {
        public enum NoteType
        {
            Normal,
            Long,
            HoldEnd,
            Open,
            Close
        }

        public class ParsedNote
        {
            public float Time { get; set; }
            public int Lane { get; set; }
            public NoteType NoteType { get; set; }
            public float Length { get; set; }
            public string OriginalNoteValue { get; set; }
        }

        public class ParseResult
        {
            public float BaseBpm { get; set; }
            public List<ParsedNote> Notes { get; set; }
            public ParseStatistics Statistics { get; set; }
        }

        public class ParseStatistics
        {
            public int TotalNotes { get; set; }
            public int NormalNotes { get; set; }
            public int LongNotes { get; set; }
            public int OpenNotes { get; set; }
            public int HoldEndNotes { get; set; }
            public int CloseNotes { get; set; }
            public List<MissingEndNoteInfo> MissingEndNotes { get; } =
                new List<MissingEndNoteInfo>();
            public List<MissingEndNoteInfo> OrphanEndNotes { get; } =
                new List<MissingEndNoteInfo>();
        }

        public class MissingEndNoteInfo
        {
            public int Lane { get; set; }
            public float Time { get; set; }
            public string NoteType { get; set; }
        }

        private static readonly Dictionary<string, int> LaneMapping =
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "16", 0 },
                { "11", 1 },
                { "12", 2 },
                { "13", 3 },
                { "14", 4 },
                { "15", 5 },
                { "18", 6 }
            };

        private static readonly Dictionary<string, NoteType> NoteTypeMapping =
            new Dictionary<string, NoteType>(StringComparer.Ordinal)
            {
                { "01", NoteType.Normal },
                { "02", NoteType.Long },
                { "03", NoteType.HoldEnd },
                { "04", NoteType.Open },
                { "05", NoteType.Close }
            };

        private static readonly object CacheLock = new object();
        // 수정 시각만 보면 같은 시각 해상도 안에서 고친 파일을 옛 결과로 돌려줄 수 있어 크기도 같이 본다.
        private static readonly Dictionary<string, (long Ticks, long Length, ParseResult Result)> FileCache =
            new Dictionary<string, (long, long, ParseResult)>(StringComparer.OrdinalIgnoreCase);

        // 전각 공백(일본어·한국어 입력)과 줄바꿈 없는 공백(웹에서 복사)도 이름과 값 사이의 빈칸이다
        private static readonly char[] WhitespaceSeparators = { ' ', '\t', '\u3000', '\u00A0' };
        private static readonly char[] WavKeySeparators = { ' ', '\t', '\u3000', '\u00A0', ':' };

        private const int MaxCacheEntries = 64;
        private const int DefaultNoteValueWidth = 2;
        private const int ExtendedNoteValueWidth = 3;
        private const float DefaultBpm = 150f;
        private const float MinBpm = 1f;

        public static ParseResult ParseBmsFileWithStatistics(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return null;

            try
            {
                string fullPath = Path.GetFullPath(filePath);
                // 존재 여부·수정 시각·크기를 파일 정보 한 번 조회로 얻는다.
                var info = new FileInfo(fullPath);
                if (!info.Exists)
                    return null;

                long ticks = info.LastWriteTimeUtc.Ticks;
                long length = info.Length;
                if (TryGetCachedResult(fullPath, ticks, length, out var cached))
                    return cached;

                var result = ParseBmsFromLines(SharedFile.ReadAllText(fullPath).Split(ConfigValueParser.LineSeparators, StringSplitOptions.None));
                if (result != null)
                    StoreCachedResult(fullPath, ticks, length, result);

                return result;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[BmsParser] 파일 읽기 오류 ({filePath}): {ex.GetType().Name}: {ex.Message}");
                return null;
            }
        }

        private static bool TryGetCachedResult(string fullPath, long ticks, long length, out ParseResult result)
        {
            lock (CacheLock)
            {
                if (FileCache.TryGetValue(fullPath, out var cached) &&
                    cached.Ticks == ticks &&
                    cached.Length == length)
                {
                    result = cached.Result;
                    return true;
                }
            }

            result = null;
            return false;
        }

        private static void StoreCachedResult(string fullPath, long ticks, long length, ParseResult result)
        {
            lock (CacheLock)
            {
                if (FileCache.Count >= MaxCacheEntries && !FileCache.ContainsKey(fullPath))
                    FileCache.Clear();
                FileCache[fullPath] = (ticks, length, result);
            }
        }

        public static ParseResult ParseBmsFromText(string text, string sourceName = "inline")
        {
            if (string.IsNullOrEmpty(text))
                return null;

            return ParseBmsFromLines(
                text.Split(ConfigValueParser.LineSeparators, StringSplitOptions.None));
        }

        public static ParseResult ParseBmsFromLines(string[] lines)
        {
            if (lines == null)
                return null;

            try
            {
                // #RANDOM/#IF 갈래를 풀지 않으면 모든 갈래의 노트가 겹쳐 들어간다(v1.10.8).
                lines = BmsControlFlow.Apply(lines, out var branches);
                if (branches.HasControlFlow)
                    MelonLogger.Warning($"[BmsParser] {branches.Describe()}");

                float bpm = FindBaseBpm(lines);
                int valueWidth = DetectNoteValueWidth(lines);
                var timeline = BmsTimeline.Build(lines, bpm);
                var notes = ParseNotesFromLines(lines, valueWidth, timeline);

                var statistics = BuildStatistics(notes);
                PairHoldNotes(notes, statistics);
                notes.RemoveAll(note =>
                    note.NoteType == NoteType.HoldEnd ||
                    note.NoteType == NoteType.Close);
                statistics.TotalNotes = notes.Count;

                return new ParseResult
                {
                    BaseBpm = bpm,
                    Notes = notes,
                    Statistics = statistics
                };
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[BmsParser] 파싱 오류: {ex}");
                return null;
            }
        }

        private static List<ParsedNote> ParseNotesFromLines(string[] lines, int valueWidth, BmsTimeline timeline)
        {
            var notes = new List<ParsedNote>();
            foreach (string rawLine in lines)
            {
                string line = rawLine?.Trim();
                if (string.IsNullOrEmpty(line) || line[0] != '#')
                    continue;

                int colon = line.IndexOf(':');
                if (colon <= 1)
                    continue;

                ParseNoteData(
                    line.Substring(1, colon - 1),
                    line.Substring(colon + 1),
                    valueWidth,
                    timeline,
                    notes);
            }
            return notes;
        }

        private static float FindBaseBpm(IEnumerable<string> lines)
        {
            foreach (string rawLine in lines)
            {
                string line = rawLine?.Trim();
                if (string.IsNullOrEmpty(line) ||
                    !line.StartsWith("#BPM", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string[] split = line.Substring(1).Split(WhitespaceSeparators, 2);
                if (split.Length == 2 &&
                    split[0].Equals("BPM", StringComparison.OrdinalIgnoreCase) &&
                    float.TryParse(
                        split[1].Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out float bpm) &&
                    !float.IsNaN(bpm) &&
                    !float.IsInfinity(bpm) &&
                    bpm > 0f)
                {
                    return Math.Max(MinBpm, bpm);
                }
            }

            return DefaultBpm;
        }

        private static int DetectNoteValueWidth(IEnumerable<string> lines)
        {
            foreach (string rawLine in lines)
            {
                string line = rawLine?.Trim();
                if (string.IsNullOrEmpty(line) ||
                    !line.StartsWith("#WAV", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int keyEnd = line.IndexOfAny(WavKeySeparators);
                string key = keyEnd >= 0
                    ? line.Substring(1, keyEnd - 1)
                    : line.Substring(1);
                // #WAVCMD/#WAVVOL/#WAVPAN은 키음 정의가 아닌 명령이다. 3자리 이름으로 세면 2자리 차트의 노트 대부분이 사라진다.
                // 또한 base-36이 아닌 비정상 키(#WAV-01 등)도 3자리로 오인하지 않는다.
                if (key.Length == 6 &&
                    !key.Equals("WAVCMD", StringComparison.OrdinalIgnoreCase) &&
                    !key.Equals("WAVVOL", StringComparison.OrdinalIgnoreCase) &&
                    !key.Equals("WAVPAN", StringComparison.OrdinalIgnoreCase) &&
                    BmsTimeline.IsAllBase36(key.Substring(3)))
                    return ExtendedNoteValueWidth;
            }

            return DefaultNoteValueWidth;
        }
    }
}
