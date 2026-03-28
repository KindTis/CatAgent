using CatAgent.Launcher;
using CatAgent.Launcher.Messaging;
using CatAgent.Launcher.Parsing;
using CatAgent.Launcher.Runtime;
using CatAgent.Launcher.State;
using CatAgent.Launcher.Tokens;

return await RunAsync(args);

static async Task<int> RunAsync(string[] args)
{
    const string OverlayPipeName = "catagent-overlay-v1";
    var options = LauncherOptions.Parse(args);
    var stateEngine = new StateEngine(TimeSpan.FromSeconds(5));
    var tokenEstimator = new TokenEstimator();
    var reporter = new ConsoleReporter(Console.Error);
    var runner = new CodexProcessRunner();
    await using var overlayPipeServer = new OverlayPipeServer(OverlayPipeName);
    await overlayPipeServer.StartAsync();
    var overlayPublisher = new OverlayEventPublisher(overlayPipeServer);
    var overlayTracker = new OverlayPublishTracker();
    var syncRoot = new object();
    var executionMode = ExecutionModeSelector.Select(
        Console.IsInputRedirected,
        Console.IsOutputRedirected,
        Console.IsErrorRedirected);
    using var cancellationSource = new CancellationTokenSource();

    ConsoleCancelEventHandler? cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellationSource.Cancel();
    };

    Console.CancelKeyPress += cancelHandler;

    try
    {
        lock (syncRoot)
        {
            stateEngine.OnCodexStarted(DateTimeOffset.Now);
            reporter.ReportState(stateEngine.Current);
            PublishOverlayIfChanged(stateEngine, tokenEstimator, overlayPublisher, overlayTracker, DateTimeOffset.Now);
        }

        int exitCode;
        if (executionMode == CodexExecutionMode.AttachedTerminal)
        {
            exitCode = await runner.RunAttachedAsync(options, cancellationSource.Token);
        }
        else
        {
            var tickTask = RunTickLoopAsync(
                stateEngine,
                tokenEstimator,
                reporter,
                overlayPublisher,
                overlayTracker,
                syncRoot,
                cancellationSource.Token);
            exitCode = await runner.RunAsync(
                options,
                Console.In,
                Console.Out,
                Console.Error,
                onInputChunk: chunk => HandleInputChunk(chunk, stateEngine, tokenEstimator, overlayPublisher, overlayTracker, syncRoot),
                onOutputChunk: chunk => HandleOutputChunk(chunk, stateEngine, tokenEstimator, reporter, overlayPublisher, overlayTracker, syncRoot),
                cancellationToken: cancellationSource.Token);

            cancellationSource.Cancel();
            await tickTask;
        }

        lock (syncRoot)
        {
            stateEngine.OnCodexStopped();
            reporter.ReportState(stateEngine.Current);
            reporter.ReportTotals(tokenEstimator.InputTotal, tokenEstimator.OutputTotal);
            PublishOverlayIfChanged(stateEngine, tokenEstimator, overlayPublisher, overlayTracker, DateTimeOffset.Now);
        }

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

static void HandleInputChunk(
    string chunk,
    StateEngine stateEngine,
    TokenEstimator tokenEstimator,
    OverlayEventPublisher overlayPublisher,
    OverlayPublishTracker overlayTracker,
    object syncRoot)
{
    lock (syncRoot)
    {
        tokenEstimator.AddInput(chunk);
        PublishOverlayIfChanged(stateEngine, tokenEstimator, overlayPublisher, overlayTracker, DateTimeOffset.Now);
    }
}

static void HandleOutputChunk(
    string chunk,
    StateEngine stateEngine,
    TokenEstimator tokenEstimator,
    ConsoleReporter reporter,
    OverlayEventPublisher overlayPublisher,
    OverlayPublishTracker overlayTracker,
    object syncRoot)
{
    lock (syncRoot)
    {
        var plain = AnsiStripper.Strip(chunk);
        tokenEstimator.AddOutput(plain);
        stateEngine.OnOutput(plain, DateTimeOffset.Now);
        reporter.ReportState(stateEngine.Current);
        PublishOverlayIfChanged(stateEngine, tokenEstimator, overlayPublisher, overlayTracker, DateTimeOffset.Now);
    }
}

static async Task RunTickLoopAsync(
    StateEngine stateEngine,
    TokenEstimator tokenEstimator,
    ConsoleReporter reporter,
    OverlayEventPublisher overlayPublisher,
    OverlayPublishTracker overlayTracker,
    object syncRoot,
    CancellationToken cancellationToken)
{
    try
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        AgentState lastReportedState;

        lock (syncRoot)
        {
            lastReportedState = stateEngine.Current;
        }

        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            lock (syncRoot)
            {
                stateEngine.Tick(DateTimeOffset.Now);

                if (stateEngine.Current != lastReportedState)
                {
                    lastReportedState = stateEngine.Current;
                    reporter.ReportState(stateEngine.Current);
                    PublishOverlayIfChanged(stateEngine, tokenEstimator, overlayPublisher, overlayTracker, DateTimeOffset.Now);
                }
            }
        }
    }
    catch (OperationCanceledException)
    {
    }
}

static void PublishOverlayIfChanged(
    StateEngine stateEngine,
    TokenEstimator tokenEstimator,
    OverlayEventPublisher overlayPublisher,
    OverlayPublishTracker tracker,
    DateTimeOffset now)
{
    var currentState = stateEngine.Current;
    var inputTotal = tokenEstimator.InputTotal;
    var outputTotal = tokenEstimator.OutputTotal;

    if (tracker.HasValue &&
        tracker.State == currentState &&
        tracker.InputTotal == inputTotal &&
        tracker.OutputTotal == outputTotal)
    {
        return;
    }

    tracker.HasValue = true;
    tracker.State = currentState;
    tracker.InputTotal = inputTotal;
    tracker.OutputTotal = outputTotal;

    overlayPublisher
        .PublishStateAsync(currentState, inputTotal, outputTotal, now)
        .GetAwaiter()
        .GetResult();
}

sealed class OverlayPublishTracker
{
    public bool HasValue { get; set; }

    public AgentState State { get; set; }

    public int InputTotal { get; set; }

    public int OutputTotal { get; set; }
}
