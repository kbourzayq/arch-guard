using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Canonicalization;

namespace ArchitectureGuardian.Core.Baselines;

/// <summary>An immutable, versioned inventory of explicitly accepted findings.</summary>
public sealed class BaselineSnapshot
{
    /// <summary>Gets the supported persistence and fingerprint schema version.</summary>
    public const int SchemaVersion = 2;
    /// <summary>Gets the previous schema version, still loaded and matched by its own fingerprint.</summary>
    public const int LegacySchemaVersion = 1;

    /// <summary>Snapshots entries in deterministic fingerprint order; duplicates remain visible as ambiguous matches.</summary>
    /// <param name="entries">Accepted findings; an empty inventory is valid.</param>
    /// <param name="version">The schema version whose fingerprint identifies entries.</param>
    /// <exception cref="ArgumentOutOfRangeException">The version is not supported.</exception>
    public BaselineSnapshot(IEnumerable<BaselineEntry> entries, int version = SchemaVersion)
    {
        if (version is not (SchemaVersion or LegacySchemaVersion))
        {
            throw new ArgumentOutOfRangeException(nameof(version), version, "Unsupported baseline schema version.");
        }

        Version = version;
        Entries = CanonicalData.Snapshot(entries, KeyOf);
    }

    /// <summary>Gets the schema version whose fingerprint identifies entries.</summary>
    public int Version { get; }

    /// <summary>Gets the immutable entries, including duplicates rather than silently collapsing ambiguity.</summary>
    public IReadOnlyList<BaselineEntry> Entries { get; }

    /// <summary>Gets the fingerprint an entry is matched by under this snapshot's schema version.</summary>
    /// <param name="entry">An accepted or current finding identity.</param>
    public string KeyOf(BaselineEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return Version == LegacySchemaVersion ? entry.LegacyFingerprint : entry.Fingerprint;
    }

    /// <summary>Captures a complete analysis for an explicit baseline update.</summary>
    /// <param name="result">The complete result, regardless of its severity gate outcome.</param>
    /// <exception cref="InvalidOperationException">Analysis is incomplete, failed or cancelled.</exception>
    public static BaselineSnapshot Capture(AnalysisResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (!result.IsComplete)
        {
            throw new InvalidOperationException("Cannot update a baseline without completed analysis.");
        }

        return new(result.Diagnostics.Select(BaselineEntry.FromDiagnostic));
    }
}
