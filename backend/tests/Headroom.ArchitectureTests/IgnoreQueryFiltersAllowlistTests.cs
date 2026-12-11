// SECURITY-CRITICAL: requires independent review
// IgnoreQueryFilters() bypasses per-user isolation (BLU-002 §1.1, BLU-003 §4.4). Every call site in backend/src
// must be listed here with a reason; the list starts empty. Adding an entry needs Architect approval.
using System.Text.RegularExpressions;

namespace Headroom.ArchitectureTests;

/// <summary>Source scan for <c>IgnoreQueryFilters</c> against an explicit allowlist.</summary>
public sealed partial class IgnoreQueryFiltersAllowlistTests
{
    /// <summary>Approved call sites: backend/src-relative path (forward slashes) to the approved call count.</summary>
    private static readonly Dictionary<string, int> Allowlist = new(StringComparer.Ordinal)
    {
    };

    /// <summary>Only allowlisted files call IgnoreQueryFilters, each no more often than approved.</summary>
    [Fact]
    public void OnlyAllowlistedFilesBypassQueryFilters()
    {
        var sourceRoot = SourceRoot();
        var found = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(f => !IsBuildOutput(f))
            .Select(f => (Path: Path.GetRelativePath(sourceRoot, f).Replace('\\', '/'), Count: CountCalls(File.ReadAllText(f))))
            .Where(f => f.Count > 0)
            .ToList();

        var violations = found
            .Where(f => !Allowlist.TryGetValue(f.Path, out var approved) || f.Count > approved)
            .Select(f => $"{f.Path} ({f.Count})")
            .ToList();
        violations.ShouldBeEmpty("IgnoreQueryFilters() outside the allowlist");
    }

    /// <summary>Scanner self-test: detects calls in any form, ignores mentions in comments.</summary>
    /// <param name="source">Source text.</param>
    /// <param name="expected">Expected call count.</param>
    [Theory]
    [InlineData("db.Accounts.IgnoreQueryFilters().ToList();", 1)]
    [InlineData("db.Accounts\n    .IgnoreQueryFilters ()\n    .Where(x => true);", 1)]
    [InlineData("q.IgnoreQueryFilters([\"user\"]); q.IgnoreQueryFilters();", 2)]
    [InlineData("EntityFrameworkQueryableExtensions.IgnoreQueryFilters(query);", 1)]
    [InlineData("// avoids IgnoreQueryFilters() in job code", 0)]
    [InlineData("/* IgnoreQueryFilters() */ var x = 1;", 0)]
    [InlineData("var name = \"IgnoreQueryFilters\";", 0)]
    public void ScannerFindsCallsButNotComments(string source, int expected) =>
        CountCalls(source).ShouldBe(expected);

    private static int CountCalls(string source)
    {
        var code = CommentsAndStrings().Replace(source, " ");
        return CallPattern().Count(code);
    }

    private static bool IsBuildOutput(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
        || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    // Walks up from the test output directory ([CallerFilePath] is "/_/..." under ContinuousIntegrationBuild).
    private static string SourceRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "backend", "Headroom.sln")))
            {
                return Path.Combine(dir.FullName, "backend", "src");
            }
        }

        throw new DirectoryNotFoundException("backend/Headroom.sln not found above the test output directory.");
    }

    [GeneratedRegex(@"\bIgnoreQueryFilters\s*\(")]
    private static partial Regex CallPattern();

    // Line comments, block comments, and string literals (regular and verbatim).
    [GeneratedRegex(@"//[^\n]*|/\*.*?\*/|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\n])*""", RegexOptions.Singleline)]
    private static partial Regex CommentsAndStrings();
}
