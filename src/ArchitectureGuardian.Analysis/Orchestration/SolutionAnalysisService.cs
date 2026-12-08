using ArchitectureGuardian.Analysis.Changes;
using ArchitectureGuardian.Analysis.Dependencies;
using ArchitectureGuardian.Analysis.Telemetry;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Dependencies;
using ArchitectureGuardian.Core.Policies;

namespace ArchitectureGuardian.Analysis.Orchestration;

/// <summary>Shares full solution scans and full-context Git comparison between hosts.</summary>
public sealed class SolutionAnalysisService
{
    /// <summary>Selects policy rules, loads trusted context, extracts dependencies and evaluates the shared solution engine.</summary>
    /// <param name="request">Input, operator trust and build context.</param>
    /// <param name="policyDirectory">Root for policy-relative project and source identities.</param>
    /// <param name="policy">Validated policy, including selected rules and reporting severities.</param>
    /// <param name="cancellationToken">Cooperative cancellation forwarded through all stages.</param>
    /// <returns>Coverage, evidence-backed diagnostics and operational issues; cancellation retains shared coverage semantics.</returns>
    public async Task<AnalysisResult> AnalyzeAsync(WorkspaceLoadRequest request, string policyDirectory,
        ArchitecturePolicy policy, CancellationToken cancellationToken = default)
        => await AnalysisTelemetry.MeasureAsync("analysis", () => AnalyzeCoreAsync(request, policyDirectory, policy, cancellationToken),
            result => result.Status, cancellationToken).ConfigureAwait(false);

    private async Task<AnalysisResult> AnalyzeCoreAsync(WorkspaceLoadRequest request, string policyDirectory, ArchitecturePolicy policy,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyDirectory);
        ArgumentNullException.ThrowIfNull(policy);
        if (cancellationToken.IsCancellationRequested) { return new(AnalysisStatus.Cancelled); }
        // Reject unavailable selected implementations before executing repository build logic.
        var rules = policy.SelectRules(SolutionRules.All);
        using var workspace = await new MSBuildWorkspaceLoader().LoadAsync(request, cancellationToken).ConfigureAwait(false);
        return await EvaluateAsync(workspace, policyDirectory, policy, rules, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Evaluates policy rules over an already loaded workspace that the caller owns and may reuse.</summary>
    /// <param name="workspace">A loaded workspace; it is read, never disposed, so a host can keep it between calls.</param>
    /// <param name="policyDirectory">Root for policy-relative project and source identities.</param>
    /// <param name="policy">Validated policy, including selected rules and reporting severities.</param>
    /// <param name="cancellationToken">Cooperative cancellation forwarded through all stages.</param>
    /// <returns>The same coverage, diagnostics and issues as <see cref="AnalyzeAsync(WorkspaceLoadRequest, string, ArchitecturePolicy,
    /// CancellationToken)"/>.</returns>
    /// <remarks>The caller must invalidate the workspace when sources change; this method never reloads it.</remarks>
    public async Task<AnalysisResult> AnalyzeLoadedAsync(WorkspaceLoadResult workspace, string policyDirectory,
        ArchitecturePolicy policy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyDirectory);
        ArgumentNullException.ThrowIfNull(policy);
        if (cancellationToken.IsCancellationRequested) { return new(AnalysisStatus.Cancelled); }
        var rules = policy.SelectRules(SolutionRules.All);
        return await AnalysisTelemetry.MeasureAsync("analysis", () => EvaluateAsync(workspace, policyDirectory, policy, rules, cancellationToken),
            result => result.Status, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<AnalysisResult> EvaluateAsync(WorkspaceLoadResult workspace, string policyDirectory, ArchitecturePolicy policy,
        IReadOnlyList<Core.Rules.IArchitectureRule<DependencyBuildResult>> rules, CancellationToken cancellationToken)
    {
        var built = await new DependencyGraphBuilder().BuildAsync(workspace, policyDirectory, policy, cancellationToken).ConfigureAwait(false);
        var (context, accepted) = AcceptCoverageGaps(built, policyDirectory, policy);
        var result = await new AnalysisService<DependencyBuildResult>(rules).AnalyzeAsync(
            new(context, policy.SeverityPolicy), cancellationToken).ConfigureAwait(false);
        return accepted.Count == 0 ? result : new(result.Status, result.Diagnostics, result.Issues, accepted);
    }

    /// <summary>Moves issues the policy accepts out of coverage, completing a context whose only gaps are accepted.</summary>
    /// <remarks>Failed and cancelled work, and contexts lacking a graph, never become complete through acceptance.</remarks>
    private static (DependencyBuildResult Context, IReadOnlyList<AcceptedCoverageGap> Accepted) AcceptCoverageGaps(
        DependencyBuildResult context, string policyDirectory, ArchitecturePolicy policy)
    {
        if (policy.AcceptedIssueCodes.Count == 0 || context.Status != AnalysisStatus.Incomplete) { return (context, []); }
        var accepted = new List<AcceptedCoverageGap>();
        var remaining = new List<AnalysisIssue>();
        foreach (var issue in context.Issues)
        {
            // Workspace issues carry absolute project paths; graph issues already carry policy-relative identities.
            var project = issue.Project is null || !Path.IsPathFullyQualified(issue.Project) ? issue.Project
                : Path.GetRelativePath(policyDirectory, issue.Project).Replace(Path.DirectorySeparatorChar, '/');
            var match = policy.AcceptedIssueCodes.FirstOrDefault(item => item.Accepts(issue.Code, issue.DiagnosticId, project));
            if (match is null) { remaining.Add(issue); continue; }
            accepted.Add(new(new AnalysisIssue(issue.Code, issue.Message, issue.RuleId, issue.Location, project,
                issue.DiagnosticId, issue.Detail), match.Reason));
        }

        if (accepted.Count == 0) { return (context, []); }
        var complete = remaining.Count == 0 && context.Repository is not null && context.Graph is not null;
        if (remaining.Count == 0 && !complete) { return (context, []); }
        return (new DependencyBuildResult(context.Repository, context.Graph, complete ? AnalysisStatus.Completed : AnalysisStatus.Incomplete,
            remaining, context.AspNetCore, context.EntityFrameworkCore, context.Abp), accepted);
    }

    /// <summary>Compares complete base and working-tree scans using each snapshot's policy and stable finding fingerprints.</summary>
    /// <param name="request">Candidate input, trust for both snapshots and shared build context.</param>
    /// <param name="policyPath">Explicit policy path, present at the same relative path in both snapshots.</param>
    /// <param name="baseReference">Exact Git commit/ref; no implicit merge-base selection or network fetch.</param>
    /// <param name="loader">Host-supplied policy loader, invoked separately for both snapshots.</param>
    /// <param name="allowedRoot">Optional operator boundary that must contain the Git root.</param>
    /// <param name="cancellationToken">Cooperative cancellation through snapshot capture, offline preparation and scans.</param>
    /// <returns>Candidate findings and combined coverage; only completed comparisons can pass a new-finding gate.</returns>
    /// <remarks>Comparison build-context values accept only letters, digits, spaces, '.', '_' and '-'; unsupported MSBuild syntax returns incomplete coverage
    /// before preparation.</remarks>
    public Task<ChangeAnalysisResult> AnalyzeChangesAsync(WorkspaceLoadRequest request, string policyPath,
        string baseReference, IPolicyLoader loader, string? allowedRoot = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseReference);
        ArgumentNullException.ThrowIfNull(loader);
        return AnalysisTelemetry.MeasureAsync("changes",
            () => ChangeAnalysisService.AnalyzeAsync(request, policyPath, baseReference, loader, allowedRoot, cancellationToken),
            result => result.Analysis.Status, cancellationToken);
    }
}
