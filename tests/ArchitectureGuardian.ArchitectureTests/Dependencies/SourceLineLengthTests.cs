using ArchitectureGuardian.ArchitectureTests.Infrastructure;
using Xunit;

namespace ArchitectureGuardian.ArchitectureTests.Dependencies;

/// <summary>Keeps C# sources within the repository's 160-character line limit from .editorconfig.</summary>
public sealed class SourceLineLengthTests
{
    private const int MaxLineLength = 160;

    /// <summary>No C# line in src, tests or benchmarks exceeds the limit; build output is ignored.</summary>
    [Fact]
    public void Source_lines_stay_within_the_limit()
    {
        var offenders = new[] { "src", "tests", "benchmarks" }
            .Select(folder => Path.Combine(Repository.Root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .SelectMany(path => File.ReadLines(path).Select((line, index) => (Path: Path.GetRelativePath(Repository.Root, path), Line: index + 1,
                line.Length)))
            .Where(item => item.Length > MaxLineLength)
            .Select(item => $"{item.Path.Replace('\\', '/')}:{item.Line} ({item.Length})")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(offenders.Length == 0, "Lines over " + MaxLineLength + " characters:\n" + string.Join('\n', offenders));
    }
}
