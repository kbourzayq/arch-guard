namespace ArchitectureGuardian.Core.Analysis;

/// <summary>An operational issue the policy explicitly accepts, so it no longer blocks completion but stays reported.</summary>
public sealed record AcceptedCoverageGap
{
    /// <summary>Pairs an accepted issue with the policy's justification.</summary>
    /// <param name="issue">The issue whose missing coverage is accepted.</param>
    /// <param name="reason">The policy's nonblank reason for accepting it.</param>
    /// <exception cref="ArgumentNullException"><paramref name="issue"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="reason"/> is blank.</exception>
    public AcceptedCoverageGap(AnalysisIssue issue, string reason)
    {
        ArgumentNullException.ThrowIfNull(issue);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Issue = issue;
        Reason = reason;
    }

    /// <summary>Gets the accepted operational issue.</summary>
    public AnalysisIssue Issue { get; }

    /// <summary>Gets why the policy accepts this gap.</summary>
    public string Reason { get; }

    internal string SortKey => Issue.SortKey;
}
