using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>A coverage issue as MCP returns it; operator detail such as stack traces is logged to stderr instead.</summary>
/// <param name="Code">Stable issue code.</param>
/// <param name="Message">Actionable explanation.</param>
/// <param name="RuleId">Affected rule ID, or null.</param>
/// <param name="Location">Source range, or null.</param>
/// <param name="Project">Affected project path, or null.</param>
/// <param name="DiagnosticId">Originating tool diagnostic ID such as CS0246, or null.</param>
internal sealed record IssueItem(string Code, string Message, string? RuleId, SourceLocation? Location, string? Project, string? DiagnosticId)
{
    /// <summary>Projects an issue without its operator detail.</summary>
    /// <param name="issue">The analysis issue.</param>
    /// <returns>The protocol projection.</returns>
    internal static IssueItem From(AnalysisIssue issue) =>
        new(issue.Code, issue.Message, issue.RuleId, issue.Location, issue.Project, issue.DiagnosticId);

    /// <summary>Projects issues and logs each one's operator detail, so unexpected failures stay diagnosable.</summary>
    /// <param name="issues">The analysis issues.</param>
    /// <param name="logger">The stderr logger, or null when none is configured.</param>
    /// <returns>The protocol projections in the same order.</returns>
    internal static IssueItem[] From(IEnumerable<AnalysisIssue> issues, ILogger? logger)
    {
        return issues.Select(issue =>
        {
            if (issue.Detail is { } detail) { logger?.LogError("{Code}: {Detail}", issue.Code, detail); }
            return From(issue);
        }).ToArray();
    }
}
