using System.Reflection;
using System.Runtime.Versioning;

namespace CatAgent.Launcher.Tests;

public class UnitTest1
{
    [Fact]
    public void Bootstrap_Targets_Net8()
    {
        var targetFramework = Assembly
            .Load("CatAgent.Launcher")
            .GetCustomAttribute<TargetFrameworkAttribute>()
            ?.FrameworkName;

        Assert.Contains(".NETCoreApp,Version=v8.0", targetFramework);
    }
}
