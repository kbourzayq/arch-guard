using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Baselines;
using ArchitectureGuardian.Core.Diagnostics;
using ArchitectureGuardian.Core.Rules;

namespace ArchitectureGuardian.Core.Policies;

/// <summary>Evaluates a completed result against an inclusive severity threshold, separately from finding discovery.</summary>
/// <remarks>
/// By default only findings that source evidence proves, including unclassified findings, can fail the gate.
/// Potential and runtime-validation-required findings stay reported at their severity without failing it.
/// </remarks>
public sealed class GatePolicy
{
    /// <summary>Creates a gate; noncompleted coverage always fails and cannot be relaxed by configuration.</summary>
    /// <param name="failOn">The lowest severity that fails the gate.</param>
    /// <param name="failOnPotential">Whether potential and runtime-validation-required findings can also fail the gate.</param>
    /// <exception cref="ArgumentOutOfRangeException">The severity is undefined.</exception>
    public GatePolicy(DiagnosticSeverity failOn = DiagnosticSeverity.Error, bool failOnPotential = false)
    {
        if (!Enum.IsDefined(failOn))
        {
            throw new ArgumentOutOfRangeException(nameof(failOn));
        }

        FailOn = failOn;
        FailOnPotential = failOnPotential;
    }

    /// <summary>Gets the inclusive failure threshold.</summary>
    public DiagnosticSeverity FailOn { get; }

    /// <summary>Gets whether findings that static analysis cannot confirm also fail at the threshold.</summary>
    public bool FailOnPotential { get; }

    /// <summary>Checks coverage and diagnostic severity without modifying the result or evaluating rules.</summary>
    /// <param name="result">The analysis result with severity policy already applied.</param>
    /// <returns>True only for completed analysis without gating diagnostics at or above the threshold.</returns>
    /// <exception cref="ArgumentNullException">The result is null.</exception>
    public bool Passes(AnalysisResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsComplete && !result.Diagnostics.Any(Fails);
    }

    /// <summary>Checks completed coverage and the severity of new findings, retaining existing debt for reporting.</summary>
    /// <param name="comparison">The current analysis classified against an explicit baseline.</param>
    /// <returns>True only for completed analysis without new gating findings at or above the threshold.</returns>
    public bool PassesNewFindings(BaselineComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        return comparison.Analysis.IsComplete && !comparison.New.Any(Fails);
    }

    private bool Fails(Diagnostic diagnostic) => diagnostic.Severity >= FailOn
        && (FailOnPotential || diagnostic.Violation.Classification is null or ViolationClassification.Proven);
}
