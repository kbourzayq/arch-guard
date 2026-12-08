using ArchitectureGuardian.Analyzers.Policies;
using ArchitectureGuardian.Policy.Documents;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace ArchitectureGuardian.Analyzers.Tests;

/// <summary>Verifies compiler hosts parse a policy once and reparse when the policy or a pack manifest changes.</summary>
public sealed class PolicyCacheTests
{
    private const string Policy = "version: 1\nextends:\n  - pack: team\n    version: 1.0.0\n    path: packs/team\n"
        + "modules:\n  - id: Orders\n    projects: [Orders/*.csproj]\n  - id: Billing\n    projects: [Billing/*.csproj]\n";

    /// <summary>Unchanged inputs reuse the composed document; a pack or policy edit produces a new one.</summary>
    [Fact]
    public void Unchanged_inputs_reuse_the_document_and_edits_reparse()
    {
        // A unique root keeps parallel tests from replacing this path's cache entry.
        var root = Path.Combine(Path.GetTempPath(), "archguard-cache-" + Guid.NewGuid().ToString("N"));
        var policy = new Text(Path.Combine(root, "architecture.guardian.yaml"), Policy);
        var token = TestContext.Current.CancellationToken;

        var first = CompilerPolicy.ParseDocument(policy, [policy, Pack(root, "warning")], token);
        Assert.Same(first, CompilerPolicy.ParseDocument(policy, [policy, Pack(root, "warning")], token));

        var packEdited = CompilerPolicy.ParseDocument(policy, [policy, Pack(root, "error")], token);
        Assert.NotSame(first, packEdited);
        Assert.Equal(PolicySeverity.Error, packEdited.Rules["AG002"]);

        var policyEdited = new Text(policy.Path, Policy + "gate:\n  failOn: warning\n");
        var reparsed = CompilerPolicy.ParseDocument(policyEdited, [policyEdited, Pack(root, "error")], token);
        Assert.NotSame(packEdited, reparsed);
        Assert.Equal(PolicySeverity.Warning, reparsed.FailOn);
    }

    private static Text Pack(string root, string severity) => new(Path.Combine(root, "packs", "team", "pack.yaml"), $"""
        manifest: 1
        id: team
        version: 1.0.0
        requires:
          policySchema: 1
          engine: 0.1.0
        rules:
          AG002: {severity}
        layers:
          - id: Application
            projects: [Orders/*.csproj]
          - id: Infrastructure
            projects: [Billing/*.csproj]
        """);

    /// <summary>An in-memory AdditionalFile.</summary>
    /// <param name="path">The file path.</param>
    /// <param name="text">The file content.</param>
    private sealed class Text(string path, string text) : AdditionalText
    {
        /// <inheritdoc/>
        public override string Path { get; } = path;

        /// <inheritdoc/>
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
    }
}
