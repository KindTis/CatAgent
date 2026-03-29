using CatAgent.Contracts;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace CatAgent.Launcher.AppServer;

public sealed class AppServerEventAdapter
{
    private string? _activeThreadId;
    private OverlayState _currentState = OverlayState.Idle;
    private int _tokenInTotal;
    private int _tokenOutTotal;

    public async Task RunAsync(
        Uri endpoint,
        Action<OverlayEventMessage> onMessage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(onMessage);

        using var socket = new ClientWebSocket();
        await socket.ConnectAsync(endpoint, cancellationToken);
        await InitializeAsync(socket, cancellationToken);

        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            var payload = await ReceiveTextMessageAsync(socket, cancellationToken);
            if (payload is null)
            {
                break;
            }

            if (TryMap(payload, DateTimeOffset.Now, out var message) && message is not null)
            {
                onMessage(message);
            }
        }
    }

    public bool TryMap(string notificationJson, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (string.IsNullOrWhiteSpace(notificationJson))
        {
            return false;
        }

        using var document = JsonDocument.Parse(notificationJson);
        var root = document.RootElement;

        if (TryMapThreadResponse(root, timestamp, out message))
        {
            return true;
        }

        if (!root.TryGetProperty("method", out var methodElement) || methodElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var method = methodElement.GetString();
        if (string.IsNullOrWhiteSpace(method))
        {
            return false;
        }

        if (!root.TryGetProperty("params", out var paramsElement))
        {
            return false;
        }

        switch (method)
        {
            case "thread/started":
                return TryMapThreadStarted(paramsElement, timestamp, out message);
            case "thread/status/changed":
                return TryMapStatusChanged(paramsElement, timestamp, out message);
            case "thread/tokenUsage/updated":
                return TryMapTokenUsageUpdated(paramsElement, timestamp, out message);
            case "thread/closed":
                return TryMapClosed(paramsElement, timestamp, out message);
            default:
                return false;
        }
    }

    private bool TryMapThreadStarted(JsonElement paramsElement, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (!paramsElement.TryGetProperty("thread", out var threadElement))
        {
            return false;
        }

        if (!threadElement.TryGetProperty("id", out var threadIdElement) || threadIdElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var threadId = threadIdElement.GetString();
        if (string.IsNullOrWhiteSpace(threadId))
        {
            return false;
        }

        _activeThreadId = threadId;
        _currentState = TryReadThreadStatusType(threadElement, out var statusType)
            ? MapStatusType(statusType)
            : OverlayState.Idle;

        message = OverlayEventMessage.CreateState(_currentState, _tokenInTotal, _tokenOutTotal, timestamp);
        return true;
    }

    private bool TryMapThreadResponse(JsonElement root, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (!root.TryGetProperty("result", out var resultElement))
        {
            return false;
        }

        if (!resultElement.TryGetProperty("thread", out var threadElement))
        {
            return false;
        }

        if (!threadElement.TryGetProperty("id", out var threadIdElement) || threadIdElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var threadId = threadIdElement.GetString();
        if (string.IsNullOrWhiteSpace(threadId))
        {
            return false;
        }

        _activeThreadId = threadId;
        _currentState = TryReadThreadStatusType(threadElement, out var statusType)
            ? MapStatusType(statusType)
            : OverlayState.Idle;

        message = OverlayEventMessage.CreateState(_currentState, _tokenInTotal, _tokenOutTotal, timestamp);
        return true;
    }

    private bool TryMapStatusChanged(JsonElement paramsElement, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (!TryReadThreadId(paramsElement, out var threadId))
        {
            return false;
        }

        if (!paramsElement.TryGetProperty("status", out var statusElement))
        {
            return false;
        }

        if (!TryReadStatusType(statusElement, out var statusType))
        {
            return false;
        }

        if (!TryTrackThreadForStatus(threadId, statusType))
        {
            return false;
        }

        _currentState = MapStatusType(statusType);
        message = OverlayEventMessage.CreateState(_currentState, _tokenInTotal, _tokenOutTotal, timestamp);
        return true;
    }

    private bool TryMapTokenUsageUpdated(JsonElement paramsElement, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (!TryReadThreadId(paramsElement, out var threadId))
        {
            return false;
        }

        if (!ShouldTrackThread(threadId))
        {
            return false;
        }

        if (!paramsElement.TryGetProperty("tokenUsage", out var tokenUsageElement))
        {
            return false;
        }

        if (!tokenUsageElement.TryGetProperty("total", out var totalElement))
        {
            return false;
        }

        if (!TryReadLong(totalElement, "inputTokens", out var inputTokens))
        {
            return false;
        }

        if (!TryReadLong(totalElement, "cachedInputTokens", out var cachedInputTokens))
        {
            return false;
        }

        if (!TryReadLong(totalElement, "outputTokens", out var outputTokens))
        {
            return false;
        }

        if (!TryReadLong(totalElement, "reasoningOutputTokens", out var reasoningOutputTokens))
        {
            return false;
        }

        var inputTotal = SaturatingAddNonNegative(inputTokens, cachedInputTokens);
        var outputTotal = SaturatingAddNonNegative(outputTokens, reasoningOutputTokens);

        _tokenInTotal = ClampToInt(inputTotal);
        _tokenOutTotal = ClampToInt(outputTotal);
        message = OverlayEventMessage.CreateState(_currentState, _tokenInTotal, _tokenOutTotal, timestamp);
        return true;
    }

    private bool TryMapClosed(JsonElement paramsElement, DateTimeOffset timestamp, out OverlayEventMessage? message)
    {
        message = null;

        if (!TryReadThreadId(paramsElement, out var threadId))
        {
            return false;
        }

        if (!ShouldTrackThread(threadId))
        {
            return false;
        }

        // Allow subsequent status/token events from another resumed thread to become tracked.
        _activeThreadId = null;
        _currentState = OverlayState.Disconnect;
        message = OverlayEventMessage.CreateState(_currentState, _tokenInTotal, _tokenOutTotal, timestamp);
        return true;
    }

    private bool ShouldTrackThread(string threadId)
    {
        if (string.IsNullOrWhiteSpace(threadId))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(_activeThreadId))
        {
            _activeThreadId = threadId;
            return true;
        }

        return string.Equals(_activeThreadId, threadId, StringComparison.Ordinal);
    }

    private bool TryTrackThreadForStatus(string threadId, string statusType)
    {
        if (string.IsNullOrWhiteSpace(threadId))
        {
            return false;
        }

        if (string.Equals(statusType, "active", StringComparison.Ordinal))
        {
            _activeThreadId = threadId;
            return true;
        }

        return ShouldTrackThread(threadId);
    }

    private static bool TryReadThreadStatusType(JsonElement threadElement, out string statusType)
    {
        statusType = string.Empty;

        if (!threadElement.TryGetProperty("status", out var statusElement))
        {
            return false;
        }

        return TryReadStatusType(statusElement, out statusType);
    }

    private static bool TryReadStatusType(JsonElement statusElement, out string statusType)
    {
        statusType = string.Empty;

        if (!statusElement.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        statusType = typeElement.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(statusType);
    }

    private static OverlayState MapStatusType(string statusType)
    {
        return statusType switch
        {
            "active" => OverlayState.Active,
            "notLoaded" => OverlayState.Idle,
            "idle" => OverlayState.Idle,
            _ => OverlayState.Disconnect,
        };
    }

    private static bool TryReadThreadId(JsonElement paramsElement, out string threadId)
    {
        threadId = string.Empty;

        if (!paramsElement.TryGetProperty("threadId", out var threadIdElement) || threadIdElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        threadId = threadIdElement.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(threadId);
    }

    private static bool TryReadLong(JsonElement element, string propertyName, out long value)
    {
        value = 0;
        if (!element.TryGetProperty(propertyName, out var prop))
        {
            return false;
        }

        return prop.ValueKind switch
        {
            JsonValueKind.Number => prop.TryGetInt64(out value),
            _ => false,
        };
    }

    private static long SaturatingAddNonNegative(long left, long right)
    {
        left = Math.Max(0, left);
        right = Math.Max(0, right);

        if (long.MaxValue - left < right)
        {
            return long.MaxValue;
        }

        return left + right;
    }

    private static int ClampToInt(long value)
    {
        if (value <= 0)
        {
            return 0;
        }

        if (value >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return (int)value;
    }

    private static async Task InitializeAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        var request = """
            {
              "id": "catagent-init",
              "method": "initialize",
              "params": {
                "clientInfo": {
                  "name": "catagent",
                  "version": "1.0.0"
                }
              }
            }
            """;

        await SendTextMessageAsync(socket, request, cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            var payload = await ReceiveTextMessageAsync(socket, cancellationToken);
            if (payload is null)
            {
                throw new InvalidOperationException("App server closed websocket while waiting for initialize response.");
            }

            if (IsInitializeResponse(payload))
            {
                break;
            }
        }

        await SendTextMessageAsync(socket, """{"method":"initialized"}""", cancellationToken);
    }

    private static bool IsInitializeResponse(string payload)
    {
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        if (!root.TryGetProperty("id", out var idElement) || idElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        return string.Equals(idElement.GetString(), "catagent-init", StringComparison.Ordinal);
    }

    private static async Task SendTextMessageAsync(
        ClientWebSocket socket,
        string payload,
        CancellationToken cancellationToken)
    {
        var data = Encoding.UTF8.GetBytes(payload);
        await socket.SendAsync(
            data.AsMemory(),
            WebSocketMessageType.Text,
            endOfMessage: true,
            cancellationToken);
    }

    private static async Task<string?> ReceiveTextMessageAsync(ClientWebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[8 * 1024];
        using var stream = new MemoryStream();

        while (true)
        {
            var result = await socket.ReceiveAsync(buffer.AsMemory(), cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            stream.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                break;
            }
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
