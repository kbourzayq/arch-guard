using ArchitectureGuardian.Core.Dependencies;
using ArchitectureGuardian.Core.Policies;

namespace ArchitectureGuardian.Core.Rules;

/// <summary>An origin project dependency with its policy ownership and every observation of it across graph levels.</summary>
/// <param name="Source">The depending project path.</param>
/// <param name="Target">The referenced project path.</param>
/// <param name="SourceOwner">The source project's module, layer and contract ownership.</param>
/// <param name="TargetOwner">The target project's module, layer and contract ownership.</param>
/// <param name="Evidence">Every observation of this pair, in graph enumeration order; facts may repeat across levels.</param>
internal sealed record ProjectPair(string Source, string Target, ProjectPolicyMapping SourceOwner, ProjectPolicyMapping TargetOwner,
    IReadOnlyList<DependencyEvidence> Evidence);
