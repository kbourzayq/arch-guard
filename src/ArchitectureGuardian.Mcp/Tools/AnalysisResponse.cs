using ArchitectureGuardian.Core.Analysis;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>Versioned scan/comparison response; unavailable work cannot establish a passing gate.</summary>
/// <param name="SchemaVersion">Response schema version.</param>
/// <param name="Status">Completed, incomplete, failed or cancelled.</param>
/// <param name="Scope">Explicit analysis scope, currently solution.</param>
/// <param name="InputPath">Operator-root-relative solution or project path.</param>
/// <param name="PolicyPath">Operator-root-relative policy path.</param>
/// <param name="Configuration">Requested build configuration.</param>
/// <param name="TargetFramework">Explicit framework, or null for input default.</param>
/// <param name="BaseReference">Requested comparison base, or null for a full scan.</param>
/// <param name="GateOutcome">Passed, failed, or not-evaluated when coverage is unavailable.</param>
/// <param name="FailOn">Configured inclusive severity threshold, or unavailable if candidate policy could not be loaded.</param>
/// <param name="Counts">Counts of all candidate diagnostics available in this response.</param>
/// <param name="Diagnostics">Selected evidence-backed diagnostics; empty in summary mode; shortened only when Truncated is true.</param>
/// <param name="Issues">Operational coverage problems, separate from findings.</param>
/// <param name="AcceptedCoverageGaps">Issues the policy accepts; a completed status with gaps is complete with accepted gaps.</param>
/// <param name="Comparison">Base commit and classifications, or null for a full scan or unavailable base.</param>
/// <param name="Summary">Counts of the selected diagnostics per rule and module, or null outside summary mode.</param>
/// <param name="Truncated">Whether Diagnostics omits selected findings to fit the payload limit.</param>
/// <param name="TruncationHint">How to narrow the query when truncated, otherwise null.</param>
internal sealed record AnalysisResponse(
    int SchemaVersion,
    string Status,
    string Scope,
    string InputPath,
    string PolicyPath,
    string Configuration,
    string? TargetFramework,
    string? BaseReference,
    string GateOutcome,
    string FailOn,
    DiagnosticCounts? Counts,
    IReadOnlyList<AnalysisDiagnostic> Diagnostics,
    IReadOnlyList<AnalysisIssue> Issues,
    IReadOnlyList<AcceptedCoverageGapItem> AcceptedCoverageGaps,
    ChangeSummary? Comparison = null,
    AnalysisSummary? Summary = null,
    bool Truncated = false,
    string? TruncationHint = null);
