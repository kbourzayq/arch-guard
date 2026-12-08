using System.Reflection;
using ArchitectureGuardian.Policy;
using Xunit;

namespace ArchitectureGuardian.Analyzers.Tests;

/// <summary>Verifies a YamlDotNet binding mismatch becomes an explicit configuration message.</summary>
public sealed class YamlDotNetConflictTests
{
    /// <summary>The test host binds the same YamlDotNet the policy library references, so there is no conflict.</summary>
    [Fact]
    public void Matching_versions_have_no_conflict()
    {
        var expected = typeof(PolicyDocumentReader).Assembly.GetReferencedAssemblies().Single(name => name.Name == "YamlDotNet");
        Assert.Null(DependencyAnalyzer.YamlDotNetConflict(typeof(YamlDotNet.RepresentationModel.YamlStream).Assembly.GetName(), expected));
    }

    /// <summary>A different loaded version names both versions and how to resolve the clash.</summary>
    [Fact]
    public void Different_versions_explain_the_conflict()
    {
        var message = DependencyAnalyzer.YamlDotNetConflict(new AssemblyName("YamlDotNet, Version=13.0.0.0"),
            new AssemblyName("YamlDotNet, Version=18.0.0.0"));
        Assert.NotNull(message);
        Assert.Contains("13.0.0.0", message, StringComparison.Ordinal);
        Assert.Contains("18.0.0.0", message, StringComparison.Ordinal);
    }
}
