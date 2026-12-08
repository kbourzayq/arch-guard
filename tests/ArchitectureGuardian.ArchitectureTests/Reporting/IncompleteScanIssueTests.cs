using System.Text.Json;
using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.ArchitectureTests.Infrastructure;
using ArchitectureGuardian.ArchitectureTests.Mcp;
using ArchitectureGuardian.Configuration.Yaml;
using ArchitectureGuardian.Reporting;
using ModelContextProtocol.Protocol;
using Xunit;

namespace ArchitectureGuardian.ArchitectureTests.Reporting;

/// <summary>Proves workspace coverage issues are reported once, not once per selected rule.</summary>
public sealed class IncompleteScanIssueTests
{
    /// <summary>An incomplete scan with three selected rules lists each graph issue once in JSON, SARIF and MCP.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Graph_issues_appear_once_in_every_output()
    {
        using var fixture = new ArchitectureToolTests.InputFiles();
        var root = fixture.Root;
        var inputPath = Path.Combine(root, "Input.slnx");
        var policyPath = Path.Combine(root, "policy.yaml");
        await File.WriteAllTextAsync(Path.Combine(root, "App", "Broken.cs"), "class Broken : MissingType { }", TestContext.Current.CancellationToken);
        var restore = await Repository.Dotnet(TimeSpan.FromSeconds(60), "restore", inputPath, "--source", root, "--disable-parallel",
            "--disable-build-servers");
        Assert.True(restore.ExitCode == 0, restore.Output + restore.Error);
        var policy = await new YamlPolicyLoader().LoadAsync(policyPath, TestContext.Current.CancellationToken);
        Assert.True(policy.SelectRules(SolutionRules.All).Count >= 3);

        var analysis = await new SolutionAnalysisService().AnalyzeAsync(new WorkspaceLoadRequest(inputPath, true), root, policy,
            TestContext.Current.CancellationToken);
        Assert.Contains(analysis.Issues, issue => issue.Code == "compilation-error");

        using var json = JsonDocument.Parse(ReportSerializer.Serialize(analysis, ReportFormat.Json, root, null));
        AssertUnique(json.RootElement.GetProperty("issues"));
        using var sarif = JsonDocument.Parse(ReportSerializer.Serialize(analysis, ReportFormat.Sarif, root, null));
        var run = sarif.RootElement.GetProperty("runs")[0];
        AssertUnique(run.GetProperty("properties").GetProperty("issues"));
        AssertUnique(run.GetProperty("invocations")[0].GetProperty("toolExecutionNotifications"));

        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            var result = await client.CallToolAsync("analyze_solution",
                new Dictionary<string, object?> { ["inputPath"] = "Input.slnx", ["policyPath"] = "policy.yaml" }, cancellationToken: token);
            using var mcp = JsonDocument.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
            Assert.Equal("incomplete", mcp.RootElement.GetProperty("status").GetString());
            AssertUnique(mcp.RootElement.GetProperty("issues"));
        }, root: root, trusted: true);
    }

    private static void AssertUnique(JsonElement issues)
    {
        var rendered = issues.EnumerateArray().Select(issue => issue.GetRawText()).ToArray();
        Assert.NotEmpty(rendered);
        Assert.Equal(rendered.Distinct(StringComparer.Ordinal).Count(), rendered.Length);
    }
}
