using ArchitectureGuardian.Core.Diagnostics;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>An operational issue the policy accepts; it does not block completion but is always listed.</summary>
/// <param name="Code">The issue category code, such as compilation-error.</param>
/// <param name="DiagnosticId">The tool diagnostic ID, such as CS0246, or null.</param>
/// <param name="Project">The policy-relative project path, or null.</param>
/// <param name="Message">The issue explanation.</param>
/// <param name="Location">The source range, or null.</param>
/// <param name="Reason">The policy's reason for accepting the gap.</param>
internal sealed record AcceptedCoverageGapItem(string Code, string? DiagnosticId, string? Project, string Message,
    SourceLocation? Location, string Reason);
