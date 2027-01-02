using System.Reflection;

namespace sxtg2.LogicTests;

/// <summary>이 클래스에 나뉘어 있는 <c>private static void 이름_설명()</c> 메서드를 모두 시험으로 돌립니다. 따로 등록할 목록은 없습니다.</summary>
internal static partial class Program
{
    private static int Main()
    {
        var tests = typeof(Program).GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0 && m.Name.Contains('_') && !m.Name.Contains('<'))
            .OrderBy(m => m.Name, StringComparer.Ordinal)
            .ToArray();
        var failed = new List<string>();

        foreach (var test in tests)
        {
            try
            {
                test.CreateDelegate<Action>()();
                Console.WriteLine($"[PASS] {test.Name}");
            }
            catch (Exception ex)
            {
                failed.Add($"{test.Name}: {ex.Message}");
                Console.WriteLine($"[FAIL] {test.Name}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"총 {tests.Length}개 테스트, 실패 {failed.Count}개");
        foreach (var f in failed)
            Console.WriteLine($" - {f}");
        return failed.Count > 0 || tests.Length == 0 ? 1 : 0;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LogicTests] 임시 BMS 삭제 건너뜀: {ex.Message}");
        }
    }
}

internal static class Assert
{
    public static void True(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    public static void NotNull(object value, string message)
    {
        if (value is null)
        {
            throw new InvalidOperationException(message);
        }
    }
}
