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

    private static Dictionary<string, object?> Arguments() => new() { ["inputPath"] = "Input.slnx", ["policyPath"] = "policy.yaml" };

    private static async Task<JsonDocument> Call(McpClient client, Dictionary<string, object?> arguments, CancellationToken token)
    {
        var result = await client.CallToolAsync("analyze_solution", arguments, cancellationToken: token);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        Assert.False(result.IsError, text);
        return JsonDocument.Parse(text);
    }
}
