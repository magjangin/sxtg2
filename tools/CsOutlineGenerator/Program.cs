using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CsOutlineGenerator
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("==================================================");
            Console.WriteLine(" Roslyn C# AI Outline Generator (Token Saver)");
            Console.WriteLine("==================================================");

            string currentDir = Directory.GetCurrentDirectory();
            string repoRoot = currentDir;
            if (!Directory.Exists(Path.Combine(repoRoot, "sxtg2")) && Directory.Exists(Path.Combine(repoRoot, "..", "sxtg2")))
            {
                repoRoot = Path.GetFullPath(Path.Combine(repoRoot, ".."));
            }

            string defaultInputDir = Path.Combine(repoRoot, "sxtg2");
            string defaultOutputDir = Path.Combine(repoRoot, "sxtg2-outline");

            string inputDir = args.Length > 0 ? Path.GetFullPath(args[0]) : defaultInputDir;
            string outputDir = args.Length > 1 ? Path.GetFullPath(args[1]) : defaultOutputDir;

            if (!Directory.Exists(inputDir))
            {
                WriteColored(ConsoleColor.Red, $"[ERROR] 입력 디렉터리를 찾을 수 없습니다: {inputDir}");
                return 1;
            }

            Console.WriteLine($"[INFO] 입력 경로: {inputDir}");
            Console.WriteLine($"[INFO] 출력 경로: {outputDir}");

            var csFiles = Directory.GetFiles(inputDir, "*.cs", SearchOption.AllDirectories);
            Console.WriteLine($"[INFO] 대상 C# 소스 파일: {csFiles.Length}개 발견");

            if (csFiles.Length == 0)
            {
                Console.WriteLine("[WARN] 변환할 .cs 파일이 없습니다.");
                return 0;
            }

            if (IsOrHolds(outputDir, inputDir) || IsOrHolds(outputDir, currentDir))
            {
                // 출력 폴더는 통째로 지우고 다시 만든다. 원본이나 작업 폴더를 지울 자리면 시작하지 않는다.
                WriteColored(ConsoleColor.Red, $"[ERROR] 원본이나 현재 폴더를 지우게 되는 출력 경로입니다: {outputDir}");
                return 1;
            }

            if (Directory.Exists(outputDir))
            {
                try { Directory.Delete(outputDir, recursive: true); }
                catch { /* 지우지 못하면 그 위에 덮어쓴다 */ }
            }
            Directory.CreateDirectory(outputDir);

            Console.WriteLine("[INFO] Roslyn 기반 AST 아웃라인 변환 시작...");
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var failures = new ConcurrentBag<string>();
            var sizes = new ConcurrentBag<(long Original, long Outline)>();
            Parallel.ForEach(csFiles, file =>
            {
                try { sizes.Add(WriteOutline(file, Path.Combine(outputDir, Path.GetRelativePath(inputDir, file)))); }
                catch (Exception ex) { failures.Add($"{Path.GetFileName(file)}: {ex.Message}"); }
            });

            PrintSummary(sizes.ToArray(), csFiles.Length, stopwatch.Elapsed, outputDir);
            if (failures.IsEmpty)
                return 0;

            WriteColored(ConsoleColor.Yellow, $"[WARN] 처리 중 오류가 발생한 파일 ({failures.Count}개):\n" + string.Join("\n", failures.Take(10).Select(e => "  - " + e)));
            return 1;
        }

        private static bool IsOrHolds(string folder, string target)
        {
            string outer = Path.TrimEndingDirectorySeparator(folder);
            if (!outer.EndsWith(Path.DirectorySeparatorChar))
                outer += Path.DirectorySeparatorChar;
            string inner = Path.TrimEndingDirectorySeparator(target);
            if (!inner.EndsWith(Path.DirectorySeparatorChar))
                inner += Path.DirectorySeparatorChar;
            return inner.StartsWith(outer, StringComparison.OrdinalIgnoreCase);
        }

        private static (long Original, long Outline) WriteOutline(string source, string target)
        {
            string code = File.ReadAllText(source, Encoding.UTF8);
            var root = CSharpSyntaxTree.ParseText(code, new CSharpParseOptions(LanguageVersion.Latest)).GetCompilationUnitRoot();
            string outline = new OutlineSyntaxRewriter().Visit(root).NormalizeWhitespace().ToFullString();

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, outline, Encoding.UTF8);
            return (Encoding.UTF8.GetByteCount(code), Encoding.UTF8.GetByteCount(outline));
        }

        private static void PrintSummary((long Original, long Outline)[] sizes, int total, TimeSpan elapsed, string outputDir)
        {
            static string Size(long bytes) => $"{bytes:N0} bytes ({bytes / 1024.0 / 1024.0:F2} MB)";
            long original = sizes.Sum(s => s.Original), outline = sizes.Sum(s => s.Outline);
            double reduction = original > 0 ? (1.0 - (double)outline / original) * 100.0 : 0.0;
            bool complete = sizes.Length == total;

            Console.WriteLine();
            Console.WriteLine("==================================================");
            WriteColored(complete ? ConsoleColor.Green : ConsoleColor.Yellow, complete ? " [SUCCESS] AI 아웃라인 생성 완료!" : " [WARN] 일부 파일을 변환하지 못했습니다.");
            Console.WriteLine($" - 처리 파일: {sizes.Length} / {total}개 성공");
            Console.WriteLine($" - 소요 시간: {elapsed.TotalMilliseconds:F0} ms ({elapsed.TotalSeconds:F2}초)");
            Console.WriteLine($" - 원본 총 크기: {Size(original)}");
            Console.WriteLine($" - 아웃라인 크기: {Size(outline)}");
            WriteColored(ConsoleColor.Cyan, $" - 토큰/용량 절감율: {reduction:F1}% 감소 (토큰 대폭 절약)");
            Console.WriteLine($" - 저장 위치: {outputDir}");
            Console.WriteLine("==================================================");
        }

        private static void WriteColored(ConsoleColor color, string text)
        {
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ResetColor();
        }
    }

    /// <summary>
    /// Roslyn 구문 트리를 순회하며 메서드/생성자/프로퍼티의 내부 구현 바디를 제거하고
    /// 클래스/인터페이스/필드/프로퍼티/메서드의 시그니처만 남기는 리라이터.
    /// </summary>
    internal sealed class OutlineSyntaxRewriter : CSharpSyntaxRewriter
    {
        private static readonly SyntaxToken Semicolon = SyntaxFactory.Token(SyntaxKind.SemicolonToken);

        // 메서드: 구현 바디({ ... }) 및 화살표 식(=> expr) 제거 후 세미콜론 부여
        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var stripped = node
                .WithBody(null)
                .WithExpressionBody(null)
                .WithSemicolonToken(Semicolon);

            return base.VisitMethodDeclaration(stripped);
        }

        // 생성자: 바디 제거 후 세미콜론 부여 (베이스 생성자 호출 : base(...) 등은 시그니처로 보존)
        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var stripped = node
                .WithBody(null)
                .WithExpressionBody(null)
                .WithSemicolonToken(Semicolon);

            return base.VisitConstructorDeclaration(stripped);
        }

        // 소멸자/파이널라이저: 바디 제거
        public override SyntaxNode? VisitDestructorDeclaration(DestructorDeclarationSyntax node)
        {
            var stripped = node
                .WithBody(null)
                .WithExpressionBody(null)
                .WithSemicolonToken(Semicolon);

            return base.VisitDestructorDeclaration(stripped);
        }

        // 프로퍼티: 식 바디 제거 및 게터/세터 바디 제거
        public override SyntaxNode? VisitPropertyDeclaration(PropertyDeclarationSyntax node)
        {
            // 화살표 식 프로퍼티 (public int X => _x;) -> public int X { get; }
            if (node.ExpressionBody != null)
            {
                var getter = SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                    .WithSemicolonToken(Semicolon);

                var accessorList = SyntaxFactory.AccessorList(SyntaxFactory.SingletonList(getter));

                var rewritten = node
                    .WithExpressionBody(null)
                    .WithSemicolonToken(default)
                    .WithAccessorList(accessorList);

                return base.VisitPropertyDeclaration(rewritten);
            }

            // 블록 접근자 (get { ... } set { ... }) -> get; set;
            if (node.AccessorList != null)
            {
                var accessors = node.AccessorList.Accessors.Select(a =>
                    a.WithBody(null)
                     .WithExpressionBody(null)
                     .WithSemicolonToken(Semicolon)
                );

                var rewritten = node.WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.List(accessors)));
                return base.VisitPropertyDeclaration(rewritten);
            }

            return base.VisitPropertyDeclaration(node);
        }

        // 인덱서: 프로퍼티와 동일하게 바디 제거
        public override SyntaxNode? VisitIndexerDeclaration(IndexerDeclarationSyntax node)
        {
            if (node.ExpressionBody != null)
            {
                var getter = SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                    .WithSemicolonToken(Semicolon);

                var rewritten = node
                    .WithExpressionBody(null)
                    .WithSemicolonToken(default)
                    .WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.SingletonList(getter)));

                return base.VisitIndexerDeclaration(rewritten);
            }

            if (node.AccessorList != null)
            {
                var accessors = node.AccessorList.Accessors.Select(a =>
                    a.WithBody(null)
                     .WithExpressionBody(null)
                     .WithSemicolonToken(Semicolon)
                );

                var rewritten = node.WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.List(accessors)));
                return base.VisitIndexerDeclaration(rewritten);
            }

            return base.VisitIndexerDeclaration(node);
        }

        // 커스텀 이벤트 바디(add { } remove { }) 제거
        public override SyntaxNode? VisitEventDeclaration(EventDeclarationSyntax node)
        {
            if (node.AccessorList != null)
            {
                var accessors = node.AccessorList.Accessors.Select(a =>
                    a.WithBody(null)
                     .WithExpressionBody(null)
                     .WithSemicolonToken(Semicolon)
                );

                var rewritten = node.WithAccessorList(SyntaxFactory.AccessorList(SyntaxFactory.List(accessors)));
                return base.VisitEventDeclaration(rewritten);
            }

            return base.VisitEventDeclaration(node);
        }

        // 연산자 오버로딩: 바디 제거
        public override SyntaxNode? VisitOperatorDeclaration(OperatorDeclarationSyntax node)
        {
            var stripped = node
                .WithBody(null)
                .WithExpressionBody(null)
                .WithSemicolonToken(Semicolon);

            return base.VisitOperatorDeclaration(stripped);
        }

        // 형변환 연산자: 바디 제거
        public override SyntaxNode? VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node)
        {
            var stripped = node
                .WithBody(null)
                .WithExpressionBody(null)
                .WithSemicolonToken(Semicolon);

            return base.VisitConversionOperatorDeclaration(stripped);
        }

        // 디컴파일 시 생성된 불필요한 컴파일러 전용 어트리뷰트 정리 (토큰 절약)
        public override SyntaxNode? VisitAttributeList(AttributeListSyntax node)
        {
            var filteredAttributes = node.Attributes.Where(attr =>
            {
                string name = attr.Name.ToString();
                return !name.Contains("CompilerGenerated") &&
                       !name.Contains("NullableContext") &&
                       !name.Contains("Nullable") &&
                       !name.Contains("DebuggerHidden") &&
                       !name.Contains("Embedded");
            }).ToList();

            if (filteredAttributes.Count == 0)
                return null; // 어트리뷰트 리스트 전체 제거

            return node.WithAttributes(SyntaxFactory.SeparatedList(filteredAttributes));
        }
    }
}
