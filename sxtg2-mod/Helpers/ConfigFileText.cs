using System;
using System.Collections.Generic;
using System.Text;
using sxtg2.Loaders;

namespace sxtg2.Helpers
{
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
}
