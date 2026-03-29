using CatAgent.Launcher.Runtime;

namespace CatAgent.Launcher.Tests;

public class CodexHomeResolverTests
{
    [Fact]
    public void Resolve_UsesCodexHomeWhenPresent()
    {
        var resolved = CodexHomeResolver.Resolve(
            codexHome: @"C:\shared-codex",
            userProfile: @"C:\Users\tester",
            appBaseDirectory: @"C:\apps\catagent");

        Assert.Equal(@"C:\shared-codex", resolved);
    }

    [Fact]
    public void Resolve_FallsBackToUserProfileDotCodexWhenCodexHomeMissing()
    {
        var resolved = CodexHomeResolver.Resolve(
            codexHome: null,
            userProfile: @"C:\Users\tester",
            appBaseDirectory: @"C:\apps\catagent");

        Assert.Equal(Path.Combine(@"C:\Users\tester", ".codex"), resolved);
    }

    [Fact]
    public void Resolve_FallsBackToAppBaseWhenCodexHomeAndUserProfileMissing()
    {
        var resolved = CodexHomeResolver.Resolve(
            codexHome: null,
            userProfile: "",
            appBaseDirectory: @"C:\apps\catagent");

        Assert.Equal(Path.Combine(@"C:\apps\catagent", ".codex"), resolved);
    }
}

