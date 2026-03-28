using CatAgent.Launcher.State;

namespace CatAgent.Launcher.Tests;

public class StateEngineTests
{
    [Fact]
    public void Start_SetsIdle()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));

        engine.OnCodexStarted(DateTimeOffset.Parse("2026-03-29T00:00:00+09:00"));

        Assert.Equal(AgentState.Idle, engine.Current);
    }

    [Fact]
    public void WorkingPattern_SetsWorking()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));
        var now = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        engine.OnCodexStarted(now);

        engine.OnOutput("Agent is RUNNING tool", now.AddSeconds(1));

        Assert.Equal(AgentState.Working, engine.Current);
    }

    [Fact]
    public void IdleTimeout_ReturnsToIdle()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var engine = new StateEngine(timeout);
        var now = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        engine.OnCodexStarted(now);
        engine.OnOutput("thinking...", now.AddSeconds(1));

        engine.Tick(now.AddSeconds(6));

        Assert.Equal(AgentState.Idle, engine.Current);
    }

    [Fact]
    public void Stop_SetsDisconnected()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));
        var now = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        engine.OnCodexStarted(now);
        engine.OnOutput("running", now.AddSeconds(1));

        engine.OnCodexStopped();

        Assert.Equal(AgentState.Disconnected, engine.Current);
    }

    [Fact]
    public void OutputAfterStop_KeepsDisconnected()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));
        var now = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        engine.OnCodexStarted(now);
        engine.OnCodexStopped();

        engine.OnOutput("running tool", now.AddSeconds(1));

        Assert.Equal(AgentState.Disconnected, engine.Current);
    }

    [Fact]
    public void OutputAfterStop_UpdatesLastOutput_AndKeepsDisconnected()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));
        var startedAt = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        var outputAt = startedAt.AddSeconds(3);
        engine.OnCodexStarted(startedAt);
        engine.OnCodexStopped();

        engine.OnOutput("running", outputAt);

        var field = typeof(StateEngine).GetField("_lastOutput", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var lastOutput = Assert.IsType<DateTimeOffset>(field?.GetValue(engine));
        Assert.Equal(outputAt, lastOutput);
        Assert.Equal(AgentState.Disconnected, engine.Current);
    }

    [Fact]
    public void NullOutput_DoesNotThrow_AndPreservesIdle()
    {
        var engine = new StateEngine(TimeSpan.FromSeconds(10));
        var now = DateTimeOffset.Parse("2026-03-29T00:00:00+09:00");
        engine.OnCodexStarted(now);

        var exception = Record.Exception(() => engine.OnOutput(null!, now.AddSeconds(1)));

        Assert.Null(exception);
        Assert.Equal(AgentState.Idle, engine.Current);
    }
}
