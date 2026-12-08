using ArchitectureGuardian.Core.Diagnostics;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>Stable diagnostic projection without compiler or internal rule objects.</summary>
/// <param name="Id">Shared deterministic finding identity.</param>
/// <param name="RuleId">Canonical rule ID.</param>
/// <param name="Severity">Policy-adjusted info, warning or error.</param>
/// <param name="Message">Finding explanation.</param>
/// <param name="Location">Primary source span, when available.</param>
/// <param name="Target">Affected module or symbol.</param>
/// <param name="Evidence">The first supporting facts and source spans in canonical order, capped per finding.</param>
/// <param name="Remediation">Correction guidance.</param>
/// <param name="DocumentationUrl">Canonical rule documentation URL.</param>
/// <param name="Classification">proven, potential or runtimeValidationRequired for ASP and EF rules; null for other rules.</param>
/// <param name="EvidenceCount">Total evidence facts for the finding; Evidence holds at most the requested number of them.</param>
internal sealed record AnalysisDiagnostic(
    string Id,
    string RuleId,
    string Severity,
    string Message,
    SourceLocation? Location,
    DiagnosticTarget Target,
    IReadOnlyList<DiagnosticEvidence> Evidence,
    string Remediation,
    string DocumentationUrl,
    string? Classification = null,
    int EvidenceCount = 0);
