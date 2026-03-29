using CatAgent.Launcher.Runtime;

namespace CatAgent.Launcher.Tests;

public class RuntimeLogPolicyTests
{
    [Fact]
    public void AttachedTerminal에서는_런타임_진단로그를_끄도록_한다()
    {
        var shouldLog = RuntimeLogPolicy.ShouldLogInteractiveDiagnostics(CodexExecutionMode.AttachedTerminal);

        Assert.False(shouldLog);
    }

    [Fact]
    public void Piped에서는_런타임_진단로그를_킨다()
    {
        var shouldLog = RuntimeLogPolicy.ShouldLogInteractiveDiagnostics(CodexExecutionMode.Piped);

        Assert.True(shouldLog);
    }
}

