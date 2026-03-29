using CatAgent.Launcher;

namespace CatAgent.Launcher.Tests;

public class LauncherOptionsTests
{
    private static string ExpectedExecutable =>
        OperatingSystem.IsWindows() ? "codex.cmd" : "codex";

    [Fact]
    public void Parse_NoArgs_UsesCodexWithoutArgs()
    {
        var options = LauncherOptions.Parse(Array.Empty<string>());

        Assert.Equal(ExpectedExecutable, options.Executable);
        Assert.Empty(options.CodexArgs);
    }

    [Fact]
    public void Parse_NullArgs_ThrowsArgumentNullException()
    {
        string[]? args = null;

        Assert.Throws<ArgumentNullException>(() => LauncherOptions.Parse(args!));
    }

    [Fact]
    public void Parse_DoubleDashOnly_ReturnsEmptyForwardedArgs()
    {
        var options = LauncherOptions.Parse(new[] { "--" });

        Assert.Equal(ExpectedExecutable, options.Executable);
        Assert.Empty(options.CodexArgs);
    }

    [Fact]
    public void Parse_DoubleDashFirst_PassesArgsAfterSeparator()
    {
        var options = LauncherOptions.Parse(new[] { "--", "two", "three" });

        Assert.Equal(ExpectedExecutable, options.Executable);
        Assert.Equal(new[] { "two", "three" }, options.CodexArgs);
    }

    [Fact]
    public void Parse_ArgsBeforeDoubleDash_PassesArgsAfterSeparator()
    {
        var options = LauncherOptions.Parse(new[] { "one", "--", "two" });

        Assert.Equal(ExpectedExecutable, options.Executable);
        Assert.Equal(new[] { "two" }, options.CodexArgs);
    }

    [Fact]
    public void Parse_WithoutDoubleDash_PassesAllArgs()
    {
        var options = LauncherOptions.Parse(new[] { "alpha", "beta" });

        Assert.Equal(ExpectedExecutable, options.Executable);
        Assert.Equal(new[] { "alpha", "beta" }, options.CodexArgs);
    }

    [Fact]
    public void Parse_WithoutDoubleDash_DefensivelyCopiesArgs()
    {
        var args = new[] { "alpha", "beta" };

        var options = LauncherOptions.Parse(args);

        args[0] = "changed";

        Assert.Equal(new[] { "alpha", "beta" }, options.CodexArgs);
    }

    [Fact]
    public void Parse_DoubleDashFirst_DefensivelyCopiesForwardedArgs()
    {
        var args = new[] { "--", "alpha", "beta" };

        var options = LauncherOptions.Parse(args);

        args[1] = "changed";

        Assert.Equal(new[] { "alpha", "beta" }, options.CodexArgs);
    }

}
