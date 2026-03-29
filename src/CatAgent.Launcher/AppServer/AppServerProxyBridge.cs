using CatAgent.Contracts;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace CatAgent.Launcher.AppServer;

public sealed class AppServerProxyBridge : IAsyncDisposable
{
    private static readonly TimeSpan PeerCloseSettleTimeout = TimeSpan.FromSeconds(15);
    private readonly TcpListener _listener;
    private readonly Uri _upstreamEndpoint;
    private readonly Action<OverlayEventMessage> _onOverlayMessage;
    private readonly TextWriter _logWriter;
    private readonly CancellationTokenSource _lifetime;
    private readonly Task _acceptLoopTask;

    private AppServerProxyBridge(
        TcpListener listener,
        Uri endpoint,
        Uri upstreamEndpoint,
        Action<OverlayEventMessage> onOverlayMessage,
        TextWriter logWriter)
    {
        _listener = listener;
        Endpoint = endpoint;
        _upstreamEndpoint = upstreamEndpoint;
        _onOverlayMessage = onOverlayMessage;
        _logWriter = logWriter;
        _lifetime = new CancellationTokenSource();
        _acceptLoopTask = RunAcceptLoopAsync();
    }

    public Uri Endpoint { get; }

    public static Task<AppServerProxyBridge> StartAsync(
        Uri upstreamEndpoint,
        Action<OverlayEventMessage> onOverlayMessage,
        TextWriter logWriter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upstreamEndpoint);
        ArgumentNullException.ThrowIfNull(onOverlayMessage);
        ArgumentNullException.ThrowIfNull(logWriter);

        cancellationToken.ThrowIfCancellationRequested();

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var proxy = new AppServerProxyBridge(
            listener,
            new Uri($"ws://127.0.0.1:{port}"),
            upstreamEndpoint,
            onOverlayMessage,
            logWriter);

        return Task.FromResult(proxy);
    }

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();

        try
        {
            _listener.Stop();
        }
        catch
        {
        }

        try
        {
            await _acceptLoopTask;
        }
        catch
        {
        }

        _lifetime.Dispose();
    }

    public static bool IsHealthPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        return string.Equals(path, "/readyz", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(path, "/healthz", StringComparison.OrdinalIgnoreCase);
    }

    public static string? SelectSubProtocol(string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return null;
        }

        var candidates = headerValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (candidates.Length == 0)
        {
            return null;
        }

        var selected = candidates[0];
        return string.IsNullOrWhiteSpace(selected) ? null : selected;
    }

    private async Task RunAcceptLoopAsync()
    {
        while (!_lifetime.IsCancellationRequested)
        {
            TcpClient? downstream = null;
            try
            {
                downstream = await _listener.AcceptTcpClientAsync(_lifetime.Token);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
            {
                break;
            }
            catch (ObjectDisposedException) when (_lifetime.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                if (_lifetime.IsCancellationRequested)
                {
                    break;
                }

                continue;
            }

            _ = HandleConnectionAsync(downstream, _lifetime.Token);
        }
    }

    private async Task HandleConnectionAsync(TcpClient downstream, CancellationToken cancellationToken)
    {
        using var upstream = new TcpClient();
        using var connectionLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var connectionToken = connectionLifetime.Token;

        try
        {
            await upstream.ConnectAsync(_upstreamEndpoint.Host, _upstreamEndpoint.Port, connectionToken);
            await _logWriter.WriteLineAsync($"[catagent] app-server proxy connected: {Endpoint} -> {_upstreamEndpoint}");
            var adapter = new AppServerEventAdapter();
            var inspector = new WebSocketServerInspector(
                onServerTextMessage: text =>
                {
                    if (adapter.TryMap(text, DateTimeOffset.Now, out var message) && message is not null)
                    {
                        _onOverlayMessage(message);
                    }
                });

            var downstreamStream = downstream.GetStream();
            var upstreamStream = upstream.GetStream();
            var downstreamSocket = downstream.Client;
            var upstreamSocket = upstream.Client;

            var downstreamToUpstream = PumpRawAsync(
                sourceName: "downstream",
                destinationName: "upstream",
                source: downstreamStream,
                destination: upstreamStream,
                destinationSocket: upstreamSocket,
                inspector: null,
                connectionToken);
            var upstreamToDownstream = PumpRawAsync(
                sourceName: "upstream",
                destinationName: "downstream",
                source: upstreamStream,
                destination: downstreamStream,
                destinationSocket: downstreamSocket,
                inspector,
                connectionToken);

            await Task.WhenAny(downstreamToUpstream, upstreamToDownstream);
            var allPumps = Task.WhenAll(downstreamToUpstream, upstreamToDownstream);
            var settleTask = await Task.WhenAny(allPumps, Task.Delay(PeerCloseSettleTimeout, CancellationToken.None));
            if (settleTask == allPumps)
            {
                await allPumps;
            }
            else
            {
                await _logWriter.WriteLineAsync("[catagent] app-server proxy: peer close not settled within timeout; closing sockets.");
                connectionLifetime.Cancel();
                TryShutdownBoth(downstreamSocket, upstreamSocket);

                try
                {
                    await allPumps;
                }
                catch (OperationCanceledException) when (connectionToken.IsCancellationRequested)
                {
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            await _logWriter.WriteLineAsync($"[catagent] app-server proxy error: {error.Message}");
        }
        finally
        {
            downstream.Dispose();
        }
    }

    private async Task PumpRawAsync(
        string sourceName,
        string destinationName,
        Stream source,
        Stream destination,
        Socket destinationSocket,
        WebSocketServerInspector? inspector,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];

        while (!cancellationToken.IsCancellationRequested)
        {
            int read;
            try
            {
                read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                await _logWriter.WriteLineAsync(
                    $"[catagent] app-server proxy pump receive error ({sourceName}->{destinationName}): {error.Message}");
                break;
            }

            if (read <= 0)
            {
                TryShutdownSend(destinationSocket);
                break;
            }

            if (inspector is not null)
            {
                inspector.Feed(new ReadOnlySpan<byte>(buffer, 0, read));
            }

            try
            {
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                await _logWriter.WriteLineAsync(
                    $"[catagent] app-server proxy pump send error ({sourceName}->{destinationName}): {error.Message}");
                break;
            }
        }
    }

    private static void TryShutdownSend(Socket socket)
    {
        try
        {
            socket.Shutdown(SocketShutdown.Send);
        }
        catch (ObjectDisposedException)
        {
        }
        catch (SocketException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static void TryShutdownBoth(params Socket[] sockets)
    {
        foreach (var socket in sockets)
        {
            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    private sealed class WebSocketServerInspector
    {
        private readonly Action<string> _onServerTextMessage;
        private readonly MemoryStream _pending = new();
        private readonly MemoryStream _currentTextMessage = new();
        private bool _handshakeDone;
        private bool _textContinuationInProgress;

        public WebSocketServerInspector(Action<string> onServerTextMessage)
        {
            _onServerTextMessage = onServerTextMessage;
        }

        public void Feed(ReadOnlySpan<byte> chunk)
        {
            if (chunk.Length == 0)
            {
                return;
            }

            _pending.Write(chunk);
            ProcessPending();
        }

        private void ProcessPending()
        {
            while (true)
            {
                var data = _pending.ToArray();
                if (!_handshakeDone)
                {
                    var boundary = FindHttpHeaderBoundary(data);
                    if (boundary < 0)
                    {
                        return;
                    }

                    Consume(boundary);
                    _handshakeDone = true;
                    continue;
                }

                if (data.Length < 2)
                {
                    return;
                }

                var b0 = data[0];
                var b1 = data[1];
                var fin = (b0 & 0b1000_0000) != 0;
                var opcode = b0 & 0b0000_1111;
                var masked = (b1 & 0b1000_0000) != 0;
                ulong payloadLength = (ulong)(b1 & 0b0111_1111);
                var headerLength = 2;

                if (payloadLength == 126)
                {
                    if (data.Length < 4)
                    {
                        return;
                    }

                    payloadLength = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(2, 2));
                    headerLength += 2;
                }
                else if (payloadLength == 127)
                {
                    if (data.Length < 10)
                    {
                        return;
                    }

                    payloadLength = BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(2, 8));
                    headerLength += 8;
                }

                if (masked)
                {
                    if (data.Length < headerLength + 4)
                    {
                        return;
                    }

                    headerLength += 4;
                }

                if (payloadLength > int.MaxValue)
                {
                    Consume(data.Length);
                    return;
                }

                var frameLength = checked(headerLength + (int)payloadLength);
                if (data.Length < frameLength)
                {
                    return;
                }

                var payload = data.AsSpan(headerLength, (int)payloadLength).ToArray();
                if (masked)
                {
                    var maskOffset = headerLength - 4;
                    var mask = data.AsSpan(maskOffset, 4);
                    for (var i = 0; i < payload.Length; i++)
                    {
                        payload[i] ^= mask[i % 4];
                    }
                }

                HandleFrame(opcode, fin, payload);
                Consume(frameLength);
            }
        }

        private void HandleFrame(int opcode, bool fin, byte[] payload)
        {
            if (opcode == 0x1)
            {
                _currentTextMessage.SetLength(0);
                _currentTextMessage.Write(payload);
                _textContinuationInProgress = !fin;
                if (fin)
                {
                    EmitCurrentTextMessage();
                }

                return;
            }

            if (opcode == 0x0 && _textContinuationInProgress)
            {
                _currentTextMessage.Write(payload);
                if (fin)
                {
                    _textContinuationInProgress = false;
                    EmitCurrentTextMessage();
                }

                return;
            }
        }

        private void EmitCurrentTextMessage()
        {
            try
            {
                var text = Encoding.UTF8.GetString(_currentTextMessage.ToArray());
                _onServerTextMessage(text);
            }
            catch
            {
            }
            finally
            {
                _currentTextMessage.SetLength(0);
            }
        }

        private void Consume(int byteCount)
        {
            var data = _pending.ToArray();
            if (byteCount <= 0 || byteCount > data.Length)
            {
                return;
            }

            _pending.SetLength(0);
            if (byteCount < data.Length)
            {
                _pending.Write(data, byteCount, data.Length - byteCount);
            }
        }

        private static int FindHttpHeaderBoundary(byte[] data)
        {
            for (var i = 0; i <= data.Length - 4; i++)
            {
                if (data[i] == 13 &&
                    data[i + 1] == 10 &&
                    data[i + 2] == 13 &&
                    data[i + 3] == 10)
                {
                    return i + 4;
                }
            }

            return -1;
        }
    }
}
