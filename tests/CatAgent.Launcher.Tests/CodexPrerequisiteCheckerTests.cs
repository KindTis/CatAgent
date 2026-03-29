using CatAgent.Launcher.Runtime;

namespace CatAgent.Launcher.Tests;

public class CodexPrerequisiteCheckerTests
{
    [Fact]
    public void Check_ReturnsMissing_WhenExecutableIsNotOnPath()
    {
        var checker = new CodexPrerequisiteChecker(
            commandExists: _ => false,
            runVersionProbe: _ => 0);

        var result = checker.Check("codex.cmd");

        Assert.Equal(CodexPrerequisiteStatus.Missing, result.Status);
        Assert.Contains("Install Codex CLI", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Check_ReturnsUnhealthy_WhenVersionProbeReturnsNonZero()
    {
        var checker = new CodexPrerequisiteChecker(
            commandExists: _ => true,
            runVersionProbe: _ => 9);

        var result = checker.Check("codex.cmd");

        Assert.Equal(CodexPrerequisiteStatus.Unhealthy, result.Status);
        Assert.Contains("exit code 9", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Check_ReturnsUnhealthy_WhenVersionProbeThrows()
    {
        var checker = new CodexPrerequisiteChecker(
            commandExists: _ => true,
            runVersionProbe: _ => throw new InvalidOperationException("boom"));

        var result = checker.Check("codex.cmd");

        Assert.Equal(CodexPrerequisiteStatus.Unhealthy, result.Status);
        Assert.Contains("boom", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Check_ReturnsAvailable_WhenExecutableExistsAndVersionProbeSucceeds()
    {
        var checker = new CodexPrerequisiteChecker(
            commandExists: _ => true,
            runVersionProbe: _ => 0);

        var result = checker.Check("codex.cmd");

        Assert.Equal(CodexPrerequisiteStatus.Available, result.Status);
    }
}
