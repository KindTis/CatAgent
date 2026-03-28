namespace CatAgent.Launcher;

public sealed class LauncherOptions
{
    public required string Executable { get; init; }

    public required IReadOnlyList<string> CodexArgs { get; init; }

    public static LauncherOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var separatorIndex = Array.IndexOf(args, "--");
        var codexArgs = separatorIndex >= 0
            ? args[(separatorIndex + 1)..].ToArray()
            : args.ToArray();

        return new LauncherOptions
        {
            Executable = "codex",
            CodexArgs = codexArgs,
        };
    }
}
