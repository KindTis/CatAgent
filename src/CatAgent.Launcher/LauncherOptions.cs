using CatAgent.Launcher.Runtime;

namespace CatAgent.Launcher;

public sealed class LauncherOptions
{
    public required string Executable { get; init; }

    public required IReadOnlyList<string> CodexArgs { get; init; }

    public required string CodexHome { get; init; }

    public LauncherOptions WithCodexArgs(IReadOnlyList<string> codexArgs)
    {
        ArgumentNullException.ThrowIfNull(codexArgs);

        return new LauncherOptions
        {
            Executable = Executable,
            CodexArgs = codexArgs.ToArray(),
            CodexHome = CodexHome,
        };
    }

    public static LauncherOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var separatorIndex = Array.IndexOf(args, "--");
        var codexArgs = separatorIndex >= 0
            ? args[(separatorIndex + 1)..].ToArray()
            : args.ToArray();
        var executable = OperatingSystem.IsWindows() ? "codex.cmd" : "codex";

        return new LauncherOptions
        {
            Executable = executable,
            CodexArgs = codexArgs,
            CodexHome = CodexHomeResolver.Resolve(),
        };
    }
}
