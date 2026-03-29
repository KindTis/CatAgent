using CatAgent.Launcher.AppServer;

namespace CatAgent.Launcher.Tests;

public class AppServerBootstrapperTests
{
    [Fact]
    public void BuildListenUrl_DoesNotAppendTrailingSlash()
    {
        var listenUrl = AppServerBootstrapper.BuildListenUrl(4321);

        Assert.Equal("ws://127.0.0.1:4321", listenUrl);
    }
}
