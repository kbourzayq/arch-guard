using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Dependencies;
using ArchitectureGuardian.Core.Repositories;

namespace ArchitectureGuardian.Core.Rules;

/// <summary>Rebuilds origin project dependencies from a graph for the project-pair rules AG001–AG003.</summary>
internal static class ProjectPairs
{
    /// <summary>Groups evidence by origin project pair and resolves both projects' policy ownership.</summary>
    /// <param name="repository">The repository whose policy owns the projects.</param>
    /// <param name="graph">The graph; one observed use can appear at several levels, including logical aggregates.</param>
    /// <param name="ruleId">The evaluating rule, attributed on unmapped-project issues.</param>
    /// <param name="issues">Receives an issue for each pair with a project outside the policy inventory.</param>
    /// <param name="cancellationToken">Cooperative cancellation.</param>
    /// <returns>Mapped pairs in ordinal source, then target order; external targets are skipped.</returns>
    /// <exception cref="OperationCanceledException">Cancellation interrupts collection.</exception>
    internal static IReadOnlyList<ProjectPair> Collect(RepositoryModel repository, DependencyGraph graph, string ruleId,
        ICollection<AnalysisIssue> issues, CancellationToken cancellationToken)
    {
        // Keep project pairs intact: an aggregate edge must not lose the ownership of its origin projects.
        var pairs = new Dictionary<(string Source, string Target), List<DependencyEvidence>>();
        foreach (var edge in graph.Edges)
        {
            foreach (var evidence in edge.Evidence)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (evidence.TargetProject is not { } target)
                {
                    continue;
                }

                var key = (evidence.SourceProject, target);
                if (!pairs.TryGetValue(key, out var observed))
                {
                    pairs.Add(key, observed = []);
                }

                observed.Add(evidence);
            }
        }

        var projects = repository.ResolvedPolicy.Projects;
        var result = new List<ProjectPair>();
        foreach (var (pair, evidence) in pairs.OrderBy(item => item.Key.Source, StringComparer.Ordinal)
            .ThenBy(item => item.Key.Target, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!projects.TryGetValue(pair.Source, out var source) || !projects.TryGetValue(pair.Target, out var target))
            {
                issues.Add(new("dependency-project-unmapped",
                    $"Dependency '{pair.Source}' → '{pair.Target}' is outside the supplied repository's policy inventory.", ruleId));
                continue;
            }

            result.Add(new(pair.Source, pair.Target, source, target, evidence));
        }

        return result;
    }
}
