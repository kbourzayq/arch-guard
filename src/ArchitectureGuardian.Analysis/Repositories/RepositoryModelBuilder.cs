using System.Globalization;
using ArchitectureGuardian.Analysis.Workspaces;
using ArchitectureGuardian.Core.Analysis;
using ArchitectureGuardian.Core.Policies;
using ArchitectureGuardian.Core.Repositories;
using Microsoft.CodeAnalysis;

namespace ArchitectureGuardian.Analysis.Repositories;

/// <summary>Converts a loaded workspace into immutable Core data without retaining compiler or workspace objects.</summary>
public sealed class RepositoryModelBuilder
{
    /// <summary>Normalizes all available source projects and resolves policy ownership without improving loading coverage.</summary>
    /// <param name="workspace">The owned workspace result, which must remain undisposed until this call completes.</param>
    /// <param name="policyDirectory">The base directory for policy selectors and every project/input identity.</param>
    /// <param name="policy">The validated architecture policy.</param>
    /// <param name="cancellationToken">Cooperative cancellation during project and declaration traversal.</param>
    /// <returns>A neutral model and aggregate coverage; invalid mappings or paths produce explanatory incomplete results.</returns>
    /// <exception cref="ArgumentException">The policy directory is blank.</exception>
    /// <exception cref="ArgumentNullException">A required input is null.</exception>
    public async Task<RepositoryBuildResult> BuildAsync(WorkspaceLoadResult workspace, string policyDirectory,
        ArchitecturePolicy policy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(policy);
        var result = await BuildInventoryAsync(workspace, policyDirectory, cancellationToken).ConfigureAwait(false);
        if (result.Inventory is not { } inventory) { return new(null, result.Status, result.Issues); }
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new(new RepositoryModel(inventory.Id, policy, inventory.Projects), result.Status, result.Issues);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new(null, AnalysisStatus.Cancelled, result.Issues);
        }
        catch (ArgumentException exception)
        {
            return new(null, result.Status == AnalysisStatus.Failed ? AnalysisStatus.Failed : AnalysisStatus.Incomplete,
                result.Issues.Append(new AnalysisIssue("repository-mapping-invalid", exception.Message)));
        }
    }

    /// <summary>Normalizes verified declarations without requiring or fabricating architecture policy.</summary>
    /// <param name="workspace">Owned workspace and its explicit coverage.</param>
    /// <param name="policyDirectory">Root for portable project and source identities.</param>
    /// <param name="cancellationToken">Cooperative normalization cancellation.</param>
    /// <returns>Available declarations and combined coverage, without ownership inference.</returns>
    public async Task<RepositoryInventoryResult> BuildInventoryAsync(WorkspaceLoadResult workspace, string policyDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyDirectory);
        var root = Path.GetFullPath(policyDirectory);
        var issues = workspace.Issues.ToList();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (workspace.Status == AnalysisStatus.Cancelled)
            {
                return new(null, AnalysisStatus.Cancelled, issues);
            }

            if (workspace.Solution is not { } solution)
            {
                issues.Add(new("repository-workspace-unavailable", "Repository normalization requires an available workspace."));
                return new(null, workspace.Status == AnalysisStatus.Failed ? AnalysisStatus.Failed : AnalysisStatus.Incomplete, issues);
            }

            var inputPath = RelativePath(root, workspace.InputPath);
            var projects = new List<RepositoryProject>();
            foreach (var project in solution.Projects.OrderBy(project => project.FilePath, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (project.FilePath is null || project.Language != LanguageNames.CSharp)
                {
                    issues.Add(new("repository-project-unsupported", $"Project '{project.Name}' has no supported C# project path."));
                    continue;
                }

                var projectPath = RelativePath(root, project.FilePath);
                var compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);
                if (compilation is null)
                {
                    issues.Add(new("repository-compilation-unavailable", $"Project '{projectPath}' has no compilation to normalize."));
                    continue;
                }

                var generatedFiles = await GeneratedFilesAsync(project, cancellationToken).ConfigureAwait(false);
                var namespaces = new List<RepositoryNamespace>();
                AddNamespace(compilation.Assembly.GlobalNamespace, "", projectPath, root, generatedFiles, namespaces, cancellationToken);
                projects.Add(new(projectPath, project.Name, new(projectPath, compilation.Assembly.Name, namespaces)));
            }

            cancellationToken.ThrowIfCancellationRequested();
            var model = new RepositoryInventory(inputPath, projects);
            cancellationToken.ThrowIfCancellationRequested();
            var status = workspace.Status == AnalysisStatus.Failed ? AnalysisStatus.Failed
                : issues.Count == 0 ? AnalysisStatus.Completed : AnalysisStatus.Incomplete;
            return new(model, status, issues);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new(null, AnalysisStatus.Cancelled, issues);
        }
        catch (ArgumentException exception)
        {
            issues.Add(new("repository-mapping-invalid", exception.Message));
            return new(null, workspace.Status == AnalysisStatus.Failed ? AnalysisStatus.Failed : AnalysisStatus.Incomplete, issues);
        }
        catch (Exception exception)
        {
            issues.Add(new("repository-normalization-failed", $"{exception.GetType().Name}: {exception.Message}", detail: exception.ToString()));
            return new(null, AnalysisStatus.Failed, issues);
        }
    }

    private static void AddNamespace(INamespaceSymbol symbol, string name, string projectPath, string root,
        IReadOnlyDictionary<SyntaxTree, RepositoryGeneratedFile> generatedFiles, List<RepositoryNamespace> namespaces,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var types = new List<RepositoryType>();
        foreach (var type in symbol.GetTypeMembers())
        {
            AddType(type, projectPath, root, generatedFiles, types, cancellationToken);
        }

        namespaces.Add(new(projectPath, name, types));
        foreach (var child in symbol.GetNamespaceMembers())
        {
            var childName = name.Length == 0 ? child.Name : name + "." + child.Name;
            AddNamespace(child, childName, projectPath, root, generatedFiles, namespaces, cancellationToken);
        }
    }

    private static void AddType(INamedTypeSymbol symbol, string projectPath, string root,
        IReadOnlyDictionary<SyntaxTree, RepositoryGeneratedFile> generatedFiles, List<RepositoryType> types,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (symbol.IsImplicitlyDeclared)
        {
            return;
        }

        types.Add(NormalizeType(symbol, projectPath, root, generatedFiles));
        foreach (var nested in symbol.GetTypeMembers())
        {
            AddType(nested, projectPath, root, generatedFiles, types, cancellationToken);
        }
    }

    // Both normalization and dependency extraction must use exactly the same scoped declaration identity.
    internal static RepositoryType NormalizeType(INamedTypeSymbol symbol, string projectPath, string root,
        IReadOnlyDictionary<SyntaxTree, RepositoryGeneratedFile> generatedFiles)
    {
        symbol = symbol.OriginalDefinition;
        var names = new Stack<string>();
        string? declaringFile = null;
        RepositoryGeneratedFile? generatedFile = null;
        var isPublic = true;
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            names.Push(current.Name + (current.Arity == 0 ? "" : "`" + current.Arity.ToString(CultureInfo.InvariantCulture)));
            isPublic &= current.DeclaredAccessibility == Accessibility.Public;
            if (current.IsFileLocal)
            {
                var tree = current.DeclaringSyntaxReferences.First().SyntaxTree;
                generatedFiles.TryGetValue(tree, out generatedFile);
                declaringFile = generatedFile is null ? RelativePath(root, tree.FilePath) : null;
            }
        }

        var namespaceName = NamespaceName(symbol.ContainingNamespace);
        var qualifiedName = (namespaceName.Length == 0 ? "" : namespaceName + ".") + string.Join("+", names);
        var kind = symbol.TypeKind switch
        {
            TypeKind.Class => RepositoryTypeKind.Class,
            TypeKind.Struct => RepositoryTypeKind.Struct,
            TypeKind.Interface => RepositoryTypeKind.Interface,
            TypeKind.Enum => RepositoryTypeKind.Enum,
            TypeKind.Delegate => RepositoryTypeKind.Delegate,
            _ => throw new ArgumentException($"Unsupported source type '{qualifiedName}'."),
        };
        return new(projectPath, namespaceName, qualifiedName, kind, isPublic, declaringFile, generatedFile);
    }

    internal static string NamespaceName(INamespaceSymbol symbol)
    {
        var names = new Stack<string>();
        for (var current = symbol; !current.IsGlobalNamespace; current = current.ContainingNamespace)
        {
            names.Push(current.Name);
        }

        return string.Join(".", names);
    }

    internal static async Task<IReadOnlyDictionary<SyntaxTree, RepositoryGeneratedFile>> GeneratedFilesAsync(Project project,
        CancellationToken cancellationToken)
    {
        var generators = project.AnalyzerReferences.SelectMany(reference => reference.GetGenerators(project.Language))
            .Select(generator => generator.GetGeneratorType())
            .Select(type => (Assembly: type.Assembly.GetName().Name
                    ?? throw new ArgumentException("A source generator must have an assembly name."),
                Type: type.FullName ?? throw new ArgumentException("A source generator must have a full type name.")))
            .Distinct().ToArray();
        var files = new Dictionary<SyntaxTree, RepositoryGeneratedFile>();
        foreach (var document in await project.GetSourceGeneratedDocumentsAsync(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hint = document.HintName.Replace('\\', '/');
            var path = document.FilePath?.Replace('\\', '/');
            // Roslyn 5.0 keeps document generator identity internal. Match its logical assembly/type/hint
            // suffix to registered generators, discarding the configuration-dependent output prefix entirely.
            var matches = generators.Where(generator => path is not null &&
                (path == $"{generator.Assembly}/{generator.Type}/{hint}"
                    || path.EndsWith($"/{generator.Assembly}/{generator.Type}/{hint}", StringComparison.Ordinal))).ToArray();
            if (matches.Length != 1)
            {
                throw new ArgumentException($"Generated hint '{hint}' must resolve to exactly one registered generator.");
            }

            var tree = await document.GetSyntaxTreeAsync(cancellationToken).ConfigureAwait(false)
                ?? throw new ArgumentException($"Generated hint '{hint}' has no syntax tree.");
            files.Add(tree, new(matches[0].Assembly, matches[0].Type, hint));
        }

        return files;
    }

    internal static string RelativePath(string root, string path)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException($"Workspace path '{path}' must be absolute before normalization.");
        }

        var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
        try
        {
            return ProjectPattern.NormalizeIdentity(relative);
        }
        catch (ArgumentException exception)
        {
            throw new ArgumentException($"Path '{relative}' cannot be represented relative to the policy directory. Place the policy above every input, " +
                $"project and authored file-local source file. {exception.Message}", exception);
        }
    }
}
