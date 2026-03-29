using CatAgent.Launcher.Runtime;

namespace CatAgent.Launcher.Tests;

public class ExecutionModeSelectorTests
{
    [Fact]
    public void Select_NoRedirection_UsesAttachedTerminal()
    {
        var mode = ExecutionModeSelector.Select(
            isInputRedirected: false,
            isOutputRedirected: false,
            isErrorRedirected: false);

        Assert.Equal(CodexExecutionMode.AttachedTerminal, mode);
    }

    [Fact]
    public void Select_InputRedirected_UsesPiped()
    {
        var mode = ExecutionModeSelector.Select(
            isInputRedirected: true,
            isOutputRedirected: false,
            isErrorRedirected: false);

        Assert.Equal(CodexExecutionMode.Piped, mode);
    }

    [Fact]
    public void Select_OutputRedirected_UsesPiped()
    {
        var mode = ExecutionModeSelector.Select(
            isInputRedirected: false,
            isOutputRedirected: true,
            isErrorRedirected: false);

        Assert.Equal(CodexExecutionMode.Piped, mode);
    }

    [Fact]
    public void Select_OnlyErrorRedirected_UsesAttachedTerminal()
    {
        var mode = ExecutionModeSelector.Select(
            isInputRedirected: false,
            isOutputRedirected: false,
            isErrorRedirected: true);

        Assert.Equal(CodexExecutionMode.AttachedTerminal, mode);
    }
}
