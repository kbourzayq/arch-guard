#if PORTABLE_POLICY
namespace ArchitectureGuardian.Policy.Documents;
#else
namespace ArchitectureGuardian.Core.Policies;
#endif

/// <summary>Accepts operational issues with one code, optionally only in some projects, for a stated reason.</summary>
/// <remarks>Accepted issues no longer block completion, but every report still lists them with this reason.</remarks>
public sealed class AcceptedIssueCode
{
    /// <summary>Creates a validated acceptance.</summary>
    /// <param name="code">A tool diagnostic ID such as <c>CS0246</c>, or an issue code such as <c>compilation-error</c>; ordinal.</param>
    /// <param name="projects">Project selectors limiting the acceptance, or null/empty to accept the code in every project.</param>
    /// <param name="reason">Why the gap is acceptable; required so every accepted gap is justified in reports.</param>
    /// <exception cref="ArgumentException">The code or reason is blank, or a selector is invalid.</exception>
    public AcceptedIssueCode(string code, IEnumerable<string>? projects, string reason)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("coverage.acceptedIssueCodes: code must be a nonblank string.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException($"coverage.acceptedIssueCodes: '{code}' requires a nonblank reason.", nameof(reason));
        }

        Code = code;
        var selectors = (projects ?? []).ToArray();
        Projects = selectors.Length == 0 ? Array.AsReadOnly(Array.Empty<ProjectPattern>()) : PolicyData.Patterns(selectors);
        Reason = reason;
    }

    /// <summary>Gets the accepted diagnostic ID or issue code.</summary>
    public string Code { get; }

    /// <summary>Gets the selectors limiting the acceptance; empty means every project.</summary>
    public IReadOnlyList<ProjectPattern> Projects { get; }

    /// <summary>Gets the justification shown with each accepted gap.</summary>
    public string Reason { get; }

    /// <summary>Checks whether this acceptance covers an issue.</summary>
    /// <param name="issueCode">The issue's category code.</param>
    /// <param name="diagnosticId">The issue's tool diagnostic ID, or null.</param>
    /// <param name="projectPath">The issue's policy-relative project path, or null when it has none.</param>
    /// <returns>True when a code matches and the project matches a selector, if any selectors are declared.</returns>
    public bool Accepts(string issueCode, string? diagnosticId, string? projectPath) =>
        (string.Equals(diagnosticId, Code, StringComparison.Ordinal) || string.Equals(issueCode, Code, StringComparison.Ordinal))
        && (Projects.Count == 0 || projectPath is not null && Projects.Any(pattern => pattern.IsMatch(projectPath)));
}
