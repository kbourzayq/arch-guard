using System.ComponentModel;
using ArchitectureGuardian.Analysis.Changes;
using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Diagnostics;
using ArchitectureGuardian.Core.Policies;
using ArchitectureGuardian.Mcp.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>Read-only full solution and Git base/candidate analysis through the shared engine.</summary>
[McpServerToolType]
internal sealed class AnalysisTools(WorkspaceFiles files, IOptions<WorkspaceOptions> options, WorkspaceCache? cache = null,
    ILogger<AnalysisTools>? logger = null)
{
    /// <summary>Runs the same policy-selected analysis pipeline as CLI scan.</summary>
    [McpServerTool(Name = "analyze_solution", ReadOnly = true, Destructive = false, OpenWorld = false,
        UseStructuredContent = true, OutputSchemaType = typeof(AnalysisResponse))]
    [Description(
        "Analyze a full solution/project using the CLI engine. Returns coverage, gate outcome, severity counts and evidence-backed diagnostics. Requires " +
            "operator Workspace:Trusted. Optional ruleId, module and minimumSeverity filters and summary mode narrow the payload; the gate and counts always " +
            "cover the full result. Evidence is capped per finding (evidenceCount gives the total). Payload limit: 65536 UTF-8 bytes; larger " +
            "results are paged: call again with offset set to the returned nextOffset until it is null. The loaded workspace stays warm " +
            "between calls and reloads when files below the policy directory change.")]
    public async Task<CallToolResult> AnalyzeSolutionAsync(
        [Description("Solution or C# project path inside Workspace:Root, at most 4096 characters.")]
        string inputPath,
        [Description(
            "YAML policy path inside Workspace:Root, at most 4096 characters and 262144 file bytes; its directory must contain the input and projects.")]
        string policyPath,
        [Description("Build configuration, at most 128 characters.")]
        string configuration = "Debug",
        [Description("Explicit framework for multi-targeted inputs, at most 128 characters.")]
        string? targetFramework = null,
        [Description("Only return diagnostics for this exact rule ID.")]
        string? ruleId = null,
        [Description("Only return diagnostics whose target module is this exact module ID.")]
        string? module = null,
        [Description("Only return diagnostics at or above this severity: info, warning or error.")]
        string? minimumSeverity = null,
        [Description("Return counts per rule and module instead of diagnostics.")]
        bool summary = false,
        [Description("Evidence facts returned per finding, 1 to 100.")]
        int maxEvidencePerFinding = 5,
        [Description("Index of the first selected diagnostic to return; pass the previous response's nextOffset.")]
        int offset = 0,
        [Description("Discard the warm workspace and reload MSBuild, for changes outside the policy directory.")]
        bool reload = false,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateBuild(configuration, targetFramework);
        var view = View(ruleId, module, minimumSeverity, summary, maxEvidencePerFinding, offset);
        var input = files.Resolve(inputPath);
        var path = files.Resolve(policyPath);
        var policy = await files.LoadPolicyAsync(path, cancellationToken);
        var request = new WorkspaceLoadRequest(input, options.Value.Trusted, configuration, targetFramework);
        var result = cache is null
            ? await new SolutionAnalysisService().AnalyzeAsync(request, Path.GetDirectoryName(path)!, policy, cancellationToken)
            : await cache.AnalyzeAsync(request, Path.GetDirectoryName(path)!, policy, reload, cancellationToken);
        return Response(result, policy, input, path, configuration, targetFramework, null, "solution", view,
            cancellationToken);
    }

    /// <summary>Compares complete base and candidate contexts, including each snapshot's policy.</summary>
    [McpServerTool(Name = "analyze_changes", ReadOnly = true, Destructive = false, OpenWorld = false,
        UseStructuredContent = true, OutputSchemaType = typeof(AnalysisResponse))]
    [Description(
        "Compare full architecture contexts for an exact Git base and the working tree, including staged, unstaged and non-ignored untracked files. Uses " +
            "each snapshot's policy; gates new findings. Requires operator trust for both trees and Workspace:Root containing the Git root. Temporary " +
            "snapshots use cache-only restore; no fetch or package download. Missing refs/coverage cannot pass. Accepts the same filters, summary mode and " +
            "evidence cap and paging as analyze_solution. Payload limit: 65536 UTF-8 bytes; larger results are paged through nextOffset.")]
    public async Task<CallToolResult> AnalyzeChangesAsync(
        [Description("Candidate solution or project path inside Workspace:Root, at most 4096 characters.")]
        string inputPath,
        [Description("YAML policy path inside Workspace:Root, at most 4096 characters and 262144 file bytes.")]
        string policyPath,
        [Description("Exact base commit/ref, at most 256 characters; resolved locally without fetching or selecting a merge base.")]
        string baseReference,
        [Description("Explicit comparison scope. Currently only the exact value solution is defined.")]
        string scope,
        [Description("Candidate build configuration, at most 128 characters.")]
        string configuration = "Debug",
        [Description("Candidate framework, at most 128 characters.")]
        string? targetFramework = null,
        [Description("Only return diagnostics for this exact rule ID.")]
        string? ruleId = null,
        [Description("Only return diagnostics whose target module is this exact module ID.")]
        string? module = null,
        [Description("Only return diagnostics at or above this severity: info, warning or error.")]
        string? minimumSeverity = null,
        [Description("Return counts per rule and module instead of diagnostics.")]
        bool summary = false,
        [Description("Evidence facts returned per finding, 1 to 100.")]
        int maxEvidencePerFinding = 5,
        [Description("Index of the first selected diagnostic to return; pass the previous response's nextOffset.")]
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        WorkspaceFiles.ValidateText(baseReference, nameof(baseReference), 256);
        var view = View(ruleId, module, minimumSeverity, summary, maxEvidencePerFinding, offset);
        if (scope != "solution")
        {
            throw new McpException("scope must be the exact value solution.");
        }

        ValidateBuild(configuration, targetFramework);
        var input = files.Resolve(inputPath);
        var path = files.Resolve(policyPath);
        var changes = await new SolutionAnalysisService().AnalyzeChangesAsync(
            new WorkspaceLoadRequest(input, options.Value.Trusted, configuration, targetFramework), path, baseReference,
            new SnapshotPolicyLoader(files), options.Value.Root, cancellationToken);
        return Response(changes.Analysis, changes.CandidatePolicy, input, path, configuration, targetFramework,
            baseReference, scope, view, cancellationToken, changes);
    }

    private CallToolResult Response(AnalysisResult result, ArchitecturePolicy? policy, string input, string path,
        string configuration, string? targetFramework, string? baseReference, string scope, AnalysisView view,
        CancellationToken cancellationToken, ChangeAnalysisResult? changes = null)
    {
        // Shared services represent cancellation as coverage; protocol callers retain SDK cancellation semantics.
        cancellationToken.ThrowIfCancellationRequested();
        // Filters shape only the returned diagnostics; the gate and counts below always use the full result.
        var selected = result.Diagnostics.Where(item => (view.RuleId is null || item.RuleId == view.RuleId)
            && (view.Module is null || item.Target.Module == view.Module)
            && (view.MinimumSeverity is null || item.Severity >= view.MinimumSeverity)).ToArray();
        var diagnostics = view.Summary ? [] : selected.Select(item => new AnalysisDiagnostic(item.Id, item.RuleId,
            item.Severity.ToString().ToLowerInvariant(), item.Message, item.Location, item.Target, item.Evidence.Take(view.MaxEvidence).ToArray(),
            item.Remediation, item.DocumentationUrl.AbsoluteUri,
            item.Violation.Classification is { } kind ? char.ToLowerInvariant(kind.ToString()[0]) + kind.ToString()[1..] : null,
            item.Evidence.Count)).ToArray();
        var summary = view.Summary ? new AnalysisSummary(Counts(selected, item => item.RuleId), Counts(selected,
            item => item.Target.Module ?? "(none)")) : null;
        var counts = new DiagnosticCounts(result.Diagnostics.Count,
                result.Diagnostics.Count(item => item.Severity == DiagnosticSeverity.Info),
                result.Diagnostics.Count(item => item.Severity == DiagnosticSeverity.Warning),
                result.Diagnostics.Count(item => item.Severity == DiagnosticSeverity.Error));
        var issues = IssueItem.From(result.Issues, logger);
        var comparison = changes?.Comparison is { } classified
            ? new ChangeSummary(changes.BaseCommit!, classified.Existing.Select(item => item.Id).ToArray(),
                classified.New.Select(item => item.Id).ToArray(), classified.Resolved) : null;
        if (view.Offset > diagnostics.Length)
        {
            throw new McpException(FormattableString.Invariant($"offset {view.Offset} exceeds the {diagnostics.Length} selected diagnostics."));
        }

        AnalysisResponse Build(int count) => new(1,
            result.Status.ToString().ToLowerInvariant(),
            scope, Relative(input), Relative(path), configuration, targetFramework, baseReference,
            result.IsComplete ? (changes?.GatePassed ?? policy!.Gate.Passes(result)) ? "passed" : "failed" : "not-evaluated",
            policy?.Gate.FailOn.ToString().ToLowerInvariant() ?? "unavailable", counts, diagnostics[view.Offset..(view.Offset + count)], issues,
            result.AcceptedCoverageGaps.Select(gap => new AcceptedCoverageGapItem(gap.Issue.Code, gap.Issue.DiagnosticId, gap.Issue.Project,
                gap.Issue.Message, gap.Issue.Location, gap.Reason)).ToArray(), comparison, summary, view.Offset,
            view.Offset + count < diagnostics.Length ? view.Offset + count : null);
        var remaining = diagnostics.Length - view.Offset;
        var response = Build(remaining);
        if (ToolResults.Size(response) > ToolResults.MaxPayloadBytes && remaining > 0)
        {
            // Return the longest canonical page that fits.
            var (low, high) = (0, remaining - 1);
            while (low < high)
            {
                var middle = (low + high + 1) / 2;
                if (ToolResults.Size(Build(middle)) <= ToolResults.MaxPayloadBytes) { low = middle; }
                else { high = middle - 1; }
            }

            if (low == 0)
            {
                // An empty page would leave nextOffset unchanged, so a caller following it would never finish.
                throw new McpException(FormattableString.Invariant(
                    $"Diagnostic {view.Offset} alone exceeds {ToolResults.MaxPayloadBytes} UTF-8 bytes; lower maxEvidencePerFinding."));
            }

            response = Build(low);
        }

        return ToolResults.Create(response, cancellationToken);
    }

    private static SortedDictionary<string, int> Counts(IEnumerable<Diagnostic> diagnostics, Func<Diagnostic, string> key) =>
        new(diagnostics.GroupBy(key, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal),
            StringComparer.Ordinal);

    private static AnalysisView View(string? ruleId, string? module, string? minimumSeverity, bool summary, int maxEvidence, int offset)
    {
        if (offset < 0) { throw new McpException("offset must not be negative."); }
        if (ruleId is not null) { WorkspaceFiles.ValidateText(ruleId, nameof(ruleId)); }
        if (module is not null) { WorkspaceFiles.ValidateText(module, nameof(module)); }
        if (maxEvidence is < 1 or > 100) { throw new McpException("maxEvidencePerFinding must be between 1 and 100."); }
        DiagnosticSeverity? severity = minimumSeverity switch
        {
            null => null,
            "info" => DiagnosticSeverity.Info,
            "warning" => DiagnosticSeverity.Warning,
            "error" => DiagnosticSeverity.Error,
            _ => throw new McpException("minimumSeverity must be info, warning or error."),
        };
        return new(ruleId, module, severity, summary, maxEvidence, offset);
    }

    /// <summary>Selects which diagnostics a response returns, from which page offset, and how much evidence each carries.</summary>
    private sealed record AnalysisView(string? RuleId, string? Module, DiagnosticSeverity? MinimumSeverity, bool Summary, int MaxEvidence,
        int Offset);

    private string Relative(string path) => Path.GetRelativePath(options.Value.Root, path).Replace('\\', '/');

    private static void ValidateBuild(string configuration, string? targetFramework)
    {
        WorkspaceFiles.ValidateText(configuration, nameof(configuration));
        if (targetFramework is not null)
        {
            WorkspaceFiles.ValidateText(targetFramework, nameof(targetFramework));
        }
    }
    /// <summary>Applies MCP policy size and validation limits to both temporary snapshots.</summary>
    private sealed class SnapshotPolicyLoader(WorkspaceFiles files) : IPolicyLoader
    {
        /// <summary>Loads policy with the same bounds as full-solution tools.</summary>
        public Task<ArchitecturePolicy> LoadAsync(string path, CancellationToken cancellationToken = default) => files.LoadPolicyAsync(path, cancellationToken);
    }
}
