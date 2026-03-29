namespace CatAgent.Launcher.Runtime;

public static class ExecutionModeSelector
{
    public static CodexExecutionMode Select(
        bool isInputRedirected,
        bool isOutputRedirected,
        bool isErrorRedirected)
    {
        _ = isErrorRedirected;

        return isInputRedirected || isOutputRedirected
            ? CodexExecutionMode.Piped
            : CodexExecutionMode.AttachedTerminal;
    }
}
