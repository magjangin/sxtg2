using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace sxtg2.Helpers
{
    /// <summary>
    /// Unity·MelonLoader에 의존하지 않는 설정/파일 도우미. 로직 테스트(sxtg2.LogicTests)가 이 파일을 그대로 링크해 검사한다.
    /// </summary>
    public static class ConfigValueParser
    {
        public static bool ParseFlexibleBool(string val, bool defaultValue)
        {
            if (string.IsNullOrEmpty(val))
                return defaultValue;

            var s = val.Trim().ToLowerInvariant();

            if (s == "1" || s == "true" || s == "t" || s == "on" || s == "켜짐" || s == "사용" || s == "활성화" || s == "enable" || s == "enabled" || s == "yes" || s == "y" || s == "트루" || s == "참" || s == "켜기")
                return true;

            if (s == "0" || s == "false" || s == "f" || s == "off" || s == "꺼짐" || s == "미사용" || s == "비활성화" || s == "disable" || s == "disabled" || s == "no" || s == "n" || s == "폴스" || s == "거짓" || s == "끄기")
                return false;

            return defaultValue;
        }

        public static bool TryParseShapeSetting(string val, bool allowFollow, out int shape)
        {
            shape = 0;
            if (string.IsNullOrEmpty(val))
                return false;

            var s = val.Trim().ToLowerInvariant();

            if (s == "0" || s == "rect" || s == "rectangle" || s == "square" || s == "사각" || s == "사각형" || s == "false" || s == "off")
            {
                shape = 0;
                return true;
            }

            if (s == "1" || s == "capsule" || s == "pill" || s == "알약" || s == "캡슐" || s == "true" || s == "on")
            {
                shape = 1;
                return true;
            }

            if (s == "2" || s == "triangle" || s == "diamond" || s == "삼각" || s == "삼각형" || s == "다이아몬드")
            {
                shape = 2;
                return true;
            }

            if (allowFollow && (s == "-1" || s == "same" || s == "default" || s == "기본" || s == "추종"))
            {
                shape = -1;
                return true;
            }

            int min = allowFollow ? -1 : 0;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedInt) && parsedInt >= min && parsedInt <= 2)
            {
                shape = parsedInt;
                return true;
            }

            return false;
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

            string normalized = fullPath.Replace('\\', '/');
            // Windows 확장 길이 경로 접두사(\\?\UNC\server\share..., \\?\C:\...)는 호스트가 '?'로 해석되지 않도록 벗긴다.
            if (normalized.StartsWith("//?/UNC/", StringComparison.OrdinalIgnoreCase))
                normalized = "//" + normalized.Substring(8);
            else if (normalized.StartsWith("//?/", StringComparison.Ordinal))
                normalized = normalized.Substring(4);
            var builder = new StringBuilder("file://", normalized.Length + 16);
            int restStart;
            if (normalized.StartsWith("//", StringComparison.Ordinal))
            {
                int hostEnd = normalized.IndexOf('/', 2);
                if (hostEnd < 0)
                    hostEnd = normalized.Length;

                builder.Append(normalized, 2, hostEnd - 2);
                restStart = hostEnd;
            }
            else if (normalized.Length >= 2 && normalized[1] == ':' &&
                     ((normalized[0] >= 'A' && normalized[0] <= 'Z') || (normalized[0] >= 'a' && normalized[0] <= 'z')))
            {
                builder.Append('/').Append(normalized, 0, 2);
                restStart = 2;
            }
            else
            {
                restStart = 0;
            }

            int pos = restStart;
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

            return builder.ToString();
        }

        public static bool IsPlaySceneName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return false;

            string s = sceneName.ToLowerInvariant();
            return !s.Contains("loading") && (s.Contains("play") || s.Contains("rhythm") || s.Contains("game"));
        }
    }

    /// <summary>
    /// 설정 파일을 반쯤 쓴 상태로 남기지 않도록 임시 파일에 다 쓴 뒤 바꿔치기한다.
    /// 게임이 저장 도중 꺼지거나 디스크가 가득 차도 원래 config.txt는 그대로 남는다.
    /// </summary>
    public static class AtomicFile
    {
        public static void WriteAllText(string path, string contents, Encoding encoding)
        {
            string tempPath = path + ".tmp";
            bool moved = false;
            try
            {
                File.WriteAllText(tempPath, contents, encoding);

                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tempPath, path, null);
                        moved = true;
                        return;
                    }
                    catch (PlatformNotSupportedException)
                    {
                    }
                    catch (IOException)
                    {
                        // File.Replace가 안 되는 파일 시스템(일부 네트워크 드라이브 등)은 지우고 옮긴다.
                    }

                    File.Delete(path);
                }

                File.Move(tempPath, path);
                moved = true;
            }
            finally
            {
                if (!moved)
                {
                    try
                    {
                        if (File.Exists(tempPath))
                            File.Delete(tempPath);
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
