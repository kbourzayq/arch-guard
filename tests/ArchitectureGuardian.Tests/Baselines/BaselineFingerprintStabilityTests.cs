using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Baselines;
using ArchitectureGuardian.Core.Dependencies;
using ArchitectureGuardian.Core.Diagnostics;
using ArchitectureGuardian.Core.Policies;
using ArchitectureGuardian.Core.Repositories;
using ArchitectureGuardian.Core.Rules;
using Xunit;

namespace ArchitectureGuardian.Tests.Baselines;

/// <summary>Proves accepted debt survives unrelated policy edits when evaluated by real rules.</summary>
public sealed class BaselineFingerprintStabilityTests
{
    private const string Orders = "Orders/App.csproj";
    private const string Billing = "Billing/Internal.csproj";
    private const string Shipping = "Shipping/App.csproj";
    private const string Unrelated = "Unrelated/App.csproj";

    /// <summary>Granting Orders an unrelated permission keeps its baselined AG001 violation matched.</summary>
    [Fact]
    public async Task Unrelated_allowed_dependency_keeps_violation_baselined()
    {
        var before = await AnalyzeAsync(["module:Shipping"]);
        var baseline = BaselineSnapshot.Capture(before);
        var after = await AnalyzeAsync(["module:Shipping", "module:Unrelated"]);

        var comparison = new BaselineComparison(after, baseline);
        Assert.Single(comparison.Existing);
        Assert.Empty(comparison.New);
        Assert.Empty(comparison.Resolved);
    }

    private static Task<AnalysisResult> AnalyzeAsync(IReadOnlyList<string> allowed)
    {
        var policy = new ArchitecturePolicy([
            new("Orders", ["Orders/*.csproj"], allowedDependencies: allowed),
            new("Billing", ["Billing/*.csproj"]),
            new("Shipping", ["Shipping/*.csproj"]),
            new("Unrelated", ["Unrelated/*.csproj"]),
        ], [new("All", ["**/*.csproj"])], new Dictionary<string, DiagnosticSeverity> { ["AG001"] = DiagnosticSeverity.Error });
        var repository = new RepositoryModel("App.slnx", policy,
            new[] { Orders, Billing, Shipping, Unrelated }.Select(path => new RepositoryProject(path, path, new(path, path, []))));
        var evidence = new DependencyEvidence(Orders, Billing, new($"Project '{Orders}' references '{Billing}'."), projectReference: Billing);
        var edge = new DependencyEdge(new(DependencyKind.Project, Orders, Orders, Orders),
            new(DependencyKind.Project, Billing, Billing, Billing), [evidence]);
        var context = new DependencyBuildResult(repository, new DependencyGraph([], [edge]), AnalysisStatus.Completed);
        return new AnalysisService<DependencyBuildResult>([new ModuleDependenciesRule()])
            .AnalyzeAsync(new(context, policy.SeverityPolicy), TestContext.Current.CancellationToken);
    }
}
