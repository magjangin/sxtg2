using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using sxtg2.Loaders;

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

    /// <summary>
    /// config.txt의 글자를 읽는다. BOM이 없고 UTF-8도 아니면 메모장 ANSI(CP949)로 저장한 것으로 본다. 전에는 그런 파일도 UTF-8로 읽어
    /// "켜짐" 같은 낱말이 기본값이 되고, 게임에서 노트 스킨을 바꾸면 깨진 글자가 그대로 저장돼 한국어 주석이 모두 사라졌다.
    /// <para>encoding은 고쳐 쓸 때 쓴다. 게임 Mono에는 CP949로 쓰는 방법이 없으므로 옛 인코딩 파일은 UTF-8(BOM)로 바꿔 저장한다.</para>
    /// </summary>
    public static class ConfigFileText
    {
        // 값은 고쳐 쓸 때도 쓰므로 모두 BOM을 붙이는 인코딩이다. UTF-16 LE의 표식은 UTF-32 LE 표식의 앞부분이라 UTF-32를 먼저 본다.
        private static readonly KeyValuePair<byte[], Encoding>[] ByteOrderMarks =
        {
            new KeyValuePair<byte[], Encoding>(new byte[] { 0xEF, 0xBB, 0xBF }, new UTF8Encoding(true)),
            new KeyValuePair<byte[], Encoding>(new byte[] { 0xFF, 0xFE, 0x00, 0x00 }, new UTF32Encoding(false, true)),
            new KeyValuePair<byte[], Encoding>(new byte[] { 0x00, 0x00, 0xFE, 0xFF }, new UTF32Encoding(true, true)),
            new KeyValuePair<byte[], Encoding>(new byte[] { 0xFF, 0xFE }, new UnicodeEncoding(false, true)),
            new KeyValuePair<byte[], Encoding>(new byte[] { 0xFE, 0xFF }, new UnicodeEncoding(true, true)),
        };

        private static bool StartsWith(byte[] raw, byte[] mark)
        {
            if (raw.Length < mark.Length)
                return false;
            for (int i = 0; i < mark.Length; i++)
            {
                if (raw[i] != mark[i])
                    return false;
            }
            return true;
        }

        public static string Decode(byte[] raw, out Encoding encoding)
        {
            if (raw == null || raw.Length == 0)
            {
                encoding = new UTF8Encoding(false);
                return string.Empty;
            }
            foreach (var bom in ByteOrderMarks)
            {
                if (!StartsWith(raw, bom.Key))
                    continue;
                encoding = bom.Value;
                return encoding.GetString(raw, bom.Key.Length, raw.Length - bom.Key.Length);
            }
            encoding = new UTF8Encoding(false);
            try
            {
                return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(raw);
            }
            catch (DecoderFallbackException)
            {
                string legacy = LegacyTextDecoder.Decode(raw, preferJapanese: false);
                if (legacy == null)
                    return encoding.GetString(raw);
                encoding = new UTF8Encoding(true);
                return legacy;
            }
        }
    }

    /// <summary>
    /// 곡 파일(채보·이미지·info.txt)을 읽는다. File.ReadAllBytes는 쓰기 공유를 허용하지 않아, 편집기나 변환기가 파일을 열어 둔 동안
    /// 곡을 고르면 "다른 프로세스에서 사용 중"으로 실패했다. 설정 파일에는 쓰지 말 것: 저장하는 중에 반쯤 읽으면 값이 기본값으로 돌아간다.
    /// </summary>
    public static class SharedFile
    {
        private static readonly HashSet<string> ReservedDeviceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        private static readonly char[] PathSeparators = { '/', '\\' };

        /// <summary>Windows 예약 장치 이름(CON, NUL, COM1~9, LPT1~9 등, 확장자 포함)인지 확인한다.</summary>
        internal static bool IsReservedDeviceName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return false;

            int slash = fileName.LastIndexOfAny(PathSeparators);
            string baseName = slash >= 0 ? fileName.Substring(slash + 1) : fileName;
            if (string.IsNullOrEmpty(baseName))
                return false;

            string trimmed = baseName.TrimEnd(' ', '.');
            int dot = trimmed.IndexOf('.');
            string stem = (dot >= 0 ? trimmed.Substring(0, dot) : trimmed).TrimEnd(' ');
            return ReservedDeviceNames.Contains(stem);
        }

        /// <summary>
        /// 폴더 바로 아래에서 이름 규칙에 맞는 파일을 이름순으로 돌려준다. macOS가 USB·네트워크 폴더에 남기는 부속 파일(<c>._이름</c>)과
        /// Windows 예약 장치 이름(CON/NUL 등)은 뺀다: 확장자가 진짜와 같고 이름순 맨 앞이라, <c>._chart.bms</c>가 진짜 채보 대신 골라져 노트 없는 곡이 됐다.
        /// </summary>
        public static string[] ListSongFiles(string folder, string pattern)
        {
            string[] files = Array.FindAll(
                Directory.GetFiles(folder, pattern, SearchOption.TopDirectoryOnly),
                path =>
                {
                    string name = Path.GetFileName(path);
                    return !name.StartsWith("._", StringComparison.Ordinal) && !IsReservedDeviceName(name);
                });
            Array.Sort(files, (left, right) =>
                string.Compare(Compose(left), Compose(right), StringComparison.OrdinalIgnoreCase));
            return files;
        }

        public static byte[] ReadAllBytes(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var buffer = new MemoryStream((int)Math.Min(stream.Length, int.MaxValue)))
            {
                stream.CopyTo(buffer);
                if (buffer.Length == 0)
                    return Array.Empty<byte>();
                return buffer.Length == buffer.Capacity ? buffer.GetBuffer() : buffer.ToArray();
            }
        }

        /// <summary>
        /// 맥에서 만든 파일·폴더 이름의 풀어 쓴 한글(자모 분리)을 합친다. 합치지 않으면 "제목" 같은 이름표를 못 알아보고 화면 글자도 깨진다.
        /// 게임 Mono의 Normalize는 정상 동작한다(IL2CPP 게임의 .NET에서는 동작하지 않으므로 그쪽에 옮기지 말 것).
        /// </summary>
        public static string Compose(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            try
            {
                return text.Normalize(NormalizationForm.FormC);
            }
            catch (ArgumentException)
            {
                return text;
            }
        }

        /// <summary>BOM이 있으면 그 인코딩, 없으면 UTF-8(File.ReadAllText와 같음).</summary>
        public static string ReadAllText(string path)
        {
            using (var reader = new StreamReader(new MemoryStream(ReadAllBytes(path)), Encoding.UTF8))
                return reader.ReadToEnd();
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
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("파일 경로가 비어 있습니다.", nameof(path));
            if (encoding == null)
                throw new ArgumentNullException(nameof(encoding));

            string fullPath = Path.GetFullPath(path);
            string parentDir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(parentDir))
                Directory.CreateDirectory(parentDir);

            string tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool moved = false;
            try
            {
                WriteTempFile(tempPath, contents, encoding);
                ReplaceOrMoveTemp(tempPath, fullPath);
                moved = true;
            }
            finally
            {
                if (!moved)
                    TryDeleteTemp(tempPath);
            }
        }

        private static void WriteTempFile(string tempPath, string contents, Encoding encoding)
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, encoding))
            {
                writer.Write(contents);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
        }

        private static void ReplaceOrMoveTemp(string tempPath, string fullPath)
        {
            if (File.Exists(fullPath))
            {
                try
                {
                    File.Replace(tempPath, fullPath, null);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                }
                catch (IOException)
                {
                    // File.Replace가 안 되는 파일 시스템(일부 네트워크 드라이브 등)은 지우고 옮긴다.
                }

                File.Delete(fullPath);
            }

            File.Move(tempPath, fullPath);
        }

        private static void TryDeleteTemp(string tempPath)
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
