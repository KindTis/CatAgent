namespace CatAgent.Launcher.Runtime;

public static class CodexHomeResolver
{
    private const string CodexHomeEnv = "CODEX_HOME";

    public static string Resolve()
    {
        return Resolve(
            Environment.GetEnvironmentVariable(CodexHomeEnv),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            AppContext.BaseDirectory);
    }

    public static string Resolve(
        string? codexHome,
        string? userProfile,
        string appBaseDirectory)
    {
        ArgumentNullException.ThrowIfNull(appBaseDirectory);

        if (!string.IsNullOrWhiteSpace(codexHome))
        {
            return codexHome;
        }

        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            return Path.Combine(userProfile, ".codex");
        }

        return Path.Combine(appBaseDirectory, ".codex");
    }
}
