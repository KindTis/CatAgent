namespace CatAgent.Launcher.Runtime;

public static class RuntimeLogPolicy
{
    public static bool ShouldLogInteractiveDiagnostics(CodexExecutionMode mode)
    {
        return mode == CodexExecutionMode.Piped;
    }
}

