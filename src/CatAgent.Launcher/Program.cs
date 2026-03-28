using CatAgent.Launcher;
using CatAgent.Launcher.Parsing;
using CatAgent.Launcher.Runtime;
using CatAgent.Launcher.State;
using CatAgent.Launcher.Tokens;

return await RunAsync(args);

static async Task<int> RunAsync(string[] args)
{
    var options = LauncherOptions.Parse(args);
    var stateEngine = new StateEngine(TimeSpan.FromSeconds(5));
    var tokenEstimator = new TokenEstimator();
    var reporter = new ConsoleReporter(Console.Error);
    var runner = new CodexProcessRunner();
    using var cancellationSource = new CancellationTokenSource();

    ConsoleCancelEventHandler? cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellationSource.Cancel();
    };

    Console.CancelKeyPress += cancelHandler;

    try
    {
        stateEngine.OnCodexStarted(DateTimeOffset.Now);
        reporter.ReportState(stateEngine.Current);

        var tickTask = RunTickLoopAsync(stateEngine, reporter, cancellationSource.Token);
        var exitCode = await runner.RunAsync(
            options,
            Console.In,
            Console.Out,
            Console.Error,
            onInputChunk: chunk => tokenEstimator.AddInput(chunk),
            onOutputChunk: chunk => HandleOutputChunk(chunk, stateEngine, tokenEstimator, reporter),
            cancellationToken: cancellationSource.Token);

        cancellationSource.Cancel();
        await tickTask;

        stateEngine.OnCodexStopped();
        reporter.ReportState(stateEngine.Current);
        reporter.ReportTotals(tokenEstimator.InputTotal, tokenEstimator.OutputTotal);

        return exitCode;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"[catagent] failed to run codex: {exception.Message}");
        return 127;
    }
    finally
    {
        Console.CancelKeyPress -= cancelHandler;
    }
}

static void HandleOutputChunk(
    string chunk,
    StateEngine stateEngine,
    TokenEstimator tokenEstimator,
    ConsoleReporter reporter)
{
    var plain = AnsiStripper.Strip(chunk);
    tokenEstimator.AddOutput(plain);
    stateEngine.OnOutput(plain, DateTimeOffset.Now);
    reporter.ReportState(stateEngine.Current);
}

static async Task RunTickLoopAsync(
    StateEngine stateEngine,
    ConsoleReporter reporter,
    CancellationToken cancellationToken)
{
    try
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        var lastReportedState = stateEngine.Current;

        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            stateEngine.Tick(DateTimeOffset.Now);

            if (stateEngine.Current != lastReportedState)
            {
                lastReportedState = stateEngine.Current;
                reporter.ReportState(stateEngine.Current);
            }
        }
    }
    catch (OperationCanceledException)
    {
    }
}
