using CatAgent.Launcher;

namespace CatAgent.Launcher.Tests;

public class LauncherOptionsTests
{
    [Fact]
    public void Parse_NoArgs_UsesCodexWithoutArgs()
    {
        var options = LauncherOptions.Parse(Array.Empty<string>());

        Assert.Equal("codex", options.Executable);
        Assert.Empty(options.CodexArgs);
    }

    [Fact]
    public void Parse_WithDoubleDash_PassesArgsAfterSeparator()
    {
        var options = LauncherOptions.Parse(new[] { "one", "--", "two", "three" });

        Assert.Equal("codex", options.Executable);
        Assert.Equal(new[] { "two", "three" }, options.CodexArgs);
    }

    [Fact]
    public void Parse_WithoutDoubleDash_PassesAllArgs()
    {
        var options = LauncherOptions.Parse(new[] { "alpha", "beta" });

        Assert.Equal("codex", options.Executable);
        Assert.Equal(new[] { "alpha", "beta" }, options.CodexArgs);
    }
}
