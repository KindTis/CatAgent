using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace CatAgent.Launcher.AppServer;

public sealed class AppServerBootstrapper : IAsyncDisposable
{
    private readonly Process _process;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Task _stdoutPumpTask;
    private readonly Task _stderrPumpTask;

    private AppServerBootstrapper(Process process, Uri endpoint, Task stdoutPumpTask, Task stderrPumpTask)
    {
        _process = process;
        Endpoint = endpoint;
        _stdoutPumpTask = stdoutPumpTask;
        _stderrPumpTask = stderrPumpTask;
    }

    public Uri Endpoint { get; }

    public static async Task<AppServerBootstrapper> StartAsync(
        string codexExecutable,
        TextWriter logWriter,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codexExecutable);
        ArgumentNullException.ThrowIfNull(logWriter);

        var port = AllocateFreeTcpPort();
        var endpoint = new Uri($"ws://127.0.0.1:{port}");
        var startInfo = new ProcessStartInfo
        {
            FileName = codexExecutable,
            UseShellExecute = false,
            RedirectStandardInput = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add("app-server");
        startInfo.ArgumentList.Add("--listen");
        startInfo.ArgumentList.Add(endpoint.ToString());

        var process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true,
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start codex app-server process.");
        }

        var stdoutPumpTask = PumpStreamAsync(process.StandardOutput, logWriter, cancellationToken);
        var stderrPumpTask = PumpStreamAsync(process.StandardError, logWriter, cancellationToken);

        await WaitForReadyAsync(process, endpoint, cancellationToken);

        return new AppServerBootstrapper(process, endpoint, stdoutPumpTask, stderrPumpTask);
    }

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();

        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
        }

        try
        {
            await Task.WhenAll(_stdoutPumpTask, _stderrPumpTask);
        }
        catch
        {
        }

        _process.Dispose();
        _lifetime.Dispose();
    }

    private static int AllocateFreeTcpPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static async Task WaitForReadyAsync(Process process, Uri endpoint, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(TimeSpan.FromSeconds(10));

        while (!linked.IsCancellationRequested)
        {
            if (process.HasExited)
            {
                throw new InvalidOperationException($"codex app-server exited unexpectedly with code {process.ExitCode}.");
            }

            using var socket = new System.Net.WebSockets.ClientWebSocket();
            try
            {
                await socket.ConnectAsync(endpoint, linked.Token);
                await socket.CloseAsync(
                    System.Net.WebSockets.WebSocketCloseStatus.NormalClosure,
                    "ready-check",
                    CancellationToken.None);
                return;
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                await Task.Delay(100, linked.Token);
            }
        }

        throw new TimeoutException("Timed out waiting for codex app-server websocket to become available.");
    }

    private static async Task PumpStreamAsync(
        StreamReader source,
        TextWriter destination,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await source.ReadLineAsync(cancellationToken);
            if (line is null)
            {
                break;
            }

            await destination.WriteLineAsync($"[catagent][app-server] {line}");
        }
    }
}
