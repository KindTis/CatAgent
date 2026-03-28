using CatAgent.Contracts;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;

namespace CatAgent.Overlay.Messaging;

public sealed class OverlayPipeClient
{
    private readonly string _pipeName;
    private readonly JsonSerializerOptions _jsonOptions = new();

    public OverlayPipeClient(string pipeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pipeName);
        _pipeName = pipeName;
    }

    public async Task RunAsync(
        Action<OverlayEventMessage> onMessage,
        Action<bool>? onConnectionChanged = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(onMessage);

        while (!cancellationToken.IsCancellationRequested)
        {
            await using var client = new NamedPipeClientStream(
                ".",
                _pipeName,
                PipeDirection.In,
                PipeOptions.Asynchronous);

            try
            {
                await client.ConnectAsync(1_500, cancellationToken);
                onConnectionChanged?.Invoke(true);

                using var reader = new StreamReader(client);
                while (!cancellationToken.IsCancellationRequested && client.IsConnected)
                {
                    var line = await reader.ReadLineAsync(cancellationToken);
                    if (line is null)
                    {
                        break;
                    }

                    OverlayEventMessage? message;
                    try
                    {
                        message = JsonSerializer.Deserialize<OverlayEventMessage>(line, _jsonOptions);
                    }
                    catch (JsonException)
                    {
                        continue;
                    }

                    if (message is not null)
                    {
                        onMessage(message);
                    }
                }
            }
            catch (TimeoutException)
            {
            }
            catch (IOException)
            {
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            finally
            {
                onConnectionChanged?.Invoke(false);
            }

            try
            {
                await Task.Delay(500, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
