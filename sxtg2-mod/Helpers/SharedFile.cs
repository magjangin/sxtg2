using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace sxtg2.Helpers
{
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
}
