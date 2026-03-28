using CatAgent.Launcher;
using CatAgent.Launcher.AppServer;
using CatAgent.Launcher.Messaging;
using CatAgent.Launcher.Parsing;
using CatAgent.Launcher.Runtime;
using CatAgent.Launcher.State;
using CatAgent.Launcher.Tokens;
using CatAgent.Contracts;
using System.Diagnostics;
using System.IO;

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
    AppServerBootstrapper? appServerBootstrapper = null;
    Task? appServerTask = null;
    Process? overlayProcess = null;

    ConsoleCancelEventHandler? cancelHandler = (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellationSource.Cancel();
    };

    Console.CancelKeyPress += cancelHandler;

    try
    {
        overlayProcess = TryLaunchOverlayProcess(Console.Error);

        try
        {
            appServerBootstrapper = await AppServerBootstrapper.StartAsync(
                options.Executable,
                Console.Error,
                cancellationSource.Token);
            options = new LauncherOptions
            {
                Executable = options.Executable,
                CodexArgs = BuildRemoteCodexArgs(options.CodexArgs, appServerBootstrapper.Endpoint),
            };

            var appServerAdapter = new AppServerEventAdapter();
            appServerTask = appServerAdapter.RunAsync(
                appServerBootstrapper.Endpoint,
                message =>
                {
                    lock (syncRoot)
                    {
                        overlayPublisher.PublishAsync(message).GetAwaiter().GetResult();
                        SyncOverlayTracker(tracker: overlayTracker, message);
                    }
                },
                cancellationSource.Token);
        }
        catch (Exception appServerError)
        {
            Console.Error.WriteLine($"[catagent] app-server disabled: {appServerError.Message}");
        }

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
        cancellationSource.Cancel();
        if (appServerTask is not null)
        {
            try
            {
                await appServerTask;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception appServerError)
            {
                Console.Error.WriteLine($"[catagent] app-server stream stopped: {appServerError.Message}");
            }
        }

        if (appServerBootstrapper is not null)
        {
            await appServerBootstrapper.DisposeAsync();
        }

        TryStopProcess(overlayProcess);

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

static IReadOnlyList<string> BuildRemoteCodexArgs(IReadOnlyList<string> codexArgs, Uri appServerEndpoint)
{
    if (HasRemoteArgument(codexArgs))
    {
        return codexArgs.ToArray();
    }

    var args = new List<string>(codexArgs.Count + 2)
    {
        "--remote",
        appServerEndpoint.ToString(),
    };
    args.AddRange(codexArgs);
    return args;
}

static bool HasRemoteArgument(IReadOnlyList<string> codexArgs)
{
    for (var index = 0; index < codexArgs.Count; index++)
    {
        var arg = codexArgs[index];
        if (string.Equals(arg, "--remote", StringComparison.Ordinal))
        {
            return true;
        }

        if (arg.StartsWith("--remote=", StringComparison.Ordinal))
        {
            return true;
        }
    }

    return false;
}

static void SyncOverlayTracker(OverlayPublishTracker tracker, OverlayEventMessage message)
{
    tracker.HasValue = true;
    tracker.State = message.State switch
    {
        OverlayState.Active => AgentState.Working,
        OverlayState.Idle => AgentState.Idle,
        _ => AgentState.Disconnected,
    };
    tracker.InputTotal = message.TokenInTotal;
    tracker.OutputTotal = message.TokenOutTotal;
}

static Process? TryLaunchOverlayProcess(TextWriter log)
{
    ArgumentNullException.ThrowIfNull(log);

    try
    {
        var overlayPath = Path.Combine(AppContext.BaseDirectory, "CatAgent.Overlay.exe");
        if (!File.Exists(overlayPath))
        {
            log.WriteLine("[catagent] overlay executable not found, skipping overlay auto-launch.");
            return null;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = overlayPath,
            WorkingDirectory = Path.GetDirectoryName(overlayPath) ?? AppContext.BaseDirectory,
            UseShellExecute = true,
        };

        return Process.Start(startInfo);
    }
    catch (Exception error)
    {
        log.WriteLine($"[catagent] failed to launch overlay: {error.Message}");
        return null;
    }
}

static void TryStopProcess(Process? process)
{
    if (process is null)
    {
        return;
    }

    try
    {
        if (!process.HasExited)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit(2_000);
        }
    }
    catch
    {
    }
    finally
    {
        process.Dispose();
    }
}

sealed class OverlayPublishTracker
{
    public bool HasValue { get; set; }

    public AgentState State { get; set; }

    public int InputTotal { get; set; }

    public int OutputTotal { get; set; }
}
