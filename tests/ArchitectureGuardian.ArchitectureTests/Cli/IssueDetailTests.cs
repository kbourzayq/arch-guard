using System.Text.Json;
using ArchitectureGuardian.Cli;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Mcp.Tools;
using Xunit;

namespace ArchitectureGuardian.ArchitectureTests.Cli;

/// <summary>Verifies operator detail such as stack traces reaches stderr but never report or protocol payloads.</summary>
public sealed class IssueDetailTests
{
    private static readonly AnalysisIssue Failed = new("rule-failed", "InvalidOperationException: boom", "AG001",
        detail: "System.InvalidOperationException: boom\n   at Example.Rule.Evaluate()");

    /// <summary>The console prints the issue and then its detail on stderr, leaving stdout clean.</summary>
    [Fact]
    public void Console_prints_detail_on_stderr()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = new ConsoleRenderer(output, error).Coverage("Analysis", AnalysisStatus.Failed, [Failed]);

        Assert.Equal(2, code);
        Assert.Empty(output.ToString());
        Assert.Contains("rule-failed [AG001]: InvalidOperationException: boom", error.ToString(), StringComparison.Ordinal);
        Assert.Contains("   at Example.Rule.Evaluate()", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>MCP issue items carry the public issue fields and omit the operator detail.</summary>
    [Fact]
    public void Mcp_issue_items_omit_detail()
    {
        var json = JsonSerializer.Serialize(IssueItem.From(Failed), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Contains("\"code\":\"rule-failed\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("detail", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Example.Rule", json, StringComparison.Ordinal);
    }
}
