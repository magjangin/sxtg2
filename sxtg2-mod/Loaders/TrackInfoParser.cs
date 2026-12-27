using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MelonLoader;
using sxtg2.Helpers;

namespace sxtg2.Loaders
{
    public static class TrackInfoParser
    {
        public class TrackInfo
        {
            public string Title { get; set; } = "";
            public string Artist { get; set; } = "";
            public List<int> Difficulties { get; set; } = new List<int>();
        }

        private static readonly string[] TRACK_INFO_FILE_NAMES = 
            { "trackinfo.txt", "info.txt" };
        // 자리를 나누는 구분자. 이것이 하나라도 있으면 읽지 못한 칸도 자리를 지킨다.
        private static readonly char[] DifficultySlotSeparators = { ',', '，', '、', '/', '／', ';', '；' };
        private static readonly char[] DifficultySpaces = { ' ', '\t', '　' };
        private static readonly char[] KeyValueSeparators = { ':', '：' };

        /// <summary>읽을 수 없는 난이도 칸. 그 칸만 바탕 곡의 값을 쓴다.</summary>
        public const int UnreadableLevel = -1;

        // 후속판(sxtg2-update)과 같은 키. 두 모드가 같은 곡 폴더를 쓴다.
        private static readonly string[] TitleParts = { "곡 제목", "곡제목", "title", "曲名", "歌名", "标题", "標題", "タイトル" };
        private static readonly string[] ArtistParts = { "아티스트", "artist", "作曲", "曲师", "曲師", "艺术家", "藝術家", "アーティスト" };
        private static readonly string[] DifficultyParts = { "난이도", "difficulty", "level", "难度", "難度", "难易度", "難易度", "レベル" };

        // 곡 제목이 아닌 제목(부제·원곡·앨범), 곡 아티스트가 아닌 크레딧(BGA·자켓·원곡·앨범 …)
        private static readonly string[] OtherTitleParts = { "subtitle", "sub title", "sub-title", "sub_title", "부제", "副标题", "副標題", "サブタイトル", "original", "원곡", "原曲", "album", "앨범" };
        private static readonly string[] OtherArtistParts = { "original", "원곡", "sub artist", "sub-artist", "sub_artist", "url", "bga", "영상", "video", "movie", "jacket", "자켓", "재킷", "illust", "일러스트", "album", "앨범", "chart", "채보", "原曲", "イラスト" };

        /// <summary>
        /// 앨범 폴더에서 txt 파일을 찾아 곡 정보를 파싱합니다.
        /// </summary>
        /// <param name="albumFolder">앨범 폴더 경로</param>
        /// <param name="searchKey">검색 키 (BMS 파일명 또는 Track ID)</param>
        /// <returns>파싱된 곡 정보</returns>
        public static TrackInfo ParseTrackInfo(string albumFolder, string searchKey)
        {
            var trackInfo = new TrackInfo();

            try
            {
                if (string.IsNullOrEmpty(albumFolder) || !Directory.Exists(albumFolder))
                {
                    MelonLogger.Warning($"[TrackInfoParser] 앨범 폴더가 존재하지 않습니다: {albumFolder}");
                    return trackInfo;
                }

                // txt 파일 찾기
                string targetFile = FindTrackInfoFile(albumFolder, searchKey);
                if (string.IsNullOrEmpty(targetFile) || !File.Exists(targetFile))
                {
                    MelonLogger.Msg($"[TrackInfoParser] 곡 정보 파일을 찾을 수 없습니다: {searchKey}");
                    return trackInfo;
                }

                MelonLogger.Msg($"[TrackInfoParser] 곡 정보 파일 발견: {Path.GetFileName(targetFile)}");

                // 파일 내용 파싱
                ParseTrackInfoFile(targetFile, trackInfo);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[TrackInfoParser] 곡 정보 파싱 중 오류: {ex.Message}");
            }

            return trackInfo;
        }

        /// <summary>
        /// 앨범 폴더에서 곡 정보 txt 파일을 찾습니다.
        /// </summary>
        private static string FindTrackInfoFile(string albumFolder, string searchKey)
        {
            try
            {
                // txt 파일 목록 가져오기
                var txtFiles = Directory.GetFiles(albumFolder, "*.txt", SearchOption.TopDirectoryOnly);
                if (txtFiles.Length == 0)
                {
                    return null;
                }
                Array.Sort(txtFiles, StringComparer.OrdinalIgnoreCase);

                // 1. {searchKey}.txt 파일 찾기
                if (!string.IsNullOrEmpty(searchKey))
                {
                    string trackIdFileName = $"{searchKey}.txt";
                    var exactMatch = txtFiles.FirstOrDefault(f => 
                        Path.GetFileName(f).Equals(trackIdFileName, StringComparison.OrdinalIgnoreCase));
                    if (exactMatch != null)
                    {
                        return exactMatch;
                    }
                }

                // 2. 기본 파일명 찾기 (trackinfo.txt, info.txt)
                foreach (var defaultFileName in TRACK_INFO_FILE_NAMES)
                {
                    var defaultFile = txtFiles.FirstOrDefault(f => 
                        Path.GetFileName(f).Equals(defaultFileName, StringComparison.OrdinalIgnoreCase));
                    if (defaultFile != null)
                    {
                        return defaultFile;
                    }
                }

                // 3. 첫 번째 txt 파일 사용
                return txtFiles[0];
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[TrackInfoParser] 파일 검색 중 오류: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// txt 파일 내용을 파싱하여 TrackInfo에 저장합니다.
        /// </summary>
        private static readonly string[] LineSeparators = { "\r\n", "\n", "\r" };

        private static string[] ReadLinesWithFallback(string filePath)
        {
            byte[] raw = SharedFile.ReadAllBytes(filePath);
            string text;
            if (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF)
                text = new UTF8Encoding(false, false).GetString(raw, 3, raw.Length - 3);
            else if (raw.Length >= 4 && raw[0] == 0xFF && raw[1] == 0xFE && raw[2] == 0x00 && raw[3] == 0x00)
                text = Encoding.UTF32.GetString(raw, 4, raw.Length - 4);
            else if (raw.Length >= 4 && raw[0] == 0x00 && raw[1] == 0x00 && raw[2] == 0xFE && raw[3] == 0xFF)
                text = new UTF32Encoding(true, false, false).GetString(raw, 4, raw.Length - 4);
            else if (raw.Length >= 2 && raw[0] == 0xFF && raw[1] == 0xFE)
                text = Encoding.Unicode.GetString(raw, 2, raw.Length - 2);
            else if (raw.Length >= 2 && raw[0] == 0xFE && raw[1] == 0xFF)
                text = Encoding.BigEndianUnicode.GetString(raw, 2, raw.Length - 2);
            else
                text = DecodeWithoutBom(raw);

            return text.Split(LineSeparators, StringSplitOptions.None);
        }

        private static string DecodeWithoutBom(byte[] raw)
        {
            try
            {
                return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(raw);
            }
            catch (DecoderFallbackException)
            {
                return LegacyTextDecoder.Decode(raw, preferJapanese: false) ?? Encoding.UTF8.GetString(raw);
            }
        }

        private static void ParseTrackInfoFile(string filePath, TrackInfo trackInfo)
        {
            try
            {
                foreach (string rawLine in ReadLinesWithFallback(filePath))
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line))
                        continue;

                    // 주석 라인 무시
                    if (line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith("//", StringComparison.Ordinal))
                        continue;

                    // 키:값 형식 파싱
                    int colonIndex = line.IndexOfAny(KeyValueSeparators);
                    if (colonIndex < 0)
                        continue;

                    string key = line.Substring(0, colonIndex).Trim();
                    string value = line.Substring(colonIndex + 1).Trim();

                    if (string.IsNullOrEmpty(value))
                        continue;

                    // 키 이름 매칭 및 값 설정 (부제/원곡 아티스트가 대표 제목/아티스트를 덮어쓰지 않도록 제외)
                    string keyLower = key.ToLowerInvariant();
                    bool isSubtitle = ContainsAny(keyLower, OtherTitleParts);
                    bool isOtherArtist = ContainsAny(keyLower, OtherArtistParts);

                    if (!isSubtitle && (ContainsAny(keyLower, TitleParts) || keyLower == "제목"))
                    {
                        trackInfo.Title = value;
                        MelonLogger.Msg($"[TrackInfoParser] 제목: {value}");
                    }
                    else if (!isOtherArtist && (ContainsAny(keyLower, ArtistParts) || keyLower == "작곡가"))
                    {
                        trackInfo.Artist = value;
                        MelonLogger.Msg($"[TrackInfoParser] 아티스트: {value}");
                    }
                    else if (ContainsAny(keyLower, DifficultyParts))
                    {
                        ParseDifficulties(value, trackInfo.Difficulties);
                        MelonLogger.Msg($"[TrackInfoParser] 난이도: [{string.Join(", ", trackInfo.Difficulties)}]");
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[TrackInfoParser] 파일 파싱 중 오류: {ex.Message}");
            }
        }

        private static bool ContainsAny(string key, string[] parts)
        {
            foreach (string part in parts)
            {
                if (key.IndexOf(part, StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        /// <summary>조각 안의 첫 숫자("Lv.9", "9+", 전각 포함). 숫자가 없거나 음수·범위 밖이면 false.</summary>
        private static bool TryReadLevel(string token, out int level)
        {
            level = 0;
            int i = 0;
            while (i < token.Length && DigitOf(token[i]) < 0)
                i++;
            if (i == token.Length || (i > 0 && (token[i - 1] == '-' || token[i - 1] == '－' || token[i - 1] == '−')))
                return false;

            long value = 0;
            for (; i < token.Length && DigitOf(token[i]) >= 0; i++)
            {
                value = value * 10 + DigitOf(token[i]);
                if (value > int.MaxValue)
                    return false;
            }
            level = (int)value;
            return true;
        }

        private static int DigitOf(char c)
        {
            if (c >= '0' && c <= '9')
                return c - '0';
            return c >= '０' && c <= '９' ? c - '０' : -1;
        }

        /// <summary>
        /// 난이도 문자열을 파싱하여 정수 리스트로 변환합니다.
        /// 예: "1,2,3" 또는 "1 2 3" 또는 "1, 2, 3"
        /// </summary>
        private static void ParseDifficulties(string value, List<int> difficulties)
        {
            try
            {
                difficulties.Clear();

                // 구분자가 있으면 칸마다 하나씩(읽지 못한 칸은 UnreadableLevel), 없으면 공백으로 나눈 숫자를 차례로 읽는다.
                // 전에는 읽지 못한 칸을 버려 "3, 6, 9+, 12"가 3/6/12/12로 앞으로 당겨졌다.
                bool hasSlots = value.IndexOfAny(DifficultySlotSeparators) >= 0;
                foreach (string slot in value.Split(hasSlots ? DifficultySlotSeparators : DifficultySpaces, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (string.IsNullOrWhiteSpace(slot))
                        continue; // 겹친 구분자·줄 끝 쉼표

                    int before = difficulties.Count;
                    foreach (string token in slot.Split(DifficultySpaces, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (TryReadLevel(token, out int level))
                            difficulties.Add(level);
                    }
                    if (hasSlots && difficulties.Count == before)
                        difficulties.Add(UnreadableLevel);
                }

                if (!difficulties.Exists(level => level >= 0))
                    difficulties.Clear(); // 이름만 적은 줄("난이도 : comet, nova")
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[TrackInfoParser] 난이도 파싱 실패: {ex.Message}");
            }
        }
    }
}
