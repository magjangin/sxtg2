using sxtg2.Features;
using sxtg2.Helpers;
using sxtg2.Loaders;

namespace sxtg2.LogicTests;

internal static partial class Program
{
    private static void AtomicFile_WriteAllText_CreatesAndReplacesWithoutLeavingTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_{Guid.NewGuid():N}.txt");
        try
        {
            AtomicFile.WriteAllText(path, "first", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "first", "최초 원자적 저장 내용이 다릅니다.");
            Assert.True(!File.Exists(path + ".tmp"), "최초 저장 후 .tmp 파일이 남아 있습니다.");

            AtomicFile.WriteAllText(path, "second", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "second", "덮어쓰기 원자적 저장 내용이 다릅니다.");
            Assert.True(!File.Exists(path + ".tmp"), "덮어쓰기 후 .tmp 파일이 남아 있습니다.");
        }
        finally
        {
            TryDelete(path);
            TryDelete(path + ".tmp");
        }
    }

    private static void SharedFile_IsReservedDeviceName_DetectsWindowsReservedNames()
    {
        foreach (string reserved in new[] { "CON", "con.bms", "PRN.txt", "AUX", "NUL.png", "COM1.ogg", "com9", "LPT1.wav", "lpt9.mp4", "aux .txt", "con..bms" })
            Assert.True(SharedFile.IsReservedDeviceName(reserved), $"예약 장치 이름을 놓침: '{reserved}'");

        foreach (string normal in new[] { "", null, "CONCEPT.bms", "null.txt", "com10.txt", "lpt0.bms", "trackinfo.txt", "._chart.bms" })
            Assert.True(!SharedFile.IsReservedDeviceName(normal), $"정상 파일 이름을 예약 이름으로 오인: '{normal}'");
    }

    private static void AtomicFile_WriteAllText_CreatesParentDirectoryAndLeavesNoTempFiles()
    {
        string root = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_dir_{Guid.NewGuid():N}");
        string target = Path.Combine(root, "nested", "config.txt");
        try
        {
            AtomicFile.WriteAllText(target, "one", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(target, "two", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(target) == "two", "원자적 덮어쓰기 결과가 다릅니다.");
            string[] leftovers = Directory.GetFiles(Path.GetDirectoryName(target)!, "*.tmp");
            Assert.True(leftovers.Length == 0, $"임시 파일이 남았습니다: {string.Join(", ", leftovers)}");
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private static void SharedFile_IsReservedDeviceName_HandlesSubdirectoryPaths()
    {
        Assert.True(SharedFile.IsReservedDeviceName(@"sub\CON.txt"), @"sub\CON.txt 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName("sub/NUL.bms"), "sub/NUL.bms 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName(@"dir\aux.tar.gz"), "다중 확장자 aux 예약명 감지 실패");
        Assert.True(SharedFile.IsReservedDeviceName("COM9 .bms"), "끝 공백 COM9 예약명 감지 실패");
        Assert.True(!SharedFile.IsReservedDeviceName(@"sub\con_song.bms"), "일반 파일명 con_song 오탐");
        Assert.True(!SharedFile.IsReservedDeviceName("sub/"), "빈 파일명 오탐");
    }

    private static void SharedFile_ReadAllBytes_HandlesEmptyFile()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"sxtg2_empty_{Guid.NewGuid():N}.bin");
        try
        {
            File.WriteAllBytes(tempPath, Array.Empty<byte>());
            byte[] read = SharedFile.ReadAllBytes(tempPath);
            Assert.True(read.Length == 0, $"빈 파일 길이 0 기대, 실제 {read.Length}");
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private static void AtomicFile_WriteAllText_RejectsEmptyPathAndHandlesRelativeOverwrite()
    {
        bool threw = false;
        try
        {
            AtomicFile.WriteAllText("", "x", System.Text.Encoding.UTF8);
        }
        catch (ArgumentException)
        {
            threw = true;
        }
        Assert.True(threw, "빈 경로에 ArgumentException이 발생해야 합니다.");

        string oldCwd = Environment.CurrentDirectory;
        string tempDir = Path.Combine(Path.GetTempPath(), $"sxtg2_atomic_rel_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            Environment.CurrentDirectory = tempDir;
            AtomicFile.WriteAllText("config.txt", "first=1", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText("config.txt", "second=한글", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText("config.txt", System.Text.Encoding.UTF8) == "second=한글", "상대 경로 덮어쓰기 실패");
            Assert.True(Directory.GetFiles(tempDir, "*.tmp").Length == 0, "임시 파일이 남았습니다.");
        }
        finally
        {
            Environment.CurrentDirectory = oldCwd;
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static void AtomicFile_WriteAllText_RejectsNullEncoding()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_nullenc_{Guid.NewGuid():N}.txt");
        bool threw = false;
        try
        {
            AtomicFile.WriteAllText(path, "data", null!);
        }
        catch (ArgumentNullException)
        {
            threw = true;
        }
        Assert.True(threw, "null 인코딩은 ArgumentNullException을 던져야 합니다.");
        Assert.True(!File.Exists(path), "예외 시 대상 파일이 생성되면 안 됩니다.");
    }

    private static void AtomicFile_WriteAllText_OverwritesMultipleTimesCleanly()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sxtg2_multi_{Guid.NewGuid():N}.txt");
        try
        {
            AtomicFile.WriteAllText(path, "v1", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(path, "v2-longer", System.Text.Encoding.UTF8);
            AtomicFile.WriteAllText(path, "v3", System.Text.Encoding.UTF8);
            Assert.True(File.ReadAllText(path) == "v3", "연속 덮어쓰기 결과가 일치해야 합니다.");
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void SharedFile_ListSongFiles_SortsNormalizedAndFiltersMacSidecar()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"sxtg2_list_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            string nfdA = "\u1100\u1161.bms"; // 가.bms (NFD)
            string nfcB = "나.bms";
            File.WriteAllText(Path.Combine(dir, nfcB), "#BPM 120\n");
            File.WriteAllText(Path.Combine(dir, nfdA), "#BPM 120\n");
            File.WriteAllText(Path.Combine(dir, "._hidden.bms"), "#BPM 120\n");

            string[] names = Array.ConvertAll(SharedFile.ListSongFiles(dir, "*.bms"), f => SharedFile.Compose(Path.GetFileName(f)));
            Assert.True(names.Length == 2 && names[0] == "가.bms" && names[1] == "나.bms",
                $"정규화 정렬/부속 필터 실패: {string.Join("|", names)}");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
