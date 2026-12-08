using System.Text.Json;
using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.ArchitectureTests.Infrastructure;
using ArchitectureGuardian.ArchitectureTests.Mcp;
using ArchitectureGuardian.Configuration.Validation;
using ArchitectureGuardian.Configuration.Yaml;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Reporting;
using ModelContextProtocol.Protocol;
using Xunit;

namespace ArchitectureGuardian.ArchitectureTests.Reporting;

/// <summary>Proves accepted compiler-error codes complete a scan while staying visible in every output.</summary>
public sealed class AcceptedCoverageGapTests
{
    private const string Accepted = """

        coverage:
          acceptedIssueCodes:
            - code: CS0246
              projects: ["App/*.csproj"]
              reason: Types generated from XAML at build time.
            - code: dependency-type-unresolved
              projects: ["App/*.csproj"]
              reason: Types generated from XAML at build time.
        """;

    /// <summary>An accepted CS0246 completes the scan and is listed under accepted coverage gaps in JSON, SARIF and MCP.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Accepted_code_completes_with_visible_gap()
    {
        using var fixture = await BrokenAsync(Accepted);
        var analysis = await AnalyzeAsync(fixture.Root);

        Assert.Equal(AnalysisStatus.Completed, analysis.Status);
        Assert.Empty(analysis.Issues);
        var gap = Assert.Single(analysis.AcceptedCoverageGaps, item => item.Issue.Code == "compilation-error");
        Assert.Equal("CS0246", gap.Issue.DiagnosticId);
        Assert.Equal("App/App.csproj", gap.Issue.Project);
        Assert.Equal("Types generated from XAML at build time.", gap.Reason);

        using var json = JsonDocument.Parse(ReportSerializer.Serialize(analysis, ReportFormat.Json, fixture.Root, true));
        AssertGap(json.RootElement.GetProperty("acceptedCoverageGaps"));
        using var sarif = JsonDocument.Parse(ReportSerializer.Serialize(analysis, ReportFormat.Sarif, fixture.Root, true));
        AssertGap(sarif.RootElement.GetProperty("runs")[0].GetProperty("properties").GetProperty("acceptedCoverageGaps"));

        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = await ArchitectureGuardian.Cli.CliApplication.RunAsync(["scan", Path.Combine(fixture.Root, "Input.slnx"),
            "--policy", Path.Combine(fixture.Root, "policy.yaml"), "--trusted"], output, error, TestContext.Current.CancellationToken);
        Assert.NotEqual(2, exitCode);
        Assert.Contains("Accepted coverage gaps", error.ToString(), StringComparison.Ordinal);
        Assert.Contains("CS0246 in App/App.csproj: Types generated from XAML at build time.", error.ToString(), StringComparison.Ordinal);

        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            var result = await client.CallToolAsync("analyze_solution",
                new Dictionary<string, object?> { ["inputPath"] = "Input.slnx", ["policyPath"] = "policy.yaml" }, cancellationToken: token);
            using var mcp = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Equal("completed", mcp.RootElement.GetProperty("status").GetString());
            AssertGap(mcp.RootElement.GetProperty("acceptedCoverageGaps"));
        }, root: fixture.Root, trusted: true);
    }

    /// <summary>An error code the policy does not accept keeps the scan incomplete.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Unaccepted_code_stays_incomplete()
    {
        using var fixture = await BrokenAsync(Accepted.Replace("CS0246", "CS1002", StringComparison.Ordinal));
        var analysis = await AnalyzeAsync(fixture.Root);

        Assert.Equal(AnalysisStatus.Incomplete, analysis.Status);
        Assert.Contains(analysis.Issues, issue => issue.DiagnosticId == "CS0246");
        // Only the separately accepted follow-on code is listed; the unaccepted compiler error keeps the scan incomplete.
        Assert.DoesNotContain(analysis.AcceptedCoverageGaps, gap => gap.Issue.DiagnosticId == "CS0246");
    }

    /// <summary>An accepted code without a reason is a policy validation error.</summary>
    [Fact]
    public void Missing_reason_is_a_policy_error()
    {
        var yaml = ArchitectureToolTests.InputFiles.Policy + "\ncoverage:\n  acceptedIssueCodes:\n    - code: CS0246\n";
        var exception = Assert.Throws<PolicyConfigurationException>(() =>
            new YamlPolicyLoader().Parse(yaml, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Contains("reason", exception.Message, StringComparison.Ordinal);
    }

    private static async Task<ArchitectureToolTests.InputFiles> BrokenAsync(string coverage)
    {
        var fixture = new ArchitectureToolTests.InputFiles();
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "policy.yaml"), ArchitectureToolTests.InputFiles.Policy + coverage,
            TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(fixture.Root, "App", "Broken.cs"), "class Broken : MissingType { }",
            TestContext.Current.CancellationToken);
        var restore = await Repository.Dotnet(TimeSpan.FromSeconds(60), "restore", Path.Combine(fixture.Root, "Input.slnx"),
            "--source", fixture.Root, "--disable-parallel", "--disable-build-servers");
        Assert.True(restore.ExitCode == 0, restore.Output + restore.Error);
        return fixture;
    }

    private static async Task<AnalysisResult> AnalyzeAsync(string root)
    {
        var policy = await new YamlPolicyLoader().LoadAsync(Path.Combine(root, "policy.yaml"), TestContext.Current.CancellationToken);
        return await new SolutionAnalysisService().AnalyzeAsync(new WorkspaceLoadRequest(Path.Combine(root, "Input.slnx"), true), root,
            policy, TestContext.Current.CancellationToken);
    }

    private static void AssertGap(JsonElement gaps)
    {
        var gap = Assert.Single(gaps.EnumerateArray(), item => item.GetProperty("code").GetString() == "compilation-error");
        Assert.Equal("CS0246", gap.GetProperty("diagnosticId").GetString());
        Assert.Equal("App/App.csproj", gap.GetProperty("project").GetString());
        Assert.Equal("Types generated from XAML at build time.", gap.GetProperty("reason").GetString());
        Assert.Contains("CS0246", gap.GetProperty("message").GetString(), StringComparison.Ordinal);
    }
}
