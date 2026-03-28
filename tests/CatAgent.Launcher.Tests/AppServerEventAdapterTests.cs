using CatAgent.Contracts;
using CatAgent.Launcher.AppServer;

namespace CatAgent.Launcher.Tests;

public class AppServerEventAdapterTests
{
    [Fact]
    public void TryMap_ThreadStatusActive_MapsToActiveState()
    {
        var adapter = new AppServerEventAdapter();
        var notification = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "active", "activeFlags": [] }
              }
            }
            """;

        var mapped = adapter.TryMap(notification, DateTimeOffset.UnixEpoch, out var message);

        Assert.True(mapped);
        Assert.NotNull(message);
        Assert.Equal(OverlayState.Active, message!.State);
        Assert.Equal(0, message.TokenInTotal);
        Assert.Equal(0, message.TokenOutTotal);
    }

    [Fact]
    public void TryMap_TokenUsageUpdated_MapsAccumulatedTokens()
    {
        var adapter = new AppServerEventAdapter();
        var statusNotification = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "idle" }
              }
            }
            """;
        var tokenNotification = """
            {
              "method": "thread/tokenUsage/updated",
              "params": {
                "threadId": "thread-1",
                "turnId": "turn-1",
                "tokenUsage": {
                  "last": {
                    "cachedInputTokens": 0,
                    "inputTokens": 10,
                    "outputTokens": 20,
                    "reasoningOutputTokens": 5,
                    "totalTokens": 35
                  },
                  "total": {
                    "cachedInputTokens": 0,
                    "inputTokens": 10,
                    "outputTokens": 20,
                    "reasoningOutputTokens": 5,
                    "totalTokens": 35
                  }
                }
              }
            }
            """;

        adapter.TryMap(statusNotification, DateTimeOffset.UnixEpoch, out _);
        var mapped = adapter.TryMap(tokenNotification, DateTimeOffset.UnixEpoch.AddSeconds(1), out var message);

        Assert.True(mapped);
        Assert.NotNull(message);
        Assert.Equal(OverlayState.Idle, message!.State);
        Assert.Equal(10, message.TokenInTotal);
        Assert.Equal(25, message.TokenOutTotal);
    }
}
