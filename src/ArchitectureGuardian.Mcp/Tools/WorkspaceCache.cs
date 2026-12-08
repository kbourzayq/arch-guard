using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ArchitectureGuardian.Analysis.Orchestration;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Policies;

namespace ArchitectureGuardian.Mcp.Tools;

/// <summary>Keeps one completed MSBuild workspace warm between analyze_solution calls and reloads it when sources change.</summary>
/// <remarks>
/// Calls are serialized so a workspace is never replaced while another call reads it. Only completed loads are kept;
/// incomplete, failed or cancelled loads are disposed so the next call retries.
/// </remarks>
internal sealed class WorkspaceCache : IDisposable
{
    // Build output and tool state change on every build without changing the analyzed sources.
    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase) { "bin", "obj", ".git", ".vs", ".idea", "node_modules" };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WorkspaceLoadResult? _workspace;
    private string? _key;

    /// <summary>Analyzes with the warm workspace, loading MSBuild only when the request, the sources or <paramref name="reload"/> require it.</summary>
    /// <param name="request">Input, trust and build context; any difference from the cached request reloads.</param>
    /// <param name="policyDirectory">Policy directory, which contains the input and projects and is scanned for source changes.</param>
    /// <param name="policy">Validated policy for this call; policies are never cached.</param>
    /// <param name="reload">Whether to discard the warm workspace even if no change was detected.</param>
    /// <param name="cancellationToken">Cancellation of waiting, loading and analysis.</param>
    /// <returns>The shared analysis result.</returns>
    public async Task<AnalysisResult> AnalyzeAsync(WorkspaceLoadRequest request, string policyDirectory, ArchitecturePolicy policy,
        bool reload, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var key = string.Join("\u001f", policyDirectory, request.InputPath, request.IsTrusted, request.Configuration, request.TargetFramework,
                Stamp(policyDirectory, cancellationToken));
            if (reload || _workspace is null || !string.Equals(key, _key, StringComparison.Ordinal))
            {
                Evict();
                var loaded = await new MSBuildWorkspaceLoader().LoadAsync(request, cancellationToken).ConfigureAwait(false);
                if (loaded.Status != AnalysisStatus.Completed)
                {
                    using (loaded)
                    {
                        return await new SolutionAnalysisService().AnalyzeLoadedAsync(loaded, policyDirectory, policy, cancellationToken).ConfigureAwait(false);
                    }
                }

                (_workspace, _key) = (loaded, key);
            }

            return await new SolutionAnalysisService().AnalyzeLoadedAsync(_workspace, policyDirectory, policy, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Releases the warm workspace.</summary>
    public void Dispose()
    {
        Evict();
        _gate.Dispose();
    }

    private void Evict()
    {
        _workspace?.Dispose();
        (_workspace, _key) = (null, null);
    }

    /// <summary>Hashes every file's path, size and write time below the policy directory, plus restore outputs.</summary>
    /// <remarks>shortcut: files outside the policy directory (a parent Directory.Build.props, the NuGet cache) are not watched; callers pass reload: true after
    /// changing them.</remarks>
    private static string Stamp(string root, CancellationToken cancellationToken)
    {
        var entries = new List<string>();
        var pending = new Stack<string>([root]);
        while (pending.TryPop(out var directory))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (!IgnoredDirectories.Contains(Path.GetFileName(child))) { pending.Push(child); }
                else if (string.Equals(Path.GetFileName(child), "obj", StringComparison.OrdinalIgnoreCase))
                {
                    // A restore changes package references through project.assets.json.
                    var assets = Path.Combine(child, "project.assets.json");
                    if (File.Exists(assets)) { entries.Add(Entry(root, new FileInfo(assets))); }
                }
            }

            entries.AddRange(Directory.EnumerateFiles(directory).Select(file => Entry(root, new FileInfo(file))));
        }

        entries.Sort(StringComparer.Ordinal);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', entries))));
    }

    private static string Entry(string root, FileInfo file) => string.Join("\u001f", Path.GetRelativePath(root, file.FullName),
        file.Length.ToString(CultureInfo.InvariantCulture), file.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture));
}
