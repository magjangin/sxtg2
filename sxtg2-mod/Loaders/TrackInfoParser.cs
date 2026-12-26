using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MelonLoader;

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
        private static readonly char[] DifficultySeparators = { ',', ' ', '\t' };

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
            byte[] raw = File.ReadAllBytes(filePath);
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
                foreach (int codePage in new[] { 949, 932 })
                {
                    try
                    {
                        var enc = Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                        return enc.GetString(raw);
                    }
                    catch
                    {
                    }
                }
                return Encoding.UTF8.GetString(raw);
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
                    int colonIndex = line.IndexOf(':');
                    if (colonIndex < 0)
                        continue;

                    string key = line.Substring(0, colonIndex).Trim();
                    string value = line.Substring(colonIndex + 1).Trim();

                    if (string.IsNullOrEmpty(value))
                        continue;

                    // 키 이름 매칭 및 값 설정 (부제/원곡 아티스트가 대표 제목/아티스트를 덮어쓰지 않도록 제외)
                    string keyLower = key.ToLowerInvariant();
                    bool isSubtitle = keyLower.Contains("subtitle") || keyLower.Contains("sub title") || keyLower.Contains("sub-title") || keyLower.Contains("부제");
                    bool isOtherArtist = keyLower.Contains("original") || keyLower.Contains("sub artist") || keyLower.Contains("sub-artist") || keyLower.Contains("artist url") || keyLower.Contains("url");

                    if (!isSubtitle && (keyLower.Contains("곡 제목") || keyLower.Contains("title") || keyLower == "제목"))
                    {
                        trackInfo.Title = value;
                        MelonLogger.Msg($"[TrackInfoParser] 제목: {value}");
                    }
                    else if (!isOtherArtist && (keyLower.Contains("아티스트") || keyLower.Contains("artist") || keyLower == "작곡가"))
                    {
                        trackInfo.Artist = value;
                        MelonLogger.Msg($"[TrackInfoParser] 아티스트: {value}");
                    }
                    else if (keyLower.Contains("난이도") || keyLower.Contains("difficulty") || keyLower.Contains("level"))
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

        /// <summary>
        /// 난이도 문자열을 파싱하여 정수 리스트로 변환합니다.
        /// 예: "1,2,3" 또는 "1 2 3" 또는 "1, 2, 3"
        /// </summary>
        private static void ParseDifficulties(string value, List<int> difficulties)
        {
            try
            {
                difficulties.Clear();

                // 쉼표 또는 공백으로 분리
                var parts = value.Split(DifficultySeparators, StringSplitOptions.RemoveEmptyEntries);
                
                foreach (var part in parts)
                {
                    string trimmed = part.Trim();
                    if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int difficulty) && difficulty >= 0)
                    {
                        difficulties.Add(difficulty);
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[TrackInfoParser] 난이도 파싱 실패: {ex.Message}");
            }
        }
    }
}
