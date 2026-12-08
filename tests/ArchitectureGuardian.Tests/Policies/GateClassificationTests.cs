using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Configuration.Validation;
using ArchitectureGuardian.Configuration.Yaml;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Baselines;
using ArchitectureGuardian.Core.Dependencies;
using ArchitectureGuardian.Core.Diagnostics;
using ArchitectureGuardian.Core.Frameworks.AspNetCore;
using ArchitectureGuardian.Core.Policies;
using ArchitectureGuardian.Core.Repositories;
using ArchitectureGuardian.Core.Rules;
using Xunit;

namespace ArchitectureGuardian.Tests.Policies;

/// <summary>Proves the quality gate fails on proven findings by default and on unconfirmed ones only when opted in.</summary>
public sealed class GateClassificationTests
{
    private const string Web = "Web/Web.csproj";

    /// <summary>A factory-registered singleton at ASP003=error is reported but does not fail the default gate.</summary>
    [Fact]
    public async Task Unconfirmed_finding_at_error_passes_default_gate()
    {
        var (result, policy) = await AnalyzeAsync(new GatePolicy(), Factory());

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(ViolationClassification.RuntimeValidationRequired, diagnostic.Violation.Classification);
        Assert.True(policy.Gate.Passes(result));
        Assert.True(policy.Gate.PassesNewFindings(new BaselineComparison(result, new BaselineSnapshot([]))));
    }

    /// <summary>A proven captive dependency at ASP003=error still fails the default gate.</summary>
    [Fact]
    public async Task Proven_finding_at_error_fails_default_gate()
    {
        var (result, policy) = await AnalyzeAsync(new GatePolicy(), [Factory(), .. Captive()]);

        Assert.Contains(result.Diagnostics, item => item.Violation.Classification == ViolationClassification.Proven);
        Assert.False(policy.Gate.Passes(result));
        Assert.False(policy.Gate.PassesNewFindings(new BaselineComparison(result, new BaselineSnapshot([]))));
    }

    /// <summary>Opting in with failOnPotential makes unconfirmed findings fail at the threshold again.</summary>
    [Fact]
    public async Task Opt_in_fails_on_unconfirmed_findings()
    {
        var (result, policy) = await AnalyzeAsync(new GatePolicy(failOnPotential: true), Factory());

        Assert.True(policy.Gate.FailOnPotential);
        Assert.False(policy.Gate.Passes(result));
    }

    /// <summary>YAML accepts only a boolean failOnPotential and defaults it to false.</summary>
    /// <param name="setting">The gate fragment appended after failOn.</param>
    /// <param name="expected">The parsed opt-in, or null when the policy is invalid.</param>
    [Theory]
    [InlineData("", false)]
    [InlineData("\n  failOnPotential: true", true)]
    [InlineData("\n  failOnPotential: false", false)]
    [InlineData("\n  failOnPotential: \"true\"", null)]
    [InlineData("\n  failOnPotential: yes", null)]
    public void Yaml_reads_fail_on_potential(string setting, bool? expected)
    {
        var yaml = "version: 1\nmodules:\n  - id: App\n    projects: [\"App/*.csproj\"]\nlayers:\n  - id: All\n    projects: [\"**/*.csproj\"]\n"
            + "rules:\n  ASP003: error\ngate:\n  failOn: error" + setting;
        var loader = new YamlPolicyLoader();
        if (expected is null)
        {
            var exception = Assert.Throws<PolicyConfigurationException>(() => loader.Parse(yaml, cancellationToken: TestContext.Current.CancellationToken));
            Assert.Contains("gate.failOnPotential", exception.Message, StringComparison.Ordinal);
            return;
        }

        Assert.Equal(expected, loader.Parse(yaml, cancellationToken: TestContext.Current.CancellationToken).Gate.FailOnPotential);
    }

    private static AspNetCoreServiceRegistration Factory() =>
        new(Web, AspNetCoreServiceLifetime.Singleton, "Web.IFactoryThing", null, []);

    private static AspNetCoreServiceRegistration[] Captive() =>
    [
        new(Web, AspNetCoreServiceLifetime.Singleton, "Web.ISingletonThing", "Web.SingletonThing", ["Web.IScopedThing"]),
        new(Web, AspNetCoreServiceLifetime.Scoped, "Web.IScopedThing", "Web.ScopedThing", []),
    ];

    private static async Task<(AnalysisResult Result, ArchitecturePolicy Policy)> AnalyzeAsync(GatePolicy gate,
        params AspNetCoreServiceRegistration[] registrations)
    {
        var policy = new ArchitecturePolicy([new("All", ["**/*.csproj"])], [new("Business", ["**/*.csproj"])],
            new Dictionary<string, DiagnosticSeverity> { ["ASP003"] = DiagnosticSeverity.Error }, gate);
        var repository = new RepositoryModel("App.slnx", policy, [new RepositoryProject(Web, Web, new(Web, Web, []))]);
        var context = new DependencyBuildResult(repository, new DependencyGraph([], []), AnalysisStatus.Completed,
            aspNetCore: new AspNetCoreFacts([], registrations));
        var result = await new AnalysisService<DependencyBuildResult>(policy.SelectRules(SolutionRules.All))
            .AnalyzeAsync(new(context, policy.SeverityPolicy), TestContext.Current.CancellationToken);
        Assert.Equal(AnalysisStatus.Completed, result.Status);
        return (result, policy);
    }
}
