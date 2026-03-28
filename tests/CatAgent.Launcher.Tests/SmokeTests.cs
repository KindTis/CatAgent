using CatAgent.Launcher.Runtime;
using CatAgent.Launcher.State;
using System.Collections.Concurrent;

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
}
