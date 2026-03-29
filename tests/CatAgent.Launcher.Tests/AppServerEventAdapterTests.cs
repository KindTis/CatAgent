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

    [Fact]
    public void TryMap_StatusActiveOnDifferentThread_SwitchesTrackedThread()
    {
        var adapter = new AppServerEventAdapter();
        var idleThread1 = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "idle" }
              }
            }
            """;
        var activeThread2 = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-2",
                "status": { "type": "active", "activeFlags": [] }
              }
            }
            """;
        var tokenThread2 = """
            {
              "method": "thread/tokenUsage/updated",
              "params": {
                "threadId": "thread-2",
                "turnId": "turn-2",
                "tokenUsage": {
                  "last": {
                    "cachedInputTokens": 0,
                    "inputTokens": 3,
                    "outputTokens": 4,
                    "reasoningOutputTokens": 1,
                    "totalTokens": 8
                  },
                  "total": {
                    "cachedInputTokens": 0,
                    "inputTokens": 3,
                    "outputTokens": 4,
                    "reasoningOutputTokens": 1,
                    "totalTokens": 8
                  }
                }
              }
            }
            """;

        adapter.TryMap(idleThread1, DateTimeOffset.UnixEpoch, out _);
        var mappedStatus = adapter.TryMap(activeThread2, DateTimeOffset.UnixEpoch.AddSeconds(1), out var statusMessage);
        var mappedToken = adapter.TryMap(tokenThread2, DateTimeOffset.UnixEpoch.AddSeconds(2), out var tokenMessage);

        Assert.True(mappedStatus);
        Assert.NotNull(statusMessage);
        Assert.Equal(OverlayState.Active, statusMessage!.State);

        Assert.True(mappedToken);
        Assert.NotNull(tokenMessage);
        Assert.Equal(3, tokenMessage!.TokenInTotal);
        Assert.Equal(5, tokenMessage.TokenOutTotal);
    }

    [Fact]
    public void TryMap_TokenUsageLargeValues_DoesNotDropEvent()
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
                    "inputTokens": 1,
                    "outputTokens": 1,
                    "reasoningOutputTokens": 0,
                    "totalTokens": 2
                  },
                  "total": {
                    "cachedInputTokens": 2000000000,
                    "inputTokens": 2000000000,
                    "outputTokens": 2000000000,
                    "reasoningOutputTokens": 2000000000,
                    "totalTokens": 8000000000
                  }
                }
              }
            }
            """;

        adapter.TryMap(statusNotification, DateTimeOffset.UnixEpoch, out _);
        var mapped = adapter.TryMap(tokenNotification, DateTimeOffset.UnixEpoch.AddSeconds(1), out var message);

        Assert.True(mapped);
        Assert.NotNull(message);
        Assert.Equal(int.MaxValue, message!.TokenInTotal);
        Assert.Equal(int.MaxValue, message.TokenOutTotal);
    }

    [Fact]
    public void TryMap_ClosedThenIdleOnAnotherThread_TracksResumedThread()
    {
        var adapter = new AppServerEventAdapter();
        var activeThread1 = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "active", "activeFlags": [] }
              }
            }
            """;
        var closedThread1 = """
            {
              "method": "thread/closed",
              "params": {
                "threadId": "thread-1"
              }
            }
            """;
        var idleThread2 = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-2",
                "status": { "type": "idle" }
              }
            }
            """;

        var mappedActive = adapter.TryMap(activeThread1, DateTimeOffset.UnixEpoch, out _);
        var mappedClosed = adapter.TryMap(closedThread1, DateTimeOffset.UnixEpoch.AddSeconds(1), out var closedMessage);
        var mappedIdle = adapter.TryMap(idleThread2, DateTimeOffset.UnixEpoch.AddSeconds(2), out var idleMessage);

        Assert.True(mappedActive);
        Assert.True(mappedClosed);
        Assert.NotNull(closedMessage);
        Assert.Equal(OverlayState.Disconnect, closedMessage!.State);

        Assert.True(mappedIdle);
        Assert.NotNull(idleMessage);
        Assert.Equal(OverlayState.Idle, idleMessage!.State);
    }

    [Fact]
    public void TryMap_ThreadResumeResponse_TracksReturnedThread()
    {
        var adapter = new AppServerEventAdapter();
        var activeThread1 = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "active", "activeFlags": [] }
              }
            }
            """;
        var resumeResponse = """
            {
              "id": 99,
              "result": {
                "thread": {
                  "id": "thread-2",
                  "status": { "type": "idle" }
                }
              }
            }
            """;

        adapter.TryMap(activeThread1, DateTimeOffset.UnixEpoch, out _);
        var mappedResume = adapter.TryMap(resumeResponse, DateTimeOffset.UnixEpoch.AddSeconds(1), out var resumeMessage);

        Assert.True(mappedResume);
        Assert.NotNull(resumeMessage);
        Assert.Equal(OverlayState.Idle, resumeMessage!.State);
    }

    [Fact]
    public void TryMap_StatusNotLoaded_MapsToIdle()
    {
        var adapter = new AppServerEventAdapter();
        var statusNotLoaded = """
            {
              "method": "thread/status/changed",
              "params": {
                "threadId": "thread-1",
                "status": { "type": "notLoaded" }
              }
            }
            """;

        var mapped = adapter.TryMap(statusNotLoaded, DateTimeOffset.UnixEpoch, out var message);

        Assert.True(mapped);
        Assert.NotNull(message);
        Assert.Equal(OverlayState.Idle, message!.State);
    }
}
