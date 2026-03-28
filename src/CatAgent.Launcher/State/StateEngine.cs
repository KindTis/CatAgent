namespace CatAgent.Launcher.State;

public sealed class StateEngine
{
    private readonly TimeSpan _idleTimeout;
    private DateTimeOffset _lastOutput;

    public StateEngine(TimeSpan idleTimeout)
    {
        _idleTimeout = idleTimeout;
        Current = AgentState.Disconnected;
    }

    public AgentState Current { get; private set; }

    public void OnCodexStarted(DateTimeOffset now)
    {
        Current = AgentState.Idle;
        _lastOutput = now;
    }

    public void OnOutput(string? text, DateTimeOffset now)
    {
        if (Current == AgentState.Disconnected)
        {
            return;
        }

        _lastOutput = now;

        var lowerText = text?.ToLowerInvariant() ?? string.Empty;
        if (lowerText.Contains("running", StringComparison.Ordinal) ||
            lowerText.Contains("thinking", StringComparison.Ordinal) ||
            lowerText.Contains("tool", StringComparison.Ordinal))
        {
            Current = AgentState.Working;
            return;
        }

        if (lowerText.Contains("done", StringComparison.Ordinal) ||
            lowerText.Contains("completed", StringComparison.Ordinal) ||
            lowerText.Contains("finished", StringComparison.Ordinal))
        {
            Current = AgentState.Idle;
        }
    }

    public void Tick(DateTimeOffset now)
    {
        if (Current == AgentState.Working && now - _lastOutput >= _idleTimeout)
        {
            Current = AgentState.Idle;
        }
    }

    public void OnCodexStopped()
    {
        Current = AgentState.Disconnected;
    }
}
