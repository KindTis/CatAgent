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
    public void Parse_NullArgs_ThrowsArgumentNullException()
    {
        string[]? args = null;

        Assert.Throws<ArgumentNullException>(() => LauncherOptions.Parse(args!));
    }

    [Fact]
    public void Parse_DoubleDashOnly_ReturnsEmptyForwardedArgs()
    {
        var options = LauncherOptions.Parse(new[] { "--" });

        Assert.Equal("codex", options.Executable);
        Assert.Empty(options.CodexArgs);
    }

    [Fact]
    public void Parse_ArgsBeforeDoubleDash_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            LauncherOptions.Parse(new[] { "one", "--", "two", "three" }));

        Assert.Contains("Place '--' first or omit it.", exception.Message);
    }

    [Fact]
    public void Parse_DoubleDashFirst_PassesArgsAfterSeparator()
    {
        var options = LauncherOptions.Parse(new[] { "--", "two", "three" });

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
