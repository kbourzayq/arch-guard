namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>Counts of the selected diagnostics, without evidence, for orienting on a large result.</summary>
/// <param name="ByRule">Diagnostic counts keyed by rule ID, in ordinal order.</param>
/// <param name="ByModule">Diagnostic counts keyed by target module, in ordinal order; findings without a module use "(none)".</param>
internal sealed record AnalysisSummary(IReadOnlyDictionary<string, int> ByRule, IReadOnlyDictionary<string, int> ByModule);
