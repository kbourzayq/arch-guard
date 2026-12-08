using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using ArchitectureGuardian.ArchitectureTests.Infrastructure;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace ArchitectureGuardian.ArchitectureTests.Mcp;

/// <summary>Proves analyze_solution stays usable on large solutions.</summary>
/// <remarks>Runs in the non-parallel telemetry collection because workspace loads are counted with a process-wide listener.</remarks>
[Collection("Telemetry")]
public sealed class LargeRepositoryToolTests
{
    private const int Findings = 400;

    /// <summary>Consecutive calls reuse one MSBuild load; a source edit or reload: true loads again.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Consecutive_calls_load_msbuild_once()
    {
        using var fixture = new ArchitectureToolTests.InputFiles();
        var restore = await Repository.Dotnet(TimeSpan.FromSeconds(60), "restore", Path.Combine(fixture.Root, "Input.slnx"),
            "--source", fixture.Root, "--disable-parallel", "--disable-build-servers");
        Assert.True(restore.ExitCode == 0, restore.Output + restore.Error);
        var loads = new ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "ArchitectureGuardian.Analysis",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity => { if (activity.OperationName == "workspace") { loads.Enqueue(activity); } },
        };
        ActivitySource.AddActivityListener(listener);

        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            (await Call(client, Arguments(), token)).Dispose();
            (await Call(client, Arguments(), token)).Dispose();
            Assert.Single(loads);

            await File.WriteAllTextAsync(Path.Combine(fixture.Root, "App", "Added.cs"), "public class Added { }", token);
            (await Call(client, Arguments(), token)).Dispose();
            Assert.Equal(2, loads.Count);

            var reload = Arguments();
            reload["reload"] = true;
            (await Call(client, reload, token)).Dispose();
            Assert.Equal(3, loads.Count);
        }, root: fixture.Root, trusted: true);
    }
    /// <summary>Filters narrow the returned diagnostics, while the gate and counts still cover the full result.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Filters_narrow_diagnostics_without_changing_the_gate()
    {
        using var fixture = await ManyFindingsAsync(20);
        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            async Task<int> CountAsync(string name, string value)
            {
                var arguments = Arguments();
                arguments[name] = value;
                using var response = await Call(client, arguments, token);
                Assert.Equal("failed", response.RootElement.GetProperty("gateOutcome").GetString());
                Assert.Equal(20, response.RootElement.GetProperty("counts").GetProperty("total").GetInt32());
                return response.RootElement.GetProperty("diagnostics").GetArrayLength();
            }

            Assert.Equal(20, await CountAsync("ruleId", "AG005"));
            Assert.Equal(0, await CountAsync("ruleId", "AG001"));
            Assert.Equal(20, await CountAsync("module", "App"));
            Assert.Equal(0, await CountAsync("module", "Library"));
            Assert.Equal(20, await CountAsync("minimumSeverity", "error"));

            var invalid = Arguments();
            invalid["minimumSeverity"] = "fatal";
            Assert.True((await client.CallToolAsync("analyze_solution", invalid, cancellationToken: token)).IsError);
        }, root: fixture.Root, trusted: true);
    }
    /// <summary>Summary mode returns counts per rule and module and no diagnostics.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Summary_counts_findings_per_rule_and_module()
    {
        using var fixture = await ManyFindingsAsync();
        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            var arguments = Arguments();
            arguments["summary"] = true;
            using var summary = await Call(client, arguments, token);
            Assert.Equal(0, summary.RootElement.GetProperty("diagnostics").GetArrayLength());
            Assert.Equal(Findings, summary.RootElement.GetProperty("summary").GetProperty("byRule").GetProperty("AG005").GetInt32());
            Assert.Equal(Findings, summary.RootElement.GetProperty("summary").GetProperty("byModule").GetProperty("App").GetInt32());
        }, root: fixture.Root, trusted: true);
    }
    /// <summary>An oversized result is paged: following nextOffset returns every selected diagnostic exactly once, in order.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Oversized_results_are_paged_without_loss()
    {
        using var fixture = await ManyFindingsAsync();
        await ToolRegistrationTests.WithServer(async (client, token) =>
        {
            var ids = new List<string>();
            int? offset = 0;
            var pages = 0;
            while (offset is { } current)
            {
                var arguments = Arguments();
                arguments["offset"] = current;
                using var page = await Call(client, arguments, token);
                var root = page.RootElement;
                Assert.Equal("completed", root.GetProperty("status").GetString());
                Assert.Equal("failed", root.GetProperty("gateOutcome").GetString());
                Assert.Equal(Findings, root.GetProperty("counts").GetProperty("total").GetInt32());
                Assert.Equal(current, root.GetProperty("offset").GetInt32());
                ids.AddRange(root.GetProperty("diagnostics").EnumerateArray().Select(item => item.GetProperty("id").GetString()!));
                offset = root.GetProperty("nextOffset").ValueKind == JsonValueKind.Null ? null : root.GetProperty("nextOffset").GetInt32();
                Assert.True(offset is null || offset > current);
                pages++;
            }

            Assert.True(pages > 1);
            Assert.Equal(Findings, ids.Count);
            Assert.Equal(Findings, ids.Distinct(StringComparer.Ordinal).Count());

            foreach (var invalid in new[] { -1, Findings + 1 })
            {
                var arguments = Arguments();
                arguments["offset"] = invalid;
                Assert.True((await client.CallToolAsync("analyze_solution", arguments, cancellationToken: token)).IsError);
            }
        }, root: fixture.Root, trusted: true);
    }

    private static async Task<ArchitectureToolTests.InputFiles> ManyFindingsAsync(int findings = Findings)
    {
        var fixture = new ArchitectureToolTests.InputFiles();
        var root = fixture.Root;
        var policy = ArchitectureToolTests.InputFiles.Policy
            .Replace("forbiddenAssemblies: [Forbidden]", "forbiddenNamespaces: [Library.Internal]", StringComparison.Ordinal)
            .Replace("AG006: info", "AG006: info\n  AG005: error", StringComparison.Ordinal);
        await File.WriteAllTextAsync(Path.Combine(root, "policy.yaml"), policy, TestContext.Current.CancellationToken);
        var appProject = Path.Combine(root, "App", "App.csproj");
        await File.WriteAllTextAsync(appProject, (await File.ReadAllTextAsync(appProject, TestContext.Current.CancellationToken)).Replace("</Project>",
            "<ItemGroup><ProjectReference Include=\"../Library/Library.csproj\" /></ItemGroup></Project>", StringComparison.Ordinal),
            TestContext.Current.CancellationToken);
        var range = Enumerable.Range(0, findings).ToArray();
        await File.WriteAllTextAsync(Path.Combine(root, "Library", "Internal.cs"),
            "namespace Library.Internal; " + string.Join(" ", range.Select(index => $"public class T{index} {{ }}")),
            TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(Path.Combine(root, "App", "Use.cs"),
            "public class Use { " + string.Join(" ", range.Select(index => $"public Library.Internal.T{index} F{index};")) + " }",
            TestContext.Current.CancellationToken);
        var restore = await Repository.Dotnet(TimeSpan.FromSeconds(60), "restore", Path.Combine(root, "Input.slnx"),
            "--source", root, "--disable-parallel", "--disable-build-servers");
        Assert.True(restore.ExitCode == 0, restore.Output + restore.Error);
        return fixture;
    }

    private static Dictionary<string, object?> Arguments() => new() { ["inputPath"] = "Input.slnx", ["policyPath"] = "policy.yaml" };

    private static async Task<JsonDocument> Call(McpClient client, Dictionary<string, object?> arguments, CancellationToken token)
    {
        var result = await client.CallToolAsync("analyze_solution", arguments, cancellationToken: token);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        Assert.False(result.IsError, text);
        return JsonDocument.Parse(text);
    }
}
