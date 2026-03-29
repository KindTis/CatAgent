using CatAgent.Launcher.Runtime;
using CatAgent.Launcher.State;
using CatAgent.Launcher.Messaging;
using CatAgent.Contracts;
using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text.Json;

namespace CatAgent.Launcher.Tests;

public class SmokeTests
{
    [Fact]
    public async Task CodexProcessRunner_ForwardsInputOutputAndError()
    {
        var runner = new CodexProcessRunner();
        var options = new LauncherOptions
        {
            Executable = "powershell.exe",
            CodexHome = @"C:\temp\codex-home-test",
            CodexArgs = new[]
            {
                "-NoProfile",
                "-Command",
                "$text = [Console]::In.ReadToEnd(); [Console]::Out.Write('out:' + $text); [Console]::Error.Write('err:' + $text)"
            },
        };

        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var input = new StringReader("hello");
        var inputChunks = new ConcurrentQueue<string>();
        var outputChunks = new ConcurrentQueue<string>();

        var exitCode = await runner.RunAsync(
            options,
            input,
            stdout,
            stderr,
            onInputChunk: chunk => inputChunks.Enqueue(chunk),
            onOutputChunk: chunk => outputChunks.Enqueue(chunk),
            cancellationToken: CancellationToken.None);

        Assert.Equal(0, exitCode);
        Assert.Contains("hello", string.Concat(inputChunks));
        Assert.Contains("out:hello", stdout.ToString());
        Assert.Contains("err:hello", stderr.ToString());
        Assert.Contains("out:hello", string.Concat(outputChunks));
        Assert.Contains("err:hello", string.Concat(outputChunks));
    }

    [Fact]
    public void ConsoleReporter_ReportsStateAndTotals()
    {
        var writer = new StringWriter();
        var reporter = new ConsoleReporter(writer);

        reporter.ReportState(AgentState.Working);
        reporter.ReportTotals(3, 5);

        var output = writer.ToString();

        Assert.Contains("working", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("input=3", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("output=5", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OverlayEventPublisher_PublishesStateSnapshotToPipe()
    {
        var pipeName = $"catagent-overlay-smoke-{Guid.NewGuid():N}";
        await using var server = new OverlayPipeServer(pipeName);
        await server.StartAsync();
        var publisher = new OverlayEventPublisher(server);

        var now = DateTimeOffset.Parse("2026-03-29T11:22:33+09:00");
        await publisher.PublishStateAsync(AgentState.Working, tokenInTotal: 7, tokenOutTotal: 9, now);

        await using var client = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.In,
            PipeOptions.Asynchronous);
        await client.ConnectAsync(2_000);

        using var reader = new StreamReader(client);
        var line = await reader.ReadLineAsync();
        Assert.NotNull(line);

        var payload = JsonSerializer.Deserialize<OverlayEventMessage>(line!);
        Assert.NotNull(payload);
        Assert.Equal(OverlayState.Active, payload!.State);
        Assert.Equal(7, payload.TokenInTotal);
        Assert.Equal(9, payload.TokenOutTotal);
        Assert.Equal("state", payload.Type);
    }
}
