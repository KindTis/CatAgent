using CatAgent.Launcher.AppServer;

namespace CatAgent.Launcher.Tests;

public class AppServerProxyBridgeTests
{
    [Theory]
    [InlineData("mcp", "mcp")]
    [InlineData("mcp, jsonrpc", "mcp")]
    [InlineData("  mcp-v1  ,  other ", "mcp-v1")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void SelectSubProtocol_ParsesFirstToken(string? headerValue, string? expected)
    {
        var actual = AppServerProxyBridge.SelectSubProtocol(headerValue);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("/readyz", true)]
    [InlineData("/healthz", true)]
    [InlineData("/READYZ", true)]
    [InlineData("/", false)]
    [InlineData("/ws", false)]
    [InlineData(null, false)]
    public void IsHealthPath_RecognizesHealthEndpoints(string? path, bool expected)
    {
        var actual = AppServerProxyBridge.IsHealthPath(path);

        Assert.Equal(expected, actual);
    }
}
