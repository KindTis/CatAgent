using CatAgent.Contracts;
using System.IO.Pipes;
using System.Text.Json;

namespace CatAgent.Launcher.Messaging;

public sealed class OverlayPipeServer : IAsyncDisposable
{
    private readonly string _pipeName;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly object _syncRoot = new();
    private Task? _acceptLoopTask;
    private string? _latestLine;
    private StreamWriter? _currentWriter;
    private bool _started;

    public OverlayPipeServer(string pipeName)
    {
        _pipeName = pipeName;
        _jsonOptions = new JsonSerializerOptions();
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        lock (_syncRoot)
        {
            if (_started)
            {
                return Task.CompletedTask;
            }

            _started = true;
            _acceptLoopTask = Task.Run(() => AcceptLoopAsync(_lifetimeCts.Token), CancellationToken.None);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        return Task.CompletedTask;
    }

    public async Task PublishAsync(OverlayEventMessage message, CancellationToken cancellationToken = default)
    {
        var line = JsonSerializer.Serialize(message, _jsonOptions);
        StreamWriter? writer;

        lock (_syncRoot)
        {
            _latestLine = line;
            writer = _currentWriter;
        }

        if (writer is null)
        {
            return;
        }

        try
        {
            await writer.WriteLineAsync(line);
            await writer.FlushAsync(cancellationToken);
        }
        catch (IOException)
        {
            lock (_syncRoot)
            {
                if (ReferenceEquals(_currentWriter, writer))
                {
                    _currentWriter = null;
                }
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _lifetimeCts.Cancel();

        Task? acceptLoopTask;
        lock (_syncRoot)
        {
            acceptLoopTask = _acceptLoopTask;
            _currentWriter?.Dispose();
            _currentWriter = null;
        }

        if (acceptLoopTask is not null)
        {
            try
            {
                await acceptLoopTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _lifetimeCts.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            using var server = new NamedPipeServerStream(
                _pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous);

            await server.WaitForConnectionAsync(cancellationToken);

            var writer = new StreamWriter(server) { AutoFlush = true };
            string? latestSnapshot;
            lock (_syncRoot)
            {
                _currentWriter = writer;
                latestSnapshot = _latestLine;
            }

            try
            {
                if (latestSnapshot is not null)
                {
                    await writer.WriteLineAsync(latestSnapshot);
                }

                var buffer = new byte[1];
                while (server.IsConnected && !cancellationToken.IsCancellationRequested)
                {
                    var read = await server.ReadAsync(buffer.AsMemory(0, 1), cancellationToken);
                    if (read == 0)
                    {
                        break;
                    }
                }
            }
            catch (IOException)
            {
            }
            finally
            {
                lock (_syncRoot)
                {
                    if (ReferenceEquals(_currentWriter, writer))
                    {
                        _currentWriter = null;
                    }
                }
            }
        }
    }
}
