using System;
using System.IO;
using System.Text;

namespace sxtg2.Helpers
{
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
