using ArchitectureGuardian.Core.Canonicalization;
using ArchitectureGuardian.Core.Diagnostics;

namespace ArchitectureGuardian.Core.Analysis;

/// <summary>Describes an operational problem that prevents full analysis coverage.</summary>
/// <remarks>
/// Loading failures and missing context belong here rather than in rule diagnostics,
/// so consumers can distinguish an unavailable analysis from a completed policy evaluation.
/// </remarks>
public sealed record AnalysisIssue
{
    /// <summary>Creates an operational issue with optional rule and source context.</summary>
    /// <param name="code">A stable code that consumers can use to identify the kind of problem.</param>
    /// <param name="message">An explanation that helps the caller understand or resolve the problem.</param>
    /// <param name="ruleId">The affected rule ID, or <see langword="null"/> for a problem outside a specific rule.</param>
    /// <param name="location">The relevant source range, when one can be established.</param>
    /// <param name="project">The affected project path, when the problem belongs to one project.</param>
    /// <param name="diagnosticId">The originating tool diagnostic identifier, such as a compiler error code.</param>
    /// <param name="detail">Operator diagnostics such as an unexpected exception's full text and stack trace.</param>
    /// <exception cref="ArgumentException">A required value, or a supplied optional identifier, is blank.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is null.</exception>
    public AnalysisIssue(string code, string message, string? ruleId = null, SourceLocation? location = null,
        string? project = null, string? diagnosticId = null, string? detail = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        if (ruleId is not null) { ArgumentException.ThrowIfNullOrWhiteSpace(ruleId); }
        if (project is not null) { ArgumentException.ThrowIfNullOrWhiteSpace(project); }
        if (diagnosticId is not null) { ArgumentException.ThrowIfNullOrWhiteSpace(diagnosticId); }

        Code = code;
        Message = message;
        RuleId = ruleId;
        Location = location;
        Project = project;
        DiagnosticId = diagnosticId;
        Detail = string.IsNullOrWhiteSpace(detail) ? null : detail;
    }

    /// <summary>Gets the machine-readable category of the operational problem.</summary>
    public string Code { get; }

    /// <summary>Gets the explanation of the problem and any available recovery context.</summary>
    public string Message { get; }

    /// <summary>Gets the affected rule ID, or <see langword="null"/> for an issue outside a specific rule.</summary>
    public string? RuleId { get; }

    /// <summary>Gets the relevant source range, or <see langword="null"/> when unavailable.</summary>
    public SourceLocation? Location { get; }

    /// <summary>Gets the affected project path, or <see langword="null"/> when the problem is not project-specific.</summary>
    public string? Project { get; }

    /// <summary>Gets the originating tool diagnostic identifier, such as <c>CS0246</c>, or <see langword="null"/>.</summary>
    public string? DiagnosticId { get; }

    /// <summary>Gets operator diagnostics, such as a stack trace, or <see langword="null"/>.</summary>
    /// <remarks>Hosts write it to their error or log stream; reports and protocol payloads omit it.</remarks>
    public string? Detail { get; }

    internal string SortKey => CanonicalData.Encode(Code, RuleId, Location?.CanonicalKey, Message);
}
